using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;
using Xunit;

namespace NoorPlatform.Tests.Integration;

/// <summary>نجم الشهر في الحلقة، بطاقة «اليوم»، مراسلة الطالب، وطلبات الإذن.</summary>
public class EngagementTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string JwtKey = "ThisIsAVerySecureAndLongMockKeyForTestingPurposes12345!";
    private readonly WebApplicationFactory<Program> _factory;

    static EngagementTests()
    {
        Environment.SetEnvironmentVariable("Jwt__Key", JwtKey);
    }

    public EngagementTests(WebApplicationFactory<Program> factory)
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
                    options.UseInMemoryDatabase("NoorTestDb_Engagement");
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
    private Task<HttpClient> ParentAsync() => LoginAsync("0921234567", "Parent123!");
    private Task<HttpClient> StudentAsync() => LoginAsync("0931234567", "Student123!");

    private async Task<T> Db<T>(Func<NoorDbContext, Task<T>> action)
    {
        using var scope = _factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<NoorDbContext>());
    }

    private Task<int> StudentIdAsync() =>
        Db(db => db.Students.Where(s => s.User.UserName == "218931234567").Select(s => s.Id).FirstAsync());

    private Task<int> CircleIdAsync() =>
        Db(db => db.Students.Where(s => s.User.UserName == "218931234567").Select(s => s.CircleId!.Value).FirstAsync());

    private Task<int> TeacherIdAsync() =>
        Db(db => db.Teachers.Where(t => t.User.UserName == "218912345679").Select(t => t.Id).FirstAsync());

    // ─── نجم الشهر ───

    [Fact]
    public async Task MonthlyStar_TeacherSeesLeader_AwardsOnce_StudentSeesRank()
    {
        var teacher = await TeacherAsync();
        var studentId = await StudentIdAsync();
        var circleId = await CircleIdAsync();

        (await teacher.PostAsJsonAsync("/api/hifz", new { studentId, surahName = "النبأ", verses = "1-10", type = "Memorization", evaluation = "ممتاز" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var cards = await teacher.GetFromJsonAsync<JsonElement>("/api/circle-stars");
        var card = cards.EnumerateArray().First(c => c.GetProperty("circleId").GetInt32() == circleId);
        var leader = card.GetProperty("currentMonth").GetProperty("stars").EnumerateArray().First();
        leader.GetProperty("studentId").GetInt32().Should().Be(studentId);
        leader.GetProperty("points").GetInt32().Should().BeGreaterThanOrEqualTo(50);

        var award = new { circleId, studentId, monthStart = StarMonth.Current, reward = "مصحف هدية" };
        (await teacher.PostAsJsonAsync("/api/circle-stars/award", award)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await teacher.PostAsJsonAsync("/api/circle-stars/award", award)).StatusCode.Should().Be(HttpStatusCode.Conflict);

        var student = await StudentAsync();
        var standing = await student.GetFromJsonAsync<JsonElement>("/api/circle-stars/my");
        standing.GetProperty("rank").GetInt32().Should().Be(1);
        standing.GetProperty("isLeader").GetBoolean().Should().BeTrue();
        standing.GetProperty("starCount").GetInt32().Should().BeGreaterThanOrEqualTo(1);

        var parentUserId = await Db(db => db.Users.Where(u => u.UserName == "218921234567").Select(u => u.Id).FirstAsync());
        (await Db(db => db.UserNotifications.AnyAsync(n => n.UserId == parentUserId && n.Title.Contains("نجم حلقة"))))
            .Should().BeTrue("ولي الأمر يُبلَّغ بتكريم ابنه");
    }

    [Fact]
    public async Task Leaderboard_RanksByThisMonthsPoints_NotLifetimeTotal()
    {
        var teacher = await TeacherAsync();
        var studentId = await StudentIdAsync();
        (await teacher.PostAsJsonAsync("/api/hifz", new { studentId, surahName = "عبس", verses = "1-10", type = "Memorization", evaluation = "ممتاز" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var board = await (await AdminAsync()).GetFromJsonAsync<JsonElement>("/api/dashboard/leaderboard");
        var row = board.EnumerateArray().First(r => r.GetProperty("studentId").GetInt32() == studentId);
        var monthPoints = row.GetProperty("monthPoints").GetInt32();
        var lifetime = await Db(db => db.Students.Where(s => s.Id == studentId).Select(s => s.Points).FirstAsync());

        monthPoints.Should().BeGreaterThanOrEqualTo(50);
        row.GetProperty("points").GetInt32().Should().Be(monthPoints, "الترتيب بنقاط الشهر");
        row.GetProperty("totalPoints").GetInt32().Should().Be(lifetime);
        lifetime.Should().BeGreaterThan(monthPoints, "الطالب المزروع لديه رصيد قديم من قبل هذا الشهر");
    }

    [Fact]
    public async Task MonthlyStar_AwardRejected_ForStudentWhoIsNotTop()
    {
        var teacher = await TeacherAsync();
        var circleId = await CircleIdAsync();
        var res = await teacher.PostAsJsonAsync("/api/circle-stars/award",
            new { circleId, studentId = 999_999, monthStart = StarMonth.Previous, reward = "شهادة" });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MonthlyStar_StudentCannotSeeAnotherStudentsStanding()
    {
        var student = await StudentAsync();
        (await student.GetAsync("/api/circle-stars/student/999999")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await student.GetAsync("/api/circle-stars")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── بطاقة اليوم والإشعار ───

    [Fact]
    public async Task Today_ShowsSessionPoints_AndParentNotificationIsDetailed()
    {
        var teacher = await TeacherAsync();
        var studentId = await StudentIdAsync();
        (await teacher.PostAsJsonAsync("/api/hifz", new { studentId, surahName = "الملك", verses = "1-5", type = "Memorization", evaluation = "ممتاز" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var student = await StudentAsync();
        var today = await student.GetFromJsonAsync<JsonElement>("/api/today/my");
        today.GetProperty("sessions").EnumerateArray().Should().Contain(s => s.GetProperty("title").GetString()!.Contains("الملك"));
        today.GetProperty("pointsToday").GetInt32().Should().BeGreaterThanOrEqualTo(50);
        today.GetProperty("nextLesson").GetProperty("surahName").GetString().Should().NotBeNullOrEmpty();

        var parent = await ParentAsync();
        (await parent.GetAsync($"/api/today/{studentId}")).StatusCode.Should().Be(HttpStatusCode.OK);

        var parentUserId = await Db(db => db.Users.Where(u => u.UserName == "218921234567").Select(u => u.Id).FirstAsync());
        var body = await Db(db => db.UserNotifications
            .Where(n => n.UserId == parentUserId && n.Kind == "Hifz" && n.Body.Contains("الملك"))
            .Select(n => n.Body).FirstAsync());
        body.Should().Contain("+50 نقطة").And.Contain(ArabicDate.Format(LibyaTime.Today));
    }

    // ─── مراسلة الطالب ───

    [Fact]
    public async Task Student_MessagesTeacher_TeacherSeesItAndReplies()
    {
        var student = await StudentAsync();
        var teacherId = await TeacherIdAsync();

        var options = await student.GetFromJsonAsync<JsonElement>("/api/messages/compose-options");
        options.GetProperty("teachers").EnumerateArray().Select(t => t.GetProperty("id").GetInt32()).Should().Contain(teacherId);

        var send = await student.PostAsJsonAsync("/api/messages", new { recipientType = "Teacher", recipientTeacherId = teacherId, content = "هل الحلقة غداً في موعدها؟" });
        send.StatusCode.Should().Be(HttpStatusCode.OK);
        var rootId = (await send.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("messageId").GetInt32();

        var teacher = await TeacherAsync();
        var inbox = await teacher.GetFromJsonAsync<JsonElement>("/api/messages/inbox");
        var thread = inbox.EnumerateArray().First(t => t.GetProperty("id").GetInt32() == rootId);
        thread.GetProperty("senderRole").GetString().Should().Be("Student");

        (await teacher.PostAsJsonAsync($"/api/messages/{rootId}/reply", new { content = "نعم بإذن الله" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var threads = await student.GetFromJsonAsync<JsonElement>("/api/messages/threads");
        var mine = threads.EnumerateArray().First(t => t.GetProperty("id").GetInt32() == rootId);
        mine.GetProperty("hasUnread").GetBoolean().Should().BeTrue();
        mine.GetProperty("replies").EnumerateArray().Select(r => r.GetProperty("content").GetString()).Should().Contain("نعم بإذن الله");

        (await student.PostAsync("/api/messages/threads/read", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        threads = await student.GetFromJsonAsync<JsonElement>("/api/messages/threads");
        threads.EnumerateArray().First(t => t.GetProperty("id").GetInt32() == rootId)
            .GetProperty("hasUnread").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Student_CannotMessageTeacherOfAnotherCircle()
    {
        var student = await StudentAsync();
        var res = await student.PostAsJsonAsync("/api/messages", new { recipientType = "Teacher", recipientTeacherId = 999_999, content = "x" });
        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── طلب الإذن ───

    [Fact]
    public async Task LeaveRequest_Approved_RecordsExcusedAbsence_AndBlocksDuplicates()
    {
        var parent = await ParentAsync();
        var studentId = await StudentIdAsync();
        var teacherId = await TeacherIdAsync();
        var leaveDate = LibyaTime.Today.AddDays(5);

        var request = new { recipientType = "Teacher", recipientTeacherId = teacherId, kind = "LeaveRequest", studentId, leaveDate, content = "موعد عند الطبيب" };
        var send = await parent.PostAsJsonAsync("/api/messages", request);
        send.StatusCode.Should().Be(HttpStatusCode.OK);
        var rootId = (await send.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("messageId").GetInt32();

        (await parent.PostAsJsonAsync("/api/messages", request)).StatusCode.Should().Be(HttpStatusCode.Conflict);

        var teacher = await TeacherAsync();
        var pending = await teacher.GetFromJsonAsync<JsonElement>("/api/messages/pending-leaves/count");
        pending.GetProperty("count").GetInt32().Should().BeGreaterThanOrEqualTo(1);

        (await teacher.PostAsJsonAsync($"/api/messages/{rootId}/leave-decision", new { approve = true }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await teacher.PostAsJsonAsync($"/api/messages/{rootId}/leave-decision", new { approve = false }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        var attendance = await Db(db => db.Attendances.AsNoTracking()
            .FirstAsync(a => a.StudentId == studentId && a.Date == leaveDate));
        attendance.Status.Should().Be(AttendanceStatus.ExcusedAbsence);
        attendance.Note.Should().Contain("موعد عند الطبيب");

        var threads = await parent.GetFromJsonAsync<JsonElement>("/api/messages/threads");
        var thread = threads.EnumerateArray().First(t => t.GetProperty("id").GetInt32() == rootId);
        thread.GetProperty("leaveStatus").GetString().Should().Be("Approved");
        thread.GetProperty("replies").EnumerateArray().Should().Contain(r => r.GetProperty("content").GetString()!.Contains("تمت الموافقة"));
    }

    [Fact]
    public async Task LeaveRequest_Rejected_LeavesAttendanceUntouched()
    {
        var student = await StudentAsync();
        var studentId = await StudentIdAsync();
        var teacherId = await TeacherIdAsync();
        var leaveDate = LibyaTime.Today.AddDays(9);

        var send = await student.PostAsJsonAsync("/api/messages",
            new { recipientType = "Teacher", recipientTeacherId = teacherId, kind = "LeaveRequest", leaveDate, content = "سفر عائلي" });
        send.StatusCode.Should().Be(HttpStatusCode.OK);
        var rootId = (await send.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("messageId").GetInt32();

        var teacher = await TeacherAsync();
        (await teacher.PostAsJsonAsync($"/api/messages/{rootId}/leave-decision", new { approve = false, note = "لدينا اختبار في ذلك اليوم" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await Db(db => db.Attendances.AnyAsync(a => a.StudentId == studentId && a.Date == leaveDate))).Should().BeFalse();
    }

    [Fact]
    public async Task LeaveRequest_ValidatesDateRange_AndOwnership()
    {
        var parent = await ParentAsync();
        var teacherId = await TeacherIdAsync();
        var studentId = await StudentIdAsync();

        (await parent.PostAsJsonAsync("/api/messages", new { recipientType = "Teacher", recipientTeacherId = teacherId, kind = "LeaveRequest", studentId, leaveDate = LibyaTime.Today.AddDays(90), content = "x" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await parent.PostAsJsonAsync("/api/messages", new { recipientType = "Teacher", recipientTeacherId = teacherId, kind = "LeaveRequest", studentId = 999_999, leaveDate = LibyaTime.Today, content = "x" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task LeaveDecision_AdminCannotDecideTeachersRequest_TeacherCannotDecideGeneralMessage()
    {
        var parent = await ParentAsync();
        var teacherId = await TeacherIdAsync();
        var studentId = await StudentIdAsync();

        var leave = await parent.PostAsJsonAsync("/api/messages", new { recipientType = "Teacher", recipientTeacherId = teacherId, kind = "LeaveRequest", studentId, leaveDate = LibyaTime.Today.AddDays(20), content = "مناسبة عائلية" });
        var leaveId = (await leave.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("messageId").GetInt32();
        (await (await AdminAsync()).PostAsJsonAsync($"/api/messages/{leaveId}/leave-decision", new { approve = true }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden, "الطلب موجّه للمحفّظ لا للإدارة");

        var general = await parent.PostAsJsonAsync("/api/messages", new { recipientType = "Teacher", recipientTeacherId = teacherId, content = "شكراً" });
        var generalId = (await general.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("messageId").GetInt32();
        (await (await TeacherAsync()).PostAsJsonAsync($"/api/messages/{generalId}/leave-decision", new { approve = true }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
