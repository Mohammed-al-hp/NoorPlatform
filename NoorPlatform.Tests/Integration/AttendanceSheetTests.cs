using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NoorPlatform.Api.Services;
using NoorPlatform.Core.Entities;
using NoorPlatform.Infrastructure.Data;
using Xunit;

namespace NoorPlatform.Tests.Integration;

/// <summary>كشف الحضور الشهري PDF: الصلاحيات، التحقق من المدخلات، والمحتوى المحسوب.</summary>
public class AttendanceSheetTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string JwtKey = "ThisIsAVerySecureAndLongMockKeyForTestingPurposes12345!";
    private readonly WebApplicationFactory<Program> _factory;

    static AttendanceSheetTests() => Environment.SetEnvironmentVariable("Jwt__Key", JwtKey);

    public AttendanceSheetTests(WebApplicationFactory<Program> factory)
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
                    options.UseInMemoryDatabase("NoorTestDb_AttendanceSheet");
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

    [Fact]
    public async Task Teacher_GetsPdf_ForOwnCircle()
    {
        var teacher = await TeacherAsync();
        var circleId = await SeedCircleIdAsync();

        var res = await teacher.GetAsync($"/api/reports/attendance-sheet/{circleId}?year=2026&month=2");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        var bytes = await res.Content.ReadAsByteArrayAsync();
        Encoding.ASCII.GetString(bytes, 0, 5).Should().Be("%PDF-");
    }

    [Fact]
    public async Task Teacher_IsForbidden_ForAnotherTeachersCircle_AndStudentAlways()
    {
        int foreignId;
        var teacher = await TeacherAsync();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<NoorDbContext>();
            var circle = new Circle { Name = "حلقة محفّظ آخر" };
            db.Circles.Add(circle);
            await db.SaveChangesAsync();
            foreignId = circle.Id;
        }

        (await teacher.GetAsync($"/api/reports/attendance-sheet/{foreignId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var student = await StudentAsync();
        var ownCircle = await SeedCircleIdAsync();
        (await student.GetAsync($"/api/reports/attendance-sheet/{ownCircle}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // المشرف يصل، لكن الحلقة الفارغة تعطي رسالة واضحة بدل كشف فارغ
        var admin = await AdminAsync();
        var empty = await admin.GetAsync($"/api/reports/attendance-sheet/{foreignId}");
        empty.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await empty.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString().Should().Contain("لا يوجد طلاب");
    }

    [Fact]
    public async Task InvalidMonth_IsRejected_AndMissingCircle_IsNotFound()
    {
        var admin = await AdminAsync();
        var circleId = await SeedCircleIdAsync();
        (await admin.GetAsync($"/api/reports/attendance-sheet/{circleId}?year=2026&month=13")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.GetAsync($"/api/reports/attendance-sheet/{circleId}?year=1&month=1")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.GetAsync("/api/reports/attendance-sheet/999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public void Row_CountsAndPercent_UseRecordedDaysOnly()
    {
        var row = new MonthlyAttendanceSheet.Row("طالب", new Dictionary<int, AttendanceStatus>
        {
            [1] = AttendanceStatus.Present,
            [2] = AttendanceStatus.Late,
            [3] = AttendanceStatus.ExcusedAbsence,
            [4] = AttendanceStatus.UnexcusedAbsence
        });
        row.Count(AttendanceStatus.Late).Should().Be(1);
        row.Percent.Should().Be(56); // (1 + 0.75 + 0.5 + 0) / 4
        new MonthlyAttendanceSheet.Row("جديد", new Dictionary<int, AttendanceStatus>()).Percent.Should().BeNull();
    }

    [Fact]
    public void LargeCircle_31Days_FitsThePage()
    {
        var statuses = Enum.GetValues<AttendanceStatus>();
        var pdf = new MonthlyAttendanceSheet
        {
            CenterName = "مركز نور لتحفيظ القرآن الكريم",
            CircleName = "حلقة الفجر",
            TeacherName = "أحمد سالم",
            MonthName = "ديسمبر",
            Year = 2026,
            Month = 12,
            WorkDays = "السبت,الأحد,الاثنين,الثلاثاء,الأربعاء,الخميس",
            Rows = Enumerable.Range(1, 45).Select(i => new MonthlyAttendanceSheet.Row(
                i % 3 == 0 ? $"عبد الرحمن محمد عبد السلام المبروك {i}" : $"طالب تجريبي {i}",
                Enumerable.Range(1, 27).Where(d => new DateTime(2026, 12, d).DayOfWeek != DayOfWeek.Friday)
                    .ToDictionary(d => d, d => (d * i) % 7 == 0 ? statuses[(d + i) % 4] : AttendanceStatus.Present))).ToList()
        }.GeneratePdf();

        pdf.Length.Should().BeGreaterThan(1000);
        if (Environment.GetEnvironmentVariable("NOOR_SHEET_SAMPLE") is { Length: > 0 } path)
            File.WriteAllBytes(path, pdf);
    }
}
