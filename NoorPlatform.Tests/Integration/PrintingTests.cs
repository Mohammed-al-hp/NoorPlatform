using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NoorPlatform.Api.Services.Printing;
using NoorPlatform.Core.Entities;
using NoorPlatform.Infrastructure.Data;
using Xunit;

namespace NoorPlatform.Tests.Integration;

/// <summary>المطبوعات: الاستمارة، كشف الطلاب، التقارير بالأسماء، وملف Excel.</summary>
public class PrintingTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string JwtKey = "ThisIsAVerySecureAndLongMockKeyForTestingPurposes12345!";
    private readonly WebApplicationFactory<Program> _factory;

    static PrintingTests() => Environment.SetEnvironmentVariable("Jwt__Key", JwtKey);

    public PrintingTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    { "Jwt:Key", JwtKey },
                    { "Jwt:ExpiryDays", "1" }
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<NoorDbContext>>();
                services.RemoveAll<NoorDbContext>();
                services.AddDbContext<NoorDbContext>(options =>
                {
                    options.UseInMemoryDatabase("NoorTestDb_Printing");
                    options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning));
                });
            });
        });
    }

    private async Task<HttpClient> LoginAsync(string phone, string password)
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { Phone = phone, Password = password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private Task<HttpClient> AdminAsync() => LoginAsync("0912345678", "Admin123!");
    private Task<HttpClient> TeacherAsync() => LoginAsync("0912345679", "Teacher123!");
    private Task<HttpClient> StudentAsync() => LoginAsync("0931234567", "Student123!");

    private async Task<int> SeedCircleIdAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NoorDbContext>();
        return (await db.Students.Where(s => s.User.UserName == "218931234567").Select(s => s.CircleId).FirstAsync())!.Value;
    }

    /// <summary>عيّنات للمراجعة البصرية: عرّف NOOR_PRINT_SAMPLES بمسار مجلد.</summary>
    private static void Sample(string name, byte[] bytes)
    {
        if (Environment.GetEnvironmentVariable("NOOR_PRINT_SAMPLES") is { Length: > 0 } dir)
            File.WriteAllBytes(Path.Combine(dir, name), bytes);
    }

    private static int PageCount(byte[] pdf) =>
        Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page\b").Count;

    private static async Task<byte[]> PdfAsync(HttpClient client, string url)
    {
        var res = await client.GetAsync(url);
        res.StatusCode.Should().Be(HttpStatusCode.OK, url);
        res.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        return await res.Content.ReadAsByteArrayAsync();
    }

    [Fact]
    public async Task RegistrationForm_IsOnePage()
    {
        var pdf = await PdfAsync(await AdminAsync(), "/api/reports/registration-form");
        Sample("registration.pdf", pdf);
        PageCount(pdf).Should().Be(1);

        // حتى مع اسم مركز وعنوان طويلين
        PageCount(new RegistrationFormDocument
        {
            CenterName = "مركز الإمام نافع بن أبي نعيم المدني لتحفيظ القرآن الكريم وعلومه",
            Address = "مصراتة، شارع طرابلس، بجوار المسجد العالي", ContactPhone = "0912345678"
        }.GeneratePdf()).Should().Be(1);
    }

    [Fact]
    public async Task AllDocuments_AreGenerated_ForAdmin()
    {
        var admin = await AdminAsync();
        var circleId = await SeedCircleIdAsync();
        int studentId;
        using (var scope = _factory.Services.CreateScope())
            studentId = await scope.ServiceProvider.GetRequiredService<NoorDbContext>().Students
                .Where(s => s.User.UserName == "218931234567").Select(s => s.Id).FirstAsync();

        const string range = "from=2026-01-01&to=2030-12-31";
        foreach (var (name, url) in new[]
        {
            ("students.pdf", "students-list/pdf"), ("students-circle.pdf", $"students-list/pdf?circleId={circleId}"),
            ("daily.pdf", $"attendance-daily/{circleId}?date=2026-12-28"),
            ("monthly-blank.pdf", $"attendance-sheet/{circleId}?year=2026&month=12&blank=true"),
            ("certificate.pdf", $"certificate/{studentId}"), ("monthly-student.pdf", $"monthly/{studentId}"),
            ("r-attendance.pdf", $"summary/pdf?type=attendance&{range}"), ("r-hifz.pdf", $"summary/pdf?type=hifz&{range}&circleId={circleId}"),
            ("r-payments.pdf", $"summary/pdf?type=payments&{range}"), ("r-students.pdf", $"summary/pdf?type=students&{range}"),
            ("r-center.pdf", $"summary/pdf?type=center&{range}")
        })
        {
            var pdf = await PdfAsync(admin, "/api/reports/" + url);
            Encoding.ASCII.GetString(pdf, 0, 5).Should().Be("%PDF-");
            Sample(name, pdf);
            PageCount(pdf).Should().Be(1, name);
        }
    }

    /// <summary>نافذة المعاينة تستلم الملف داخل JSON حتى لا تلتقطه برامج التحميل (IDM).</summary>
    [Theory]
    [InlineData("registration-form", "application/pdf", "%PDF-")]
    [InlineData("students-list/excel", XlsxWriter.ContentType, "PK")]
    [InlineData("summary/pdf?type=hifz&from=2026-01-01&to=2030-12-31", "application/pdf", "%PDF-")]
    public async Task PreviewRequest_ReceivesFileInsideJson(string url, string contentType, string signature)
    {
        var admin = await AdminAsync();
        admin.DefaultRequestHeaders.Add(EmbeddedFileAttribute.HeaderName, "1");
        var res = await admin.GetAsync("/api/reports/" + url);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        res.Content.Headers.ContentDisposition.Should().BeNull();
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("contentType").GetString().Should().Be(contentType);
        Encoding.ASCII.GetString(json.GetProperty("content").GetBytesFromBase64()).Should().StartWith(signature);
    }

    [Fact]
    public async Task Summary_ListsStudentsByName()
    {
        var json = await (await AdminAsync()).GetFromJsonAsync<JsonElement>("/api/reports/summary?type=attendance&from=2026-01-01&to=2030-12-31");
        var data = json.GetProperty("data");
        var table = data.GetProperty("tables")[0];
        table.GetProperty("rows").GetArrayLength().Should().Be(data.GetProperty("studentsInScope").GetInt32()).And.BeGreaterThan(0);
        table.GetProperty("columns")[0].GetProperty("title").GetString().Should().Be("اسم الطالب");
    }

    [Fact]
    public async Task Excel_IsRealWorkbook_WithPhonesAsText()
    {
        var res = await (await AdminAsync()).GetAsync("/api/reports/students-list/excel");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var bytes = await res.Content.ReadAsByteArrayAsync();
        Sample("students.xlsx", bytes);
        using var zip = new ZipArchive(new MemoryStream(bytes));
        foreach (var entry in zip.Entries)
        {
            using var part = entry.Open();
            XDocument.Load(part).Root.Should().NotBeNull(entry.FullName);
        }

        // النص الخطر يبقى نصاً: لا صيغ، ومحارف XML مُهرَّبة
        var raw = XlsxWriter.Write("ورقة", "عنوان", new PrintTable("ج", [new("أ")], [["=1+1<&\u0001"], ["0912345678"]]));
        using var zip2 = new ZipArchive(new MemoryStream(raw));
        using var sheet = zip2.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var doc = XDocument.Load(sheet);
        doc.Descendants().Should().NotContain(e => e.Name.LocalName == "f");
        doc.Descendants().Where(e => e.Name.LocalName == "t").Select(e => e.Value).Should().Contain(["=1+1<&", "0912345678"]);
    }

    [Fact]
    public async Task Permissions_TeacherScoped_StudentForbidden()
    {
        var student = await StudentAsync();
        foreach (var url in new[] { "registration-form", "students-list/pdf", "students-list/excel" })
            (await student.GetAsync("/api/reports/" + url)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        int foreignId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<NoorDbContext>();
            var circle = new Circle { Name = "حلقة محفّظ آخر" };
            db.Circles.Add(circle);
            await db.SaveChangesAsync();
            foreignId = circle.Id;
        }
        var teacher = await TeacherAsync();
        foreach (var url in new[] { $"students-list/pdf?circleId={foreignId}", $"students-list/excel?circleId={foreignId}", $"attendance-daily/{foreignId}",
                     "summary/pdf?type=center&from=2026-01-01&to=2026-12-31", "summary?type=center&from=2026-01-01&to=2026-12-31" })
            (await teacher.GetAsync("/api/reports/" + url)).StatusCode.Should().Be(HttpStatusCode.Forbidden, url);
        (await teacher.GetAsync("/api/reports/students-list/pdf")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public void LongTable_SpansPages()
    {
        var pdf = new TableReportDocument
        {
            CenterName = "مركز نور", Title = "كشف بيانات الطلاب المسجلين", TotalLine = "الإجمالي: 80 طالب/ة",
            Summary = [("الطلاب", "80"), ("الحلقات", "5"), ("النسبة", "91%")],
            Tables = [new PrintTable("قائمة الطلاب", [new("اسم الطالب", 3, false), new("الحلقة"), new("هاتف ولي الأمر"), new("آخر محفوظ")],
                Enumerable.Range(1, 80).Select(i => new[] { $"عبد الرحمن محمد المبروك {i}" + (i % 2 == 0 ? " عبد السلام الهادي المصراتي الطرابلسي بن عبد القادر" : ""), "حلقة الفجر", "0912345678", "النبأ" }).ToList())],
            SignatureTitles = ["توقيع المحفّظ", "اعتماد إدارة المركز"]
        }.GeneratePdf();
        Sample("long.pdf", pdf);
        PageCount(pdf).Should().BeGreaterThan(1);
    }
}
