using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Server.IIS;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.DependencyInjection; // <--- أضفه هنا
using NoorPlatform.Api.Middleware;
using NoorPlatform.Api.Services;
using NoorPlatform.Core.Entities;
using NoorPlatform.Infrastructure.Data;
using NoorPlatform.Infrastructure.Data.Interceptors;

const long MaxUploadBytes = 52_428_800; // 50 MB

var builder = WebApplication.CreateBuilder(args);

// QuestPDF License
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = MaxUploadBytes;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = MaxUploadBytes;
    options.ValueLengthLimit = int.MaxValue;
    options.MultipartHeadersLengthLimit = int.MaxValue;
});

builder.Services.Configure<IISServerOptions>(options =>
{
    options.MaxRequestBodySize = MaxUploadBytes;
});

builder.Services.AddScoped<AccountProvisioningService>();
builder.Services.AddScoped<StudentRestorationService>();
builder.Services.AddScoped<MonthlyHifzRatingService>();
builder.Services.AddScoped<ReviewScheduleService>();        // جدول المراجعة المتباعدة + الخريطة الحرارية
builder.Services.AddScoped<InAppNotificationService>();     // مركز الإشعارات داخل التطبيق
builder.Services.AddScoped<MonthlyParentReportService>();   // التقرير الشهري لولي الأمر
builder.Services.AddScoped<CircleStarService>();           // نجم الشهر في الحلقة وترتيب الطالب
builder.Services.AddSingleton<WhatsAppMessenger>();
// الإرسال التلقائي للتقارير الشهرية (معطّل في الاختبارات أو بالإعداد MonthlyReports:AutoSend=false)
if (!builder.Environment.IsEnvironment("Testing") && builder.Configuration.GetValue("MonthlyReports:AutoSend", true))
    builder.Services.AddHostedService<MonthlyParentReportBackgroundService>();

// رموز التحقق لاستعادة كلمة المرور — في الذاكرة فقط (بدون جداول إضافية)
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<OtpService>();
builder.Services.AddSingleton<WhatsAppOtpSender>();
builder.Services.AddSingleton<SmsOtpSender>();
builder.Services.AddSingleton<IOtpSender, OtpDispatcher>(); // واتساب أو SMS حسب «قناة التحقق» في الإعدادات
builder.Services.Configure<SmsSettings>(builder.Configuration.GetSection(SmsSettings.SectionName));
builder.Services.AddHttpClient("Sms", client => client.Timeout = TimeSpan.FromSeconds(10));

// إعدادات واتساب — تُقرأ مرة واحدة عبر IOptions لتجنب تسرب التوكن في Memory traces
builder.Services.Configure<NoorPlatform.Api.Services.WhatsAppSettings>(
    builder.Configuration.GetSection(NoorPlatform.Api.Services.WhatsAppSettings.SectionName));

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ArabicValidationErrors.CreateResponse)
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddHttpContextAccessor();

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
    options.MimeTypes = Microsoft.AspNetCore.ResponseCompression.ResponseCompressionDefaults.MimeTypes
        .Concat(new[] { "image/svg+xml", "application/manifest+json" });
});
builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProviderOptions>(o =>
    o.Level = System.IO.Compression.CompressionLevel.Fastest);
builder.Services.AddSingleton<AuditInterceptor>();

// قاعدة البيانات
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<NoorDbContext>((sp, options) =>
    {
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
        options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        
        var interceptor = sp.GetRequiredService<AuditInterceptor>();
        options.AddInterceptors(interceptor);
    });
}

// الوكيل العكسي (Caddy/Nginx): عنوان الزائر الحقيقي والبروتوكول من X-Forwarded-*،
// ومن عناوين موثوقة فقط (الجهاز نفسه + الشبكات في ReverseProxy:KnownNetworks) حتى لا يُزوَّر.
// بدونه يرى حدّ الطلبات كل المستخدمين بعنوان البروكسي فيُمنع المركز كله معاً.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var cidr in builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
    {
        var parts = cidr.Split('/', 2, StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && System.Net.IPAddress.TryParse(parts[0], out var prefix) && int.TryParse(parts[1], out var length))
            o.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, length));
        else
            throw new InvalidOperationException($"ReverseProxy:KnownNetworks: قيمة غير صالحة «{cidr}» (المطلوب مثل 172.16.0.0/12)");
    }
});

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    // طلب رمز OTP: حد لكل IP (حد كل رقم يُطبَّق داخل OtpService)
    o.AddPolicy("otp-request", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(15) }));
    o.AddPolicy("otp-verify", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(15) }));
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsJsonAsync(new { message = "طلبات كثيرة جداً. يرجى المحاولة بعد قليل." }, ct);
    };
});
// Health Checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<NoorDbContext>();

// Identity
builder.Services.AddIdentityCore<User>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddSignInManager()
.AddErrorDescriber<ArabicIdentityErrorDescriber>()
.AddEntityFrameworkStores<NoorDbContext>()
.AddDefaultTokenProviders();

// JWT — من User Secrets (تطوير) أو متغيرات البيئة Jwt__Key / NOOR_JWT_KEY (إنتاج)
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? Environment.GetEnvironmentVariable("JWT__Key")
    ?? Environment.GetEnvironmentVariable("NOOR_JWT_KEY");
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "Jwt:Key غير موجود أو قصير. عيّنه عبر: dotnet user-secrets set \"Jwt:Key\" \"<مفتاح-32-حرفاً-على-الأقل>\" أو متغير البيئة Jwt__Key");

var jwtIssuer   = builder.Configuration["Jwt:Issuer"]   ?? "NoorPlatform";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "NoorPlatformClients";
var key         = Encoding.UTF8.GetBytes(jwtKey);

builder.Services.AddAuthentication(x =>
{
    x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    x.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(x =>
{
    x.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    x.SaveToken = true;
    x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey         = new SymmetricSecurityKey(key),
        ValidateIssuer           = true,
        ValidIssuer              = jwtIssuer,
        ValidateAudience         = true,
        ValidAudience            = jwtAudience,
        ClockSkew                = TimeSpan.FromMinutes(1)
    };
    x.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var um = context.HttpContext.RequestServices.GetRequiredService<UserManager<User>>();
            var id = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var stamp = context.Principal?.FindFirst("stamp")?.Value;
            var user = id == null ? null : await um.FindByIdAsync(id);
            if (user == null || !user.IsActive || user.SecurityStamp != stamp)
                context.Fail("invalid");
            else
                context.HttpContext.Items[MustChangePasswordGuard.ItemKey] = user.MustChangePassword;
        },
        OnAuthenticationFailed = context =>
        {
            if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
                context.Response.Headers.Append("Token-Expired", "true");
            return Task.CompletedTask;
        }
    };
});

// Authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly",       policy => policy.RequireRole("Admin"));
    options.AddPolicy("TeacherOrAdmin",  policy => policy.RequireRole("Admin", "Teacher"));
    options.AddPolicy("StudentOrParent", policy => policy.RequireRole("Student", "Parent"));
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("Development", b =>
        b.SetIsOriginAllowed(_ => true).AllowAnyMethod().AllowAnyHeader());

    options.AddPolicy("Production", b =>
    b.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>())
     .AllowAnyMethod().AllowAnyHeader());
});

// ─── HttpClient لخدمة واتساب ───
builder.Services.AddHttpClient("WhatsApp", client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Noor Platform API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new()
    {
        Description = "أدخل التوكن: Bearer {token}",
        Name        = "Authorization",
        In          = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type        = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme      = "Bearer"
    });
    c.AddSecurityRequirement(new()
    {
        {
            new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// أول وسيط: كل ما بعده (حدّ الطلبات، السجلات، HTTPS) يرى عنوان الزائر الحقيقي
app.UseForwardedHeaders();

// أداء: ضغط استجابات JSON والملفات الثابتة (index.html و app.css و JS) لتسريع فتح الصفحات خاصة على شبكات الجوال
app.UseResponseCompression();

// Seed
using (var scope = app.Services.CreateScope())
{
    var services    = scope.ServiceProvider;
    var context     = services.GetRequiredService<NoorDbContext>();
    var userManager = services.GetRequiredService<UserManager<User>>();
    if (!app.Environment.IsEnvironment("Testing"))
    {
        // ترحيلات نقل البيانات (مثل نسخ سجل التدقيق) قد تتجاوز المهلة الافتراضية 30 ثانية على قاعدة كبيرة
        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
        await context.Database.MigrateAsync();
        context.Database.SetCommandTimeout((int?)null);
    }
    await DbInitializer.SeedAsync(context, userManager, app.Environment.IsProduction());
    // المستوى يُحسب من الأجزاء المحفوظة: تصحيح مستويات الطلاب المُدخلة يدوياً سابقاً (لا يغيّر إلا المختلف)
    await NoorPlatform.Api.Services.StudentLevelService.RecalculateAllAsync(context);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Noor Platform API v1");
        c.RoutePrefix = "swagger";
    });
}

// ─── Global Exception Handler ───
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json; charset=utf-8";
        var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        var message = app.Environment.IsDevelopment()
            ? error?.Error?.Message ?? "خطأ غير متوقع"
            : "حدث خطأ في الخادم. يرجى المحاولة لاحقاً.";
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalExceptionHandler");
        logger.LogError(error?.Error, "Unhandled exception at {Path}", context.Request.Path);
        await context.Response.WriteAsJsonAsync(new { message, statusCode = 500 });
    });
});
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

var corsPolicy = app.Environment.IsDevelopment() ? "Development" : "Production";
app.UseCors(corsPolicy);

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<BlockLibraryUploadsMiddleware>();

app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<MustChangePasswordGuard>();
app.UseAuthorization();

var defaultFilesOptions = new DefaultFilesOptions();
defaultFilesOptions.DefaultFileNames.Clear();
defaultFilesOptions.DefaultFileNames.Add("landing.html");
app.UseDefaultFiles(defaultFilesOptions);
app.UseStaticFiles(new StaticFileOptions
{
    // التخزين في المتصفح: الملفات ذات الإصدار (?v=) والخطوط وصفحات المصحف لا تتغير فتُحفظ سنة،
    // وبقية الملفات (الصفحات، sw.js) يُتحقق منها في كل مرة عبر ETag فتصل التحديثات فوراً.
    OnPrepareResponse = ctx =>
    {
        var request = ctx.Context.Request;
        var path = request.Path.Value ?? string.Empty;
        var immutable = request.Query.ContainsKey("v")
            || path.StartsWith("/fonts/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/mushaf/", StringComparison.OrdinalIgnoreCase);
        ctx.Context.Response.Headers.CacheControl = immutable
            ? "public, max-age=31536000, immutable"
            : "no-cache";
    }
});

app.MapHealthChecks("/api/health");
app.MapControllers();

app.Run();

// ─── مطلوب لاختبارات التكامل (WebApplicationFactory) ───
public partial class Program { }
