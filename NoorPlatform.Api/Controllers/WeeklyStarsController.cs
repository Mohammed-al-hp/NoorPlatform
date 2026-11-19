using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Api.Security;
using NoorPlatform.Api.Services;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;

namespace NoorPlatform.Api.Controllers;

/// <summary>
/// نجم الحلقة الأسبوعي: صاحب أعلى نقاط في الحلقة من السبت إلى الجمعة.
/// المحفّظ يرى ترتيب حلقاته ويسجّل تسليم المكافأة، والطالب وولي الأمر يريان ترتيب الطالب في حلقته.
/// </summary>
[ApiController]
[Route("api/weekly-stars")]
[Authorize]
public class WeeklyStarsController : ControllerBase
{
    private const int MaxRewardLength = 200;
    private readonly NoorDbContext _context;
    private readonly WeeklyStarService _stars;
    private readonly InAppNotificationService _notifications;

    public WeeklyStarsController(NoorDbContext context, WeeklyStarService stars, InAppNotificationService notifications)
    {
        _context = context;
        _stars = stars;
        _notifications = notifications;
    }

    // GET /api/weekly-stars — بطاقات حلقات المحفّظ (أو كل الحلقات للإدارة): متصدر هذا الأسبوع ونجم الأسبوع الماضي
    [HttpGet]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetMyCircles()
    {
        var userId = AuthorizationHelpers.GetUserId(User);
        var circles = _context.Circles.AsNoTracking();
        if (!User.IsInRole("Admin"))
            circles = circles.Where(c => c.Teacher != null && c.Teacher.UserId == userId);

        var circleIds = await circles.OrderBy(c => c.IsExtra).ThenBy(c => c.Name).Select(c => c.Id).ToListAsync();

        var result = new List<object>();
        foreach (var id in circleIds)
        {
            var current = await _stars.GetCircleWeekAsync(id, StudyWeek.Current);
            var previous = await _stars.GetCircleWeekAsync(id, StudyWeek.Previous);
            if (current == null || previous == null || current.Ranks.Count == 0) continue;
            result.Add(new
            {
                circleId = id,
                circleName = current.CircleName,
                studentCount = current.Ranks.Count,
                currentWeek = WeekSummary(current, top: 3),
                previousWeek = WeekSummary(previous, top: 3)
            });
        }
        return Ok(result);
    }

    // GET /api/weekly-stars/circle/{circleId}?week=2026-11-15 — الترتيب الكامل لحلقة في أسبوع
    [HttpGet("circle/{circleId:int}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetCircle(int circleId, [FromQuery] DateTime? week)
    {
        if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, circleId))
            return Forbid();

        var weekStart = StudyWeek.StartOf(week ?? LibyaTime.Today);
        if (weekStart > StudyWeek.Current)
            return BadRequest(new { message = "لا يمكن عرض أسبوع لم يبدأ بعد" });

        var data = await _stars.GetCircleWeekAsync(circleId, weekStart);
        if (data == null)
            return NotFound(new { message = "الحلقة غير موجودة" });

        return Ok(WeekSummary(data, top: int.MaxValue));
    }

    // GET /api/weekly-stars/student/{studentId} — ترتيب الطالب في حلقته هذا الأسبوع (للطالب وولي أمره ومحفّظه)
    [HttpGet("student/{studentId:int}")]
    public async Task<IActionResult> GetStudentStanding(int studentId)
    {
        if (!await AuthorizationHelpers.CanAccessStudentAsync(_context, User, studentId))
            return Forbid();
        return await StandingAsync(studentId);
    }

    // GET /api/weekly-stars/my — اختصار للطالب نفسه (الهوية من التوكن)
    [HttpGet("my")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMyStanding()
    {
        var userId = AuthorizationHelpers.GetUserId(User);
        var studentId = await _context.Students.Where(s => s.UserId == userId).Select(s => (int?)s.Id).FirstOrDefaultAsync();
        if (studentId == null)
            return NotFound(new { message = "لم يُعثر على بيانات الطالب" });
        return await StandingAsync(studentId.Value);
    }

    // POST /api/weekly-stars/award — المحفّظ يسجّل أنه سلّم مكافأة نجم الأسبوع
    [HttpPost("award")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> Award([FromBody] AwardWeeklyStarRequest request)
    {
        if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, request.CircleId))
            return Forbid();

        var reward = request.Reward?.Trim() ?? string.Empty;
        if (reward.Length == 0)
            return BadRequest(new { message = "اكتب المكافأة التي سُلّمت للطالب (مثل: مصحف، كتاب، شهادة تقدير)" });
        if (reward.Length > MaxRewardLength)
            return BadRequest(new { message = $"وصف المكافأة طويل جداً (الحد {MaxRewardLength} حرف)" });

        var weekStart = StudyWeek.StartOf(request.WeekStart ?? StudyWeek.Previous);
        if (weekStart > StudyWeek.Current)
            return BadRequest(new { message = "لا يمكن تكريم أسبوع لم يبدأ بعد" });

        var week = await _stars.GetCircleWeekAsync(request.CircleId, weekStart);
        if (week == null)
            return NotFound(new { message = "الحلقة غير موجودة" });

        var star = week.Stars.FirstOrDefault(s => s.Points.StudentId == request.StudentId);
        if (star == null)
            return BadRequest(new { message = "هذا الطالب ليس صاحب أعلى نقاط في الحلقة لهذا الأسبوع" });

        if (await _context.WeeklyStarAwards.AnyAsync(a => a.CircleId == request.CircleId && a.WeekStart == weekStart))
            return Conflict(new { message = "سُجّلت مكافأة نجم هذا الأسبوع مسبقاً لهذه الحلقة" });

        var award = new WeeklyStarAward
        {
            CircleId = request.CircleId,
            WeekStart = weekStart,
            StudentId = request.StudentId,
            WeekPoints = star.Points.Total,
            Reward = reward,
            AwardedByUserId = AuthorizationHelpers.GetUserId(User)!.Value
        };
        _context.WeeklyStarAwards.Add(award);
        await _context.SaveChangesAsync();

        await _notifications.NotifyStudentAndGuardianAsync(request.StudentId, NotificationKinds.System,
            $"🌟 {star.Points.FullName} نجم حلقة {week.CircleName}",
            $"مبارك! حصل {star.Points.FullName} على أعلى نقاط في حلقة {week.CircleName} " +
            $"({ArabicDate.WeekRange(weekStart)}) بمجموع {star.Points.Total} نقطة، وكُرّم بـ: {reward}. بارك الله فيه وزاده حرصاً.",
            "weeklyStar");

        return Ok(new { message = "تم تسجيل تكريم نجم الأسبوع وإبلاغ الطالب وولي أمره", award.Id });
    }

    // DELETE /api/weekly-stars/award/{id} — التراجع عن تسجيل مكافأة سُجّلت بالخطأ
    [HttpDelete("award/{id:int}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> RemoveAward(int id)
    {
        var award = await _context.WeeklyStarAwards.FindAsync(id);
        if (award == null)
            return NotFound(new { message = "التكريم غير موجود" });
        if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, award.CircleId))
            return Forbid();

        _context.WeeklyStarAwards.Remove(award);
        await _context.SaveChangesAsync();
        return Ok(new { message = "تم إلغاء تسجيل التكريم" });
    }

    private async Task<IActionResult> StandingAsync(int studentId)
    {
        var circleId = await _stars.GetStudentCircleIdAsync(studentId);
        if (circleId == null)
            return Ok(new { hasCircle = false });

        var current = await _stars.GetCircleWeekAsync(circleId.Value, StudyWeek.Current);
        var previous = await _stars.GetCircleWeekAsync(circleId.Value, StudyWeek.Previous);
        if (current == null || previous == null)
            return Ok(new { hasCircle = false });

        var me = current.Ranks.FirstOrDefault(r => r.Points.StudentId == studentId);
        var ahead = me == null ? null : current.Ranks.LastOrDefault(r => r.Rank < me.Rank);
        var previousStars = previous.Stars.Select(s => new
        {
            studentId = s.Points.StudentId,
            fullName = s.Points.FullName,
            points = s.Points.Total,
            isMe = s.Points.StudentId == studentId
        }).ToList();

        return Ok(new
        {
            hasCircle = true,
            circleId = current.CircleId,
            circleName = current.CircleName,
            weekStart = current.WeekStart.ToString("yyyy-MM-dd"),
            weekLabel = ArabicDate.WeekRange(current.WeekStart),
            rank = me?.Rank,
            studentCount = current.Ranks.Count,
            points = me?.Points.Total ?? 0,
            hifzPoints = me == null ? 0 : me.Points.Hifz + me.Points.Matn,
            attendancePoints = me?.Points.Attendance ?? 0,
            // كم نقطة تفصله عن المركز الذي قبله — رسالة تحفيز بدل مقارنة مُحبطة بالأول
            pointsToNext = ahead == null || me == null ? 0 : ahead.Points.Total - me.Points.Total + 1,
            isLeader = me is { Rank: 1 } && me.Points.Total > 0,
            top = current.Ranks.Take(5).Select(r => new
            {
                rank = r.Rank,
                studentId = r.Points.StudentId,
                fullName = r.Points.FullName,
                points = r.Points.Total,
                isMe = r.Points.StudentId == studentId
            }),
            previousWeek = new
            {
                weekLabel = ArabicDate.WeekRange(previous.WeekStart),
                stars = previousStars,
                reward = previous.Award?.Reward
            },
            starCount = await _stars.CountStarsAsync(studentId)
        });
    }

    private static object WeekSummary(CircleWeek week, int top) => new
    {
        circleId = week.CircleId,
        circleName = week.CircleName,
        weekStart = week.WeekStart.ToString("yyyy-MM-dd"),
        weekLabel = ArabicDate.WeekRange(week.WeekStart),
        isCurrent = week.WeekStart == StudyWeek.Current,
        stars = week.Stars.Select(s => new
        {
            studentId = s.Points.StudentId,
            fullName = s.Points.FullName,
            points = s.Points.Total
        }),
        ranking = week.Ranks.Take(top).Select(r => new
        {
            rank = r.Rank,
            studentId = r.Points.StudentId,
            fullName = r.Points.FullName,
            points = r.Points.Total,
            hifzPoints = r.Points.Hifz,
            matnPoints = r.Points.Matn,
            attendancePoints = r.Points.Attendance
        }),
        award = week.Award == null ? null : new
        {
            id = week.Award.Id,
            studentId = week.Award.StudentId,
            reward = week.Award.Reward,
            awardedAt = week.Award.AwardedAt
        }
    };
}

public class AwardWeeklyStarRequest
{
    public int CircleId { get; set; }
    public int StudentId { get; set; }
    /// <summary>أي يوم من الأسبوع المقصود؛ الافتراضي الأسبوع الماضي.</summary>
    public DateTime? WeekStart { get; set; }
    public string? Reward { get; set; }
}
