using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Api.Security;
using NoorPlatform.Api.Services;
using NoorPlatform.Api.Services.Printing;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Security.Claims;
using System.Text;

namespace NoorPlatform.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[EmbeddedFile]
public class ReportsController : ControllerBase
{
    private readonly NoorDbContext _context;

    public ReportsController(NoorDbContext context)
    {
        _context = context;
    }

    [HttpGet("certificate/{studentId}")]
    [Authorize(Roles = "Admin,Teacher,Parent,Student")]
    public async Task<IActionResult> GetCertificate(int studentId, [FromQuery] string? surah)
    {
        if (!await AuthorizationHelpers.CanAccessStudentAsync(_context, User, studentId))
            return Forbid();

        var student = await _context.Students
            .Include(s => s.User)
            .Include(s => s.Circle).ThenInclude(c => c!.Teacher)
            .Include(s => s.HifzRecords)
            .FirstOrDefaultAsync(s => s.Id == studentId);

        if (student == null)
            return NotFound(new { message = "الطالب غير موجود" });

        // المحفوظ بالترتيب العكسي (من الناس) حتى أبعد موضع في الحفظ الجديد
        var progress = (int)Math.Round(HifzProgressCalculator.Calculate(student.HifzRecords));
        var teacherName = student.Circle?.Teacher?.FullName ?? "—";
        var circleName = student.Circle?.Name ?? "—";
        // ─── إصلاح أمني: نص الإنجاز المخصص للمحفّظ/المشرف فقط — الطالب وولي الأمر يحصلان على النص المحسوب
        // من سجلات الحفظ الفعلية، لمنع إصدار شهادة بإنجاز غير حقيقي ───
        var isStaff = User.IsInRole("Admin") || User.IsInRole("Teacher");
        var customText = isStaff && !string.IsNullOrWhiteSpace(surah) ? surah.Trim() : null;
        if (customText is { Length: > 100 })
            return BadRequest(new { message = "نص الإنجاز طويل جداً (الحد 100 حرف)" });
        var achievement = customText ?? GetAchievementText(progress);

        var pdfBytes = GenerateCertificatePdf(
            student.User.FullName,
            teacherName,
            circleName,
            achievement,
            progress,
            await CenterNameAsync()
        );

        return File(pdfBytes, "application/pdf", $"شهادة_{student.User.FullName}.pdf");
    }

    [HttpPost("certificate/{studentId}/grant-badge")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GrantBadge(int studentId, [FromBody] GrantBadgeRequest request)
    {
        if (!await AuthorizationHelpers.CanAccessStudentAsync(_context, User, studentId))
            return Forbid();

        var student = await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == studentId);

        if (student == null)
            return NotFound(new { message = "الطالب غير موجود" });

        var badgeToGrant = "شهادة " + (request.Achievement ?? "تقدير");
        if (string.IsNullOrEmpty(student.Badges))
            student.Badges = badgeToGrant;
        else if (!student.Badges.Contains(badgeToGrant))
            student.Badges += $",{badgeToGrant}";

        var userId = AuthorizationHelpers.GetUserId(User);
        if (userId != null)
        {
            _context.AddActivity(new ActivityEntry
            {
                UserId = userId.Value,
                UserName = User.Identity?.Name ?? "User",
                ActivityType = "Certificate",
                Description = $"تم إصدار شهادة تقدير للطالب {student.User.FullName} ({request.Achievement})",
                Icon = "📜",
                Color = "text-teal-500"
            });
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = "تم منح الوسام بنجاح" });
    }

    [HttpGet("monthly/{studentId}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetMonthlyReport(int studentId, [FromQuery] int? month, [FromQuery] int? year)
    {
        if (!await AuthorizationHelpers.CanAccessStudentAsync(_context, User, studentId))
            return Forbid();

        var targetMonth = month ?? LibyaTime.Today.Month;
        var targetYear = year ?? LibyaTime.Today.Year;

        var student = await _context.Students.AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Circle).ThenInclude(c => c!.Teacher)
            .Include(s => s.Attendances.Where(a => a.Date.Month == targetMonth && a.Date.Year == targetYear))
            .Include(s => s.HifzRecords.Where(r => r.Date.Month == targetMonth && r.Date.Year == targetYear))
            .FirstOrDefaultAsync(s => s.Id == studentId);

        if (student == null)
            return NotFound(new { message = "الطالب غير موجود" });

        var monthAttendances = student.Attendances.ToList();
        var monthHifz = student.HifzRecords.ToList();

        var attendanceRate = (int)Math.Round(AttendanceScore.Percent(monthAttendances.Select(a => a.Status)));

        var totalVerses = monthHifz
            .Where(r => r.Type == RecordType.Memorization)
            .Sum(r => r.VerseCount > 0 ? r.VerseCount : HifzRecord.ParseVerseCount(r.Verses));

        var pdfBytes = GenerateMonthlyReportPdf(
            student.User.FullName,
            student.Circle?.Teacher?.FullName ?? "—",
            student.Circle?.Name ?? "—",
            GetArabicMonth(targetMonth),
            targetYear.ToString(),
            attendanceRate,
            monthAttendances.Count(a => a.Status == AttendanceStatus.Present),
            monthAttendances.Count(a => a.Status == AttendanceStatus.ExcusedAbsence || a.Status == AttendanceStatus.UnexcusedAbsence),
            totalVerses,
            monthHifz.Count,
            monthHifz.OrderBy(r => r.Date).ThenBy(r => r.Id).ToList(),
            await CenterNameAsync()
        );

        return File(pdfBytes, "application/pdf", $"تقرير_{student.User.FullName}_{targetMonth}_{targetYear}.pdf");
    }

    [HttpGet("center-summary")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetCenterSummary()
    {
        var today = DateTime.UtcNow;
        var startOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var stats = new
        {
            TotalStudents = await _context.Students.CountAsync(),
            TotalTeachers = await _context.Teachers.CountAsync(),
            TotalCircles = await _context.Circles.CountAsync(),
            MonthSessions = await _context.HifzRecords.CountAsync(r => r.Date >= startOfMonth),
            MonthAttendance = await _context.Attendances
                .CountAsync(a => a.Date >= startOfMonth && a.Status == AttendanceStatus.Present),
            GeneratedAt = today.ToString("yyyy/MM/dd HH:mm")
        };

        return Ok(stats);
    }

    /// <summary>
    /// ملخص تقارير الصفحة الرئيسية للتقارير (حضور / حفظ / مدفوعات / طلاب).
    /// </summary>
    [HttpGet("summary")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] string type = "attendance",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int? circleId = null)
    {
        if (from == null || to == null)
            return BadRequest(new { message = "يجب تحديد تاريخ البداية والنهاية" });

        var fromDate = DateOnly.FromDateTime(DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Utc));
        var toDate = DateOnly.FromDateTime(DateTime.SpecifyKind(to.Value.Date, DateTimeKind.Utc));
        if (toDate < fromDate)
            return BadRequest(new { message = "تاريخ النهاية قبل تاريخ البداية" });

        var fromDt = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusive = toDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var isTeacher = User.IsInRole("Teacher") && !User.IsInRole("Admin");
        int? teacherUserId = null;
        if (isTeacher)
            teacherUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var reportType = (type ?? "attendance").Trim().ToLowerInvariant();
        if (reportType == "center" && isTeacher)
            return Forbid();
        object payload = reportType switch
        {
            "hifz" => await BuildHifzSummaryAsync(fromDt, toExclusive, circleId, teacherUserId),
            "payments" => await BuildPaymentsSummaryAsync(fromDt, toExclusive, circleId, teacherUserId),
            "students" => await BuildStudentsSummaryAsync(circleId, teacherUserId),
            "center" => await BuildCenterSummaryAsync(fromDt, toExclusive),
            _ => await BuildAttendanceSummaryAsync(fromDt, toExclusive, circleId, teacherUserId)
        };

        var typeLabel = reportType switch
        {
            "hifz" => "حفظ وتسميع",
            "payments" => "مالية",
            "students" => "طلاب",
            "center" => "التقرير الشامل",
            _ => "حضور وغياب"
        };
        return Ok(new
        {
            type = reportType,
            typeLabel,
            from = fromDate.ToString("yyyy-MM-dd"),
            to = toDate.ToString("yyyy-MM-dd"),
            circleId,
            data = payload
        });
    }

    /// <summary>تصدير التقرير (نفس بيانات GetSummary: الملخص وجدول الأسماء) كملف PDF.</summary>
    [HttpGet("summary/pdf")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetSummaryPdf(
        [FromQuery] string type = "attendance",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int? circleId = null)
    {
        var (report, error) = await LoadReportAsync(type, from, to, circleId);
        if (report == null) return error!;

        var pdfBytes = new TableReportDocument
        {
            CenterName = await CenterNameAsync(),
            Title = report.Title,
            Subtitle = report.Subtitle,
            Summary = report.Summary,
            Tables = report.Tables,
            SignatureTitles = ["اعتماد إدارة المركز"],
            Landscape = report.Type == "students"
        }.GeneratePdf();
        return File(pdfBytes, "application/pdf", $"{report.FileName}.pdf");
    }

    /// <summary>جدول التقرير نفسه كملف Excel.</summary>
    [HttpGet("summary/excel")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetSummaryExcel(
        [FromQuery] string type = "attendance",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int? circleId = null)
    {
        var (report, error) = await LoadReportAsync(type, from, to, circleId);
        if (report == null) return error!;
        if (report.Tables.Count == 0 || report.Tables[0].Rows.Count == 0)
            return BadRequest(new { message = "لا توجد بيانات لتصديرها في هذه الفترة" });

        var bytes = XlsxWriter.Write(report.Title, $"{await CenterNameAsync()} — {report.Title} — {report.Subtitle}", report.Tables[0]);
        return File(bytes, XlsxWriter.ContentType, $"{report.FileName}.xlsx");
    }

    private record LoadedReport(string Type, string Title, string Subtitle, string FileName,
        List<(string Label, string Value)> Summary, IReadOnlyList<PrintTable> Tables);

    private async Task<(LoadedReport? Report, IActionResult? Error)> LoadReportAsync(string type, DateTime? from, DateTime? to, int? circleId)
    {
        var summaryResult = await GetSummary(type, from, to, circleId);
        if (summaryResult is not OkObjectResult ok) return (null, summaryResult);

        var payload = ok.Value!;
        object? Read(string name) => payload.GetType().GetProperty(name)?.GetValue(payload);
        var reportType = (string)Read("type")!;
        var title = reportType switch
        {
            "hifz" => "تقرير الحفظ والمراجعة",
            "payments" => "التقرير المالي",
            "students" => "تقرير الطلاب",
            "center" => "التقرير الشامل عن المركز",
            _ => "تقرير الحضور والغياب"
        };

        var rows = new List<(string Label, string Value)>();
        IReadOnlyList<PrintTable> tables = [];
        var data = Read("data")!;
        foreach (var prop in data.GetType().GetProperties())
        {
            var value = prop.GetValue(data);
            if (value is IReadOnlyList<PrintTable> found) tables = found;
            else if (value is not null && value is not (System.Collections.IEnumerable and not string))
                rows.Add((ArabicSummaryLabel(prop.Name), prop.Name == "attendanceRate" ? $"{value}%" : value.ToString() ?? ""));
        }

        var subtitle = $"الفترة: {((string)Read("from")!).Replace('-', '/')} إلى {((string)Read("to")!).Replace('-', '/')}";
        if (reportType != "center" && circleId is { } id && await AuthorizationHelpers.CanAccessCircleAsync(_context, User, id))
        {
            var circleName = await _context.Circles.Where(c => c.Id == id).Select(c => c.Name).FirstOrDefaultAsync();
            if (circleName != null) subtitle += $" — {circleName}";
        }
        return (new LoadedReport(reportType, title, subtitle, $"{title.Replace(' ', '_')}_{Read("from")}_{Read("to")}", rows, tables), null);
    }

    private async Task<string> CenterNameAsync() =>
        PrintLayout.CenterOrDefault((await _context.LoadSettingsAsync())?.CenterName);

    /// <summary>كشف الحضور الشهري لحلقة (رسمية أو إضافية) — الافتراضي الشهر الحالي بتوقيت ليبيا.</summary>
    [HttpGet("attendance-sheet/{circleId:int}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetAttendanceSheet(int circleId, [FromQuery] int? year, [FromQuery] int? month, [FromQuery] bool blank = false)
    {
        if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, circleId))
            return Forbid();

        var y = year ?? LibyaTime.Today.Year;
        var m = month ?? LibyaTime.Today.Month;
        if (m is < 1 or > 12 || y is < 2000 or > 2100)
            return BadRequest(new { message = "الشهر أو السنة غير صالحين" });

        var circle = await _context.Circles.AsNoTracking()
            .Include(c => c.Teacher)
            .FirstOrDefaultAsync(c => c.Id == circleId);
        if (circle == null)
            return NotFound(new { message = "الحلقة غير موجودة" });

        // نفس نطاق شاشة الحضور اليومي: طلاب الحلقة الرسمية أو المسجّلون في الحلقة الإضافية
        var studentsQuery = _context.Students.AsNoTracking();
        studentsQuery = circle.IsExtra
            ? studentsQuery.Where(s => s.ExtraEnrollments.Any(e => e.CircleId == circleId))
            : studentsQuery.Where(s => s.CircleId == circleId);
        var students = await studentsQuery
            .Select(s => new { s.Id, s.User.FullName })
            .ToListAsync();
        if (students.Count == 0)
            return BadRequest(new { message = "لا يوجد طلاب في هذه الحلقة" });

        var start = new DateTime(y, m, 1);
        var end = start.AddMonths(1);
        var studentIds = students.Select(s => s.Id).ToList();
        var isExtra = circle.IsExtra;
        var records = await _context.Attendances.AsNoTracking()
            .Where(a => a.Date >= start && a.Date < end && studentIds.Contains(a.StudentId) &&
                        (a.CircleId == circleId || (!isExtra && a.CircleId == null)))
            .Select(a => new { a.Id, a.StudentId, a.Date, a.Status, a.CircleId })
            .ToListAsync();

        // سجل الحلقة يُقدَّم على سجل قديم بلا حلقة في اليوم نفسه
        var byStudent = records.ToLookup(a => a.StudentId);
        var rows = students
            .OrderBy(s => s.FullName, StringComparer.Create(new System.Globalization.CultureInfo("ar"), false))
            .Select(s => new MonthlyAttendanceSheet.Row(s.FullName, (blank ? [] : byStudent[s.Id])
                .GroupBy(a => a.Date.Day)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.CircleId != null).ThenByDescending(a => a.Id).First().Status)))
            .ToList();

        var settings = await _context.LoadSettingsAsync();
        var pdfBytes = new MonthlyAttendanceSheet
        {
            CenterName = PrintLayout.CenterOrDefault(settings?.CenterName),
            Blank = blank,
            CircleName = circle.Name,
            TeacherName = circle.Teacher?.FullName ?? "—",
            MonthName = GetArabicMonth(m),
            Year = y,
            Month = m,
            WorkDays = settings?.WorkDays ?? string.Empty,
            Rows = rows
        }.GeneratePdf();

        return File(pdfBytes, "application/pdf", $"كشف_حضور_{circle.Name}_{y}-{m:00}.pdf");
    }

    private IQueryable<Student> ScopedStudents(int? circleId, int? teacherUserId)
    {
        var q = _context.Students.AsNoTracking().Where(s => !s.IsDeleted);
        if (circleId.HasValue)
            q = q.Where(s => s.CircleId == circleId.Value);
        if (teacherUserId.HasValue)
            q = q.Where(s => s.Circle != null && s.Circle.Teacher != null && s.Circle.Teacher.Id == teacherUserId.Value);
        return q;
    }

    private async Task<object> BuildAttendanceSummaryAsync(DateTime fromDt, DateTime toExclusive, int? circleId, int? teacherUserId)
    {
        var students = await NamedStudentsAsync(circleId, teacherUserId);
        var ids = students.Select(s => s.Id).ToList();
        var byStudent = (await _context.Attendances.AsNoTracking()
                .Where(a => a.Date >= fromDt && a.Date < toExclusive && ids.Contains(a.StudentId))
                .Select(a => new { a.StudentId, a.Status })
                .ToListAsync())
            .ToLookup(a => a.StudentId, a => a.Status);
        var all = byStudent.SelectMany(g => g).ToList();
        int Count(IEnumerable<AttendanceStatus> list, AttendanceStatus status) => list.Count(s => s == status);

        return new
        {
            studentsInScope = students.Count,
            totalRecords = all.Count,
            present = Count(all, AttendanceStatus.Present),
            late = Count(all, AttendanceStatus.Late),
            excusedAbsence = Count(all, AttendanceStatus.ExcusedAbsence),
            unexcusedAbsence = Count(all, AttendanceStatus.UnexcusedAbsence),
            // نفس وزن نسبة الحضور في بطاقات الطلاب والكشف الشهري (AttendanceScore)
            attendanceRate = (int)Math.Round(AttendanceScore.Percent(all)),
            tables = Tables(new PrintTable("سجل الحضور حسب الطالب",
                [new("اسم الطالب", 2.6f, false), new("الحلقة", 1.8f), new("حاضر"), new("متأخر"), new("غائب بإذن", 1.1f), new("غائب بدون إذن", 1.3f), new("النسبة")],
                students.Select(s =>
                {
                    var days = byStudent[s.Id].ToList();
                    return new[]
                    {
                        s.Name, s.Circle,
                        Count(days, AttendanceStatus.Present).ToString(), Count(days, AttendanceStatus.Late).ToString(),
                        Count(days, AttendanceStatus.ExcusedAbsence).ToString(), Count(days, AttendanceStatus.UnexcusedAbsence).ToString(),
                        days.Count == 0 ? "—" : $"{(int)Math.Round(AttendanceScore.Percent(days))}%"
                    };
                }).ToList()))
        };
    }

    private record NamedStudent(int Id, string Name, string Circle);

    private async Task<List<NamedStudent>> NamedStudentsAsync(int? circleId, int? teacherUserId) =>
        (await ScopedStudents(circleId, teacherUserId)
            .Select(s => new { s.Id, s.User.FullName, Circle = s.Circle != null ? s.Circle.Name : "بدون حلقة" })
            .ToListAsync())
        .Select(s => new NamedStudent(s.Id, s.FullName, s.Circle))
        .OrderBy(s => s.Name, PrintingController.ArabicNames)
        .ToList();

    private static IReadOnlyList<PrintTable> Tables(params PrintTable[] tables) => tables;

    /// <summary>التقرير الشامل (المشرف): أعداد المركز ونسبة الحضور في الفترة، وقائمة الحلقات.</summary>
    private async Task<object> BuildCenterSummaryAsync(DateTime fromDt, DateTime toExclusive)
    {
        var circles = await _context.Circles.AsNoTracking()
            .Select(c => new
            {
                c.Name, c.IsExtra, c.Time,
                Teacher = c.Teacher != null ? c.Teacher.FullName : "—",
                Count = c.IsExtra ? c.Enrollments.Count : c.Students.Count
            })
            .ToListAsync();
        var statuses = await _context.Attendances.AsNoTracking()
            .Where(a => a.Date >= fromDt && a.Date < toExclusive).Select(a => a.Status).ToListAsync();

        return new
        {
            totalActive = await _context.Students.CountAsync(),
            totalTeachers = await _context.Teachers.CountAsync(),
            totalCircles = circles.Count,
            withoutCircle = await _context.Students.CountAsync(s => s.CircleId == null),
            sessions = await _context.HifzRecords.CountAsync(r => r.Date >= fromDt && r.Date < toExclusive),
            attendanceRate = (int)Math.Round(AttendanceScore.Percent(statuses)),
            tables = Tables(new PrintTable("الحلقات القرآنية",
                [new("اسم الحلقة", 2, false), new("المحفّظ", 2), new("النوع"), new("الموعد", 1.6f), new("عدد الطلاب")],
                circles.OrderBy(c => c.IsExtra).ThenBy(c => c.Name, PrintingController.ArabicNames)
                    .Select(c => new[] { c.Name, c.Teacher, c.IsExtra ? "إضافية" : "رسمية", string.IsNullOrWhiteSpace(c.Time) ? "—" : c.Time, c.Count.ToString() })
                    .ToList()))
        };
    }

    private async Task<object> BuildHifzSummaryAsync(DateTime fromDt, DateTime toExclusive, int? circleId, int? teacherUserId)
    {
        var students = await NamedStudentsAsync(circleId, teacherUserId);
        var ids = students.Select(s => s.Id).ToList();
        var records = await _context.HifzRecords.AsNoTracking()
            .Where(r => r.Date >= fromDt && r.Date < toExclusive && ids.Contains(r.StudentId))
            .Select(r => new { r.Id, r.StudentId, r.Date, r.Type, r.VerseCount, r.Verses, r.SurahName, r.ToSurahName })
            .ToListAsync();
        var byStudent = records.ToLookup(r => r.StudentId);
        var mem = records.Where(r => r.Type == RecordType.Memorization).ToList();
        return new
        {
            studentsInScope = students.Count,
            sessions = records.Count,
            memorizationSessions = mem.Count,
            reviewSessions = records.Count - mem.Count,
            versesMemorized = mem.Sum(r => r.VerseCount > 0 ? r.VerseCount : HifzRecord.ParseVerseCount(r.Verses)),
            tables = Tables(new PrintTable("الحفظ والمراجعة حسب الطالب",
                [new("اسم الطالب", 2.6f, false), new("الحلقة", 1.8f), new("جلسات الحفظ", 1.1f), new("جلسات المراجعة", 1.2f), new("آيات محفوظة", 1.1f), new("آخر محفوظ", 1.3f), new("آخر جلسة", 1.2f)],
                students.Select(s =>
                {
                    var list = byStudent[s.Id].OrderByDescending(r => r.Date).ThenByDescending(r => r.Id).ToList();
                    var memorized = list.Where(r => r.Type == RecordType.Memorization).ToList();
                    var last = memorized.FirstOrDefault();
                    return new[]
                    {
                        s.Name, s.Circle, memorized.Count.ToString(), (list.Count - memorized.Count).ToString(),
                        memorized.Sum(r => r.VerseCount > 0 ? r.VerseCount : HifzRecord.ParseVerseCount(r.Verses)).ToString(),
                        last == null ? "—" : string.IsNullOrWhiteSpace(last.ToSurahName) ? last.SurahName : last.ToSurahName,
                        PrintLayout.Date(list.FirstOrDefault()?.Date)
                    };
                }).ToList()))
        };
    }

    private async Task<object> BuildPaymentsSummaryAsync(DateTime fromDt, DateTime toExclusive, int? circleId, int? teacherUserId)
    {
        if (teacherUserId.HasValue && !User.IsInRole("Admin"))
            return new { message = "تقارير المدفوعات متاحة للمشرف فقط", totalInvoices = 0, paid = 0, unpaid = 0, amountPaid = 0m, amountDue = 0m };

        var studentIds = await ScopedStudents(circleId, null).Select(s => s.Id).ToListAsync();
        var payments = await _context.Payments.AsNoTracking()
            .Where(p => studentIds.Contains(p.StudentId) &&
                        ((p.PaidDate != null && p.PaidDate >= fromDt && p.PaidDate < toExclusive) ||
                         (p.PaidDate == null && p.DueDate >= fromDt && p.DueDate < toExclusive)))
            .Select(p => new { p.Status, p.Amount, p.Description, p.DueDate, p.PaidDate, Name = p.Student.User.FullName })
            .ToListAsync();

        return new
        {
            studentsInScope = studentIds.Count,
            totalInvoices = payments.Count,
            paid = payments.Count(p => p.Status == PaymentStatus.Paid),
            unpaid = payments.Count(p => p.Status != PaymentStatus.Paid),
            amountPaid = payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount),
            amountDue = payments.Where(p => p.Status != PaymentStatus.Paid).Sum(p => p.Amount),
            tables = Tables(new PrintTable("الفواتير",
                [new("اسم الطالب", 2.4f, false), new("البيان", 2.2f), new("المبلغ"), new("الاستحقاق", 1.2f), new("تاريخ الدفع", 1.2f), new("الحالة", 1.1f)],
                payments.OrderBy(p => p.Name, PrintingController.ArabicNames).ThenBy(p => p.DueDate)
                    .Select(p => new[]
                    {
                        p.Name, string.IsNullOrWhiteSpace(p.Description) ? "—" : p.Description, p.Amount.ToString("0.##"),
                        PrintLayout.Date(p.DueDate), PrintLayout.Date(p.PaidDate), p.Status switch
                        {
                            PaymentStatus.Paid => "مدفوعة", PaymentStatus.Overdue => "متأخرة",
                            PaymentStatus.Cancelled => "ملغاة", _ => "غير مدفوعة"
                        }
                    }).ToList()))
        };
    }

    private async Task<object> BuildStudentsSummaryAsync(int? circleId, int? teacherUserId)
    {
        var students = await ScopedStudents(circleId, teacherUserId)
            .Select(s => new { s.Id, s.CircleId, s.Level })
            .ToListAsync();

        return new
        {
            totalActive = students.Count,
            withCircle = students.Count(s => s.CircleId != null),
            withoutCircle = students.Count(s => s.CircleId == null),
            byLevel = students.GroupBy(s => s.Level ?? "غير محدد")
                .Select(g => new { level = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .ToList(),
            tables = Tables(await PrintingController.BuildStudentsTableAsync(ScopedStudents(circleId, teacherUserId)))
        };
    }

    // ─────────────────────────────────────────────────
    // PDF Generation via QuestPDF
    // ─────────────────────────────────────────────────

    private static byte[] GenerateCertificatePdf(
        string studentName, string teacherName, string circleName,
        string achievement, int progress, string centerName)
    {
        ArabicPdfFonts.EnsureRegistered();
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.2f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(ArabicPdfFonts.DefaultStyle(14));

                page.Content().Border(4).BorderColor("#b8860b").Padding(5).Border(1).BorderColor("#1a5c3a").PaddingHorizontal(18).PaddingVertical(12).Column(col =>
                {
                    col.Spacing(5);
                    col.Item().AlignCenter().Width(64).Height(64).Element(PrintLayout.LogoMark);
                    col.Item().AlignCenter().Text(centerName).FontSize(22).FontColor("#1a5c3a").Bold();
                    col.Item().AlignCenter().Text("شهـادة تقـدير").FontSize(36).FontColor("#b8860b").Bold();
                    
                    col.Item().PaddingTop(8).AlignCenter().Text("يشهد المركز بأن الطالب/ة").FontSize(18).FontColor("#444");
                    col.Item().AlignCenter().Text(studentName).FontSize(32).FontColor("#1a3a2a").Bold();
                    
                    col.Item().PaddingTop(10).AlignCenter().Text("قد أتم/أتمت بعون الله تعالى").FontSize(18);
                    col.Item().AlignCenter().Text(achievement).FontSize(24).Bold();
                    
                    col.Item().PaddingTop(10).AlignCenter().Text($"نسبة الحفظ الإجمالية: {progress}%").FontSize(22).FontColor("#1a5c3a").Bold();
                    col.Item().AlignCenter().Text(circleName.StartsWith("حلقة") ? $"في {circleName}" : $"في حلقة {circleName}").FontSize(16).FontColor("#555");

                    col.Item().PaddingTop(14).Row(row =>
                    {
                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().LineHorizontal(1).LineColor(Colors.Black);
                            c.Item().PaddingTop(5).Text($"المحفظ: {teacherName}");
                        });
                        row.RelativeItem().AlignCenter().PaddingTop(10).Text($"التاريخ: {PrintLayout.Date(LibyaTime.Today)}").FontColor("#888").FontSize(12);
                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().LineHorizontal(1).LineColor(Colors.Black);
                            c.Item().PaddingTop(5).Text("مدير المركز");
                        });
                    });
                });
            });
        }).GeneratePdf();
    }

    private static byte[] GenerateMonthlyReportPdf(
        string studentName, string teacherName, string circleName,
        string month, string year, int attendanceRate,
        int presentDays, int absentDays, int totalVerses,
        int sessionsCount, List<HifzRecord> hifzRecords, string centerName)
    {
        ArabicPdfFonts.EnsureRegistered();
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                PrintLayout.Setup(page, fontSize: 11);
                page.Header().Element(c => PrintLayout.Header(c, centerName, "التقرير الشهري للطالب", $"{month} {year}", PrintLayout.IssuedLine));

                page.Content().PaddingVertical(4).Column(col =>
                {
                    col.Spacing(15);
                    
                    // Info
                    col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Row(row =>
                    {
                        row.RelativeItem().Column(c => { c.Item().Text("اسم الطالب").FontSize(10).FontColor(Colors.Grey.Medium); c.Item().Text(studentName).Bold(); });
                        row.RelativeItem().Column(c => { c.Item().Text("الحلقة").FontSize(10).FontColor(Colors.Grey.Medium); c.Item().Text(circleName).Bold(); });
                        row.RelativeItem().Column(c => { c.Item().Text("المحفظ").FontSize(10).FontColor(Colors.Grey.Medium); c.Item().Text(teacherName).Bold(); });
                        row.RelativeItem().Column(c => { c.Item().Text("الشهر").FontSize(10).FontColor(Colors.Grey.Medium); c.Item().Text($"{month} {year}").Bold(); });
                    });

                    // Stats
                    col.Item().Row(row =>
                    {
                        row.Spacing(10);
                        row.RelativeItem().Background("#f0fdf4").Border(1).BorderColor("#bbf7d0").Padding(10).Column(c => { c.Item().AlignCenter().Text($"{attendanceRate}%").FontSize(20).FontColor("#16a34a").Bold(); c.Item().AlignCenter().Text("نسبة الحضور").FontSize(10).FontColor("#166534"); });
                        row.RelativeItem().Background("#f0fdf4").Border(1).BorderColor("#bbf7d0").Padding(10).Column(c => { c.Item().AlignCenter().Text($"{sessionsCount}").FontSize(20).FontColor("#16a34a").Bold(); c.Item().AlignCenter().Text("جلسات التسميع").FontSize(10).FontColor("#166534"); });
                        row.RelativeItem().Background("#f0fdf4").Border(1).BorderColor("#bbf7d0").Padding(10).Column(c => { c.Item().AlignCenter().Text($"{totalVerses}").FontSize(20).FontColor("#16a34a").Bold(); c.Item().AlignCenter().Text("آيات محفوظة").FontSize(10).FontColor("#166534"); });
                    });

                    col.Item().Text($"الحضور: {presentDays} يوم | الغياب: {absentDays} يوم").FontSize(11).FontColor(Colors.Grey.Darken2);

                    // Table
                    col.Item().Element(c => PrintLayout.SectionTitle(c, "سجل التسميع الشهري", $"عدد الجلسات: {hifzRecords.Count}"));
                    col.Item().Element(c => PrintLayout.DataTable(c, new PrintTable("سجل التسميع",
                        [new("السورة", 1.6f, false), new("التاريخ", 1.2f), new("النوع"), new("الآيات", 1.1f), new("التقييم", 1.2f), new("ملاحظات", 2.4f)],
                        hifzRecords.Select(r => new[]
                        {
                            r.SurahName, PrintLayout.Date(r.Date), r.Type == RecordType.Memorization ? "حفظ جديد" : "مراجعة",
                            string.IsNullOrWhiteSpace(r.Verses) ? "—" : r.Verses, r.Evaluation,
                            string.IsNullOrWhiteSpace(r.Notes) ? "—" : r.Notes
                        }).ToList())));
                    col.Item().Element(c => PrintLayout.Signatures(c, "توقيع المحفّظ", "توقيع ولي الأمر", "اعتماد إدارة المركز"));
                });

                page.Footer().Element(c => PrintLayout.Footer(c, centerName));
            });
        }).GeneratePdf();
    }

    public class GrantBadgeRequest
    {
        public string? Achievement { get; set; }
    }

    private static string GetAchievementText(int progress) => progress switch
    {
        >= 100 => "حفظ القرآن الكريم كاملاً",
        >= 75 => "حفظ ثلاثة أرباع القرآن الكريم",
        >= 50 => "حفظ نصف القرآن الكريم",
        >= 25 => "حفظ ربع القرآن الكريم",
        >= 10 => "إتقان الأجزاء الأولى من القرآن الكريم",
        _ => "التقدم في حفظ القرآن الكريم"
    };

    private static string ArabicSummaryLabel(string name) => name switch
    {
        "studentsInScope" => "الطلاب في النطاق",
        "totalRecords" => "سجلات الحضور",
        "present" => "حاضر",
        "late" => "متأخر",
        "excusedAbsence" => "غياب بعذر",
        "unexcusedAbsence" => "غياب بدون عذر",
        "attendanceRate" => "نسبة الحضور",
        "sessions" => "جلسات التسميع",
        "memorizationSessions" => "تسميع جديد",
        "reviewSessions" => "مراجعة",
        "versesMemorized" => "آيات محفوظة",
        "totalInvoices" => "الفواتير",
        "paid" => "مدفوع",
        "unpaid" => "غير مدفوع",
        "amountPaid" => "المبلغ المحصّل",
        "amountDue" => "المبلغ المستحق",
        "totalActive" => "طلاب نشطون",
        "totalTeachers" => "المحفّظون",
        "totalCircles" => "الحلقات",
        "withCircle" => "منضمون لحلقة",
        "withoutCircle" => "بدون حلقة",
        "message" => "ملاحظة",
        _ => name
    };

    private static string GetArabicMonth(int month) => month switch
    {
        1 => "يناير",
        2 => "فبراير",
        3 => "مارس",
        4 => "أبريل",
        5 => "مايو",
        6 => "يونيو",
        7 => "يوليو",
        8 => "أغسطس",
        9 => "سبتمبر",
        10 => "أكتوبر",
        11 => "نوفمبر",
        _ => "ديسمبر"
    };
}
