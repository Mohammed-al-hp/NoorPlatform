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
/// «نجم الشهر» في الحلقة: صاحب أعلى نقاط في حلقته من اليوم الأول في الشهر حتى آخره.
/// المحفّظ يرى ترتيب حلقاته ويسجّل تسليم مكافأة نجم الشهر الماضي،
/// والطالب وولي الأمر يريان ترتيب الطالب في حلقته هذا الشهر.
/// </summary>
[ApiController]
[Route("api/circle-stars")]
[Authorize]
public class CircleStarsController : ControllerBase
{
    private const int MaxRewardLength = 200;
    private readonly NoorDbContext _context;
    private readonly CircleStarService _stars;
    private readonly InAppNotificationService _notifications;

    public CircleStarsController(NoorDbContext context, CircleStarService stars, InAppNotificationService notifications)
    {
        _context = context;
        _stars = stars;
        _notifications = notifications;
    }

    // GET /api/circle-stars — بطاقات حلقات المحفّظ (أو كل الحلقات للإدارة): متصدر هذا الشهر ونجم الشهر الماضي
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
            var current = await _stars.GetCircleMonthAsync(id, StarMonth.Current);
            var previous = await _stars.GetCircleMonthAsync(id, StarMonth.Previous);
            if (current == null || previous == null || current.Ranks.Count == 0) continue;
            result.Add(new
            {
                circleId = id,
                circleName = current.CircleName,
                studentCount = current.Ranks.Count,
                currentMonth = MonthSummary(current, top: 3),
                previousMonth = MonthSummary(previous, top: 3)
            });
        }
        return Ok(result);
    }

    // GET /api/circle-stars/circle/{circleId}?month=2026-11-01 — الترتيب الكامل لحلقة في شهر
    [HttpGet("circle/{circleId:int}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetCircle(int circleId, [FromQuery] DateTime? month)
    {
        if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, circleId))
            return Forbid();

        var monthStart = StarMonth.StartOf(month ?? LibyaTime.Today);
        if (monthStart > StarMonth.Current)
            return BadRequest(new { message = "لا يمكن عرض شهر لم يبدأ بعد" });

        var data = await _stars.GetCircleMonthAsync(circleId, monthStart);
        if (data == null)
            return NotFound(new { message = "الحلقة غير موجودة" });

        return Ok(MonthSummary(data, top: int.MaxValue));
    }

    // GET /api/circle-stars/student/{studentId} — ترتيب الطالب في حلقته هذا الشهر (للطالب وولي أمره ومحفّظه)
    [HttpGet("student/{studentId:int}")]
    public async Task<IActionResult> GetStudentStanding(int studentId)
    {
        if (!await AuthorizationHelpers.CanAccessStudentAsync(_context, User, studentId))
            return Forbid();
        return await StandingAsync(studentId);
    }

    // GET /api/circle-stars/my — اختصار للطالب نفسه (الهوية من التوكن)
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

    // POST /api/circle-stars/award — المحفّظ يسجّل أنه سلّم مكافأة نجم الشهر
    [HttpPost("award")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> Award([FromBody] AwardCircleStarRequest request)
    {
        if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, request.CircleId))
            return Forbid();

        var reward = request.Reward?.Trim() ?? string.Empty;
        if (reward.Length == 0)
            return BadRequest(new { message = "اكتب المكافأة التي سُلّمت للطالب (مثل: مصحف، كتاب، شهادة تقدير)" });
        if (reward.Length > MaxRewardLength)
            return BadRequest(new { message = $"وصف المكافأة طويل جداً (الحد {MaxRewardLength} حرف)" });

        var monthStart = StarMonth.StartOf(request.MonthStart ?? StarMonth.Previous);
        if (monthStart > StarMonth.Current)
            return BadRequest(new { message = "لا يمكن تكريم شهر لم يبدأ بعد" });

        var month = await _stars.GetCircleMonthAsync(request.CircleId, monthStart);
        if (month == null)
            return NotFound(new { message = "الحلقة غير موجودة" });

        var star = month.Stars.FirstOrDefault(s => s.Points.StudentId == request.StudentId);
        if (star == null)
            return BadRequest(new { message = "هذا الطالب ليس صاحب أعلى نقاط في الحلقة لهذا الشهر" });

        if (await _context.CircleStarAwards.AnyAsync(a => a.CircleId == request.CircleId && a.MonthStart == monthStart))
            return Conflict(new { message = "سُجّلت مكافأة نجم هذا الشهر مسبقاً لهذه الحلقة" });

        var award = new CircleStarAward
        {
            CircleId = request.CircleId,
            MonthStart = monthStart,
            StudentId = request.StudentId,
            Points = star.Points.Total,
            Reward = reward,
            AwardedByUserId = AuthorizationHelpers.GetUserId(User)!.Value
        };
        _context.CircleStarAwards.Add(award);
        await _context.SaveChangesAsync();

        await _notifications.NotifyStudentAndGuardianAsync(request.StudentId, NotificationKinds.System,
            $"🌟 {star.Points.FullName} نجم حلقة {month.CircleName}",
            $"مبارك! حصل {star.Points.FullName} على أعلى نقاط في حلقة {month.CircleName} " +
            $"لشهر {ArabicDate.Month(monthStart)} بمجموع {star.Points.Total} نقطة، وكُرّم بـ: {reward}. بارك الله فيه وزاده حرصاً.",
            "dashboard");

        return Ok(new { message = "تم تسجيل تكريم نجم الشهر وإبلاغ الطالب وولي أمره", award.Id });
    }

    // DELETE /api/circle-stars/award/{id} — التراجع عن تسجيل مكافأة سُجّلت بالخطأ
    [HttpDelete("award/{id:int}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> RemoveAward(int id)
    {
        var award = await _context.CircleStarAwards.FindAsync(id);
        if (award == null)
            return NotFound(new { message = "التكريم غير موجود" });
        if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, award.CircleId))
            return Forbid();

        _context.CircleStarAwards.Remove(award);
        await _context.SaveChangesAsync();
        return Ok(new { message = "تم إلغاء تسجيل التكريم" });
    }

    private async Task<IActionResult> StandingAsync(int studentId)
    {
        var circleId = await _stars.GetStudentCircleIdAsync(studentId);
        if (circleId == null)
            return Ok(new { hasCircle = false });

        var current = await _stars.GetCircleMonthAsync(circleId.Value, StarMonth.Current);
        var previous = await _stars.GetCircleMonthAsync(circleId.Value, StarMonth.Previous);
        if (current == null || previous == null)
            return Ok(new { hasCircle = false });

        var me = current.Ranks.FirstOrDefault(r => r.Points.StudentId == studentId);
        var ahead = me == null ? null : current.Ranks.LastOrDefault(r => r.Rank < me.Rank);

        return Ok(new
        {
            hasCircle = true,
            circleId = current.CircleId,
            circleName = current.CircleName,
            monthStart = current.MonthStart.ToString("yyyy-MM-dd"),
            monthLabel = ArabicDate.Month(current.MonthStart),
            rank = me?.Rank,
            studentCount = current.Ranks.Count,
            points = me?.Points.Total ?? 0,
            recitationPoints = me?.Points.Recitation ?? 0,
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
            previousMonth = new
            {
                monthLabel = ArabicDate.Month(previous.MonthStart),
                stars = previous.Stars.Select(s => new
                {
                    studentId = s.Points.StudentId,
                    fullName = s.Points.FullName,
                    points = s.Points.Total,
                    isMe = s.Points.StudentId == studentId
                }),
                reward = previous.Award?.Reward
            },
            starCount = await _stars.CountStarsAsync(studentId)
        });
    }

    private static object MonthSummary(CircleMonth month, int top) => new
    {
        circleId = month.CircleId,
        circleName = month.CircleName,
        monthStart = month.MonthStart.ToString("yyyy-MM-dd"),
        monthLabel = ArabicDate.Month(month.MonthStart),
        isCurrent = month.MonthStart == StarMonth.Current,
        stars = month.Stars.Select(s => new
        {
            studentId = s.Points.StudentId,
            fullName = s.Points.FullName,
            points = s.Points.Total
        }),
        ranking = month.Ranks.Take(top).Select(r => new
        {
            rank = r.Rank,
            studentId = r.Points.StudentId,
            fullName = r.Points.FullName,
            points = r.Points.Total,
            hifzPoints = r.Points.Hifz,
            matnPoints = r.Points.Matn,
            attendancePoints = r.Points.Attendance
        }),
        award = month.Award == null ? null : new
        {
            id = month.Award.Id,
            studentId = month.Award.StudentId,
            reward = month.Award.Reward,
            awardedAt = month.Award.AwardedAt
        }
    };
}

public class AwardCircleStarRequest
{
    public int CircleId { get; set; }
    public int StudentId { get; set; }
    /// <summary>أي يوم من الشهر المقصود؛ الافتراضي الشهر الماضي.</summary>
    public DateTime? MonthStart { get; set; }
    public string? Reward { get; set; }
}
