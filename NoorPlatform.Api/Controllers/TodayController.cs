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
/// بطاقة «اليوم» للطالب وولي الأمر: هل حضر، ماذا سمّع وبأي تقدير، كم نقطة اكتسب،
/// ما الدرس القادم، وأين هو في ترتيب حلقته هذا الشهر — في طلب واحد وبعبارة واضحة.
/// </summary>
[ApiController]
[Route("api/today")]
[Authorize]
public class TodayController : ControllerBase
{
    private readonly NoorDbContext _context;
    private readonly CircleStarService _stars;

    public TodayController(NoorDbContext context, CircleStarService stars)
    {
        _context = context;
        _stars = stars;
    }

    [HttpGet("my")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMine()
    {
        var userId = AuthorizationHelpers.GetUserId(User);
        var studentId = await _context.Students.Where(s => s.UserId == userId).Select(s => (int?)s.Id).FirstOrDefaultAsync();
        return studentId == null
            ? NotFound(new { message = "لم يُعثر على بيانات الطالب" })
            : await BuildAsync(studentId.Value);
    }

    [HttpGet("{studentId:int}")]
    public async Task<IActionResult> GetForStudent(int studentId)
    {
        if (!await AuthorizationHelpers.CanAccessStudentAsync(_context, User, studentId))
            return Forbid();
        return await BuildAsync(studentId);
    }

    private async Task<IActionResult> BuildAsync(int studentId)
    {
        var student = await _context.Students.AsNoTracking()
            .Where(s => s.Id == studentId)
            .Select(s => new
            {
                s.Id,
                s.User.FullName,
                s.CircleId,
                CircleName = s.Circle != null ? s.Circle.Name : null,
                TeacherName = s.Circle != null && s.Circle.Teacher != null ? s.Circle.Teacher.User.FullName : null,
                s.Points
            })
            .FirstOrDefaultAsync();
        if (student == null)
            return NotFound(new { message = "الطالب غير موجود" });

        var today = LibyaTime.Today;
        var tomorrow = today.AddDays(1);

        // الحضور الرئيسي لليوم: بدون حلقة أو في حلقة رسمية (الحلقات الإضافية لها سجل مستقل)
        var attendance = await _context.Attendances.AsNoTracking()
            .Where(a => a.StudentId == studentId && a.Date >= today && a.Date < tomorrow &&
                        (a.CircleId == null || !a.Circle!.IsExtra))
            .Select(a => new { a.Status, a.PointsAwarded })
            .FirstOrDefaultAsync();

        var hifz = await _context.HifzRecords.AsNoTracking()
            .Where(r => r.StudentId == studentId && r.Date >= today && r.Date < tomorrow)
            .OrderBy(r => r.Date)
            .ToListAsync();
        var matn = await _context.MatnRecords.AsNoTracking()
            .Where(r => r.StudentId == studentId && r.Date >= today && r.Date < tomorrow)
            .OrderBy(r => r.Date)
            .ToListAsync();

        var sessions = hifz.Select(r => new TodaySession(
                r.Type == RecordType.Revision ? "مراجعة" : "حفظ جديد",
                DescribeHifz(r),
                r.Evaluation,
                r.PointsAwarded,
                GradeScale.IsPassing(r.Evaluation)))
            .Concat(matn.Select(r => new TodaySession(
                r.Type == MatnRecordType.Revision ? "مراجعة متن" : "متن",
                string.IsNullOrWhiteSpace(r.Portion) ? r.MatnName : $"{r.MatnName} ({r.Portion})",
                r.Evaluation,
                r.PointsAwarded,
                GradeScale.IsPassing(r.Evaluation))))
            .ToList();

        var pointsToday = (attendance?.PointsAwarded ?? 0) + sessions.Sum(s => s.Points);

        var lastMemorization = await _context.HifzRecords.AsNoTracking()
            .Where(r => r.StudentId == studentId && r.Type == RecordType.Memorization)
            .OrderByDescending(r => r.Date).ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync();
        object? nextLesson = null;
        if (lastMemorization != null)
        {
            var surah = string.IsNullOrWhiteSpace(lastMemorization.ToSurahName) ? lastMemorization.SurahName : lastMemorization.ToSurahName;
            var (nextSurah, nextVerse) = NextLesson.Suggest(surah, NextLesson.LastVerse(lastMemorization.Verses), moveForward: false);
            nextLesson = new { surahName = nextSurah, fromVerse = nextVerse, text = $"سورة {nextSurah} من الآية {nextVerse}" };
        }

        object? month = null;
        if (student.CircleId != null)
        {
            var circleMonth = await _stars.GetCircleMonthAsync(student.CircleId.Value, StarMonth.Current);
            var me = circleMonth?.Ranks.FirstOrDefault(r => r.Points.StudentId == studentId);
            if (circleMonth != null && me != null)
                month = new
                {
                    rank = me.Rank,
                    studentCount = circleMonth.Ranks.Count,
                    points = me.Points.Total,
                    isLeader = me.Rank == 1 && me.Points.Total > 0
                };
        }

        var isFamily = User.IsInRole("Parent");
        return Ok(new
        {
            studentId = student.Id,
            fullName = student.FullName,
            circleName = student.CircleName,
            teacherName = student.TeacherName,
            date = today.ToString("yyyy-MM-dd"),
            dateLabel = ArabicDate.Format(today),
            attendance = attendance == null ? null : new
            {
                status = attendance.Status.ToString(),
                label = AttendanceLabel(attendance.Status)
            },
            sessions = sessions.Select(s => new
            {
                kind = s.Kind,
                title = s.Title,
                evaluation = s.Evaluation,
                points = s.Points,
                passed = s.Passed
            }),
            pointsToday,
            totalPoints = student.Points,
            nextLesson,
            month,
            message = Encouragement(student.FullName, attendance?.Status, sessions, isFamily)
        });
    }

    private sealed record TodaySession(string Kind, string Title, string? Evaluation, int Points, bool Passed);

    private static string DescribeHifz(HifzRecord r)
    {
        var title = string.IsNullOrWhiteSpace(r.ToSurahName) || r.ToSurahName == r.SurahName
            ? $"سورة {r.SurahName}"
            : $"من {r.SurahName} إلى {r.ToSurahName}";
        return string.IsNullOrWhiteSpace(r.Verses) ? title : $"{title} ({r.Verses})";
    }

    private static string AttendanceLabel(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present => "حاضر",
        AttendanceStatus.Late => "متأخر",
        AttendanceStatus.ExcusedAbsence => "غائب بإذن",
        _ => "غائب"
    };

    /// <summary>عبارة قصيرة تلخّص اليوم: تشجيع عند الإنجاز، وتنبيه لطيف عند الغياب أو الإعادة.</summary>
    private static string Encouragement(string name, AttendanceStatus? status, List<TodaySession> sessions, bool forParent)
    {
        var firstName = name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? name;
        var passed = sessions.Count(s => s.Passed);
        var failed = sessions.Count - passed;

        if (status is AttendanceStatus.UnexcusedAbsence)
            return forParent
                ? $"لم يحضر {firstName} الحلقة اليوم. نرجو متابعته في المراجعة بالبيت."
                : "افتقدناك اليوم في الحلقة! راجع حفظك حتى لا يفوتك شيء.";
        if (status is AttendanceStatus.ExcusedAbsence)
            return forParent
                ? $"{firstName} غائب بإذن اليوم. نسأل الله له التيسير."
                : "غيابك اليوم بإذن. نلقاك في الجلسة القادمة بإذن الله.";
        if (passed > 0 && failed == 0)
            return forParent
                ? $"ما شاء الله! سمّع {firstName} اليوم وأحسن. شجّعوه على الاستمرار."
                : "ما شاء الله! أحسنت اليوم، واصل على هذا الطريق 🌟";
        if (failed > 0)
            return forParent
                ? $"سمّع {firstName} اليوم ويحتاج إلى إعادة بعض المقطع. مراجعة قصيرة معه في البيت تفيده كثيراً."
                : "تحتاج إلى إعادة بعض المقطع. راجعه جيداً وستتقنه في المرة القادمة بإذن الله.";
        if (status is AttendanceStatus.Present or AttendanceStatus.Late)
            return forParent
                ? $"حضر {firstName} الحلقة اليوم."
                : "حضرت اليوم، بارك الله فيك. جهّز حفظك للجلسة القادمة.";
        return forParent
            ? $"لم تُسجَّل جلسة لـ{firstName} اليوم بعد."
            : "لم تُسجَّل جلسة اليوم بعد. استعد لتسميعك القادم.";
    }
}
