using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Api.Security;
using NoorPlatform.Api.Services;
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
            DateTime.UtcNow.ToString("yyyy/MM/dd")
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
            monthHifz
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
        object payload = reportType switch
        {
            "hifz" => await BuildHifzSummaryAsync(fromDt, toExclusive, circleId, teacherUserId),
            "payments" => await BuildPaymentsSummaryAsync(fromDt, toExclusive, circleId, teacherUserId),
            "students" => await BuildStudentsSummaryAsync(circleId, teacherUserId),
            _ => await BuildAttendanceSummaryAsync(fromDt, toExclusive, circleId, teacherUserId)
        };

        var typeLabel = reportType switch
        {
            "hifz" => "حفظ وتسميع",
            "payments" => "مالية",
            "students" => "طلاب",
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

    /// <summary>تصدير ملخص التقرير (نفس بيانات GetSummary) كملف PDF.</summary>
    [HttpGet("summary/pdf")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetSummaryPdf(
        [FromQuery] string type = "attendance",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int? circleId = null)
    {
        var summaryResult = await GetSummary(type, from, to, circleId);
        if (summaryResult is not OkObjectResult ok)
            return summaryResult;

        var reportTypeLabels = new Dictionary<string, string>
        {
            ["attendance"] = "تقرير الحضور",
            ["hifz"] = "تقرير الحفظ",
            ["payments"] = "تقرير المدفوعات",
            ["students"] = "تقرير الطلاب"
        };

        var payload = ok.Value!;
        var payloadType = payload.GetType();
        var reportType = (payloadType.GetProperty("type")?.GetValue(payload) as string) ?? type;
        var fromStr = (payloadType.GetProperty("from")?.GetValue(payload) as string) ?? "";
        var toStr = (payloadType.GetProperty("to")?.GetValue(payload) as string) ?? "";
        var data = payloadType.GetProperty("data")?.GetValue(payload);

        var rows = new List<(string Label, string Value)>();
        if (data != null)
        {
            foreach (var prop in data.GetType().GetProperties())
            {
                var val = prop.GetValue(data);
                if (val == null || val is System.Collections.IEnumerable and not string) continue;
                rows.Add((ArabicSummaryLabel(prop.Name), val.ToString() ?? ""));
            }
        }

        var pdfBytes = GenerateSummaryReportPdf(
            reportTypeLabels.GetValueOrDefault(reportType, reportType),
            fromStr, toStr, rows);

        return File(pdfBytes, "application/pdf", $"تقرير_{reportType}_{fromStr}_{toStr}.pdf");
    }

    /// <summary>كشف الحضور الشهري لحلقة (رسمية أو إضافية) — الافتراضي الشهر الحالي بتوقيت ليبيا.</summary>
    [HttpGet("attendance-sheet/{circleId:int}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetAttendanceSheet(int circleId, [FromQuery] int? year, [FromQuery] int? month)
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
            .Select(s => new MonthlyAttendanceSheet.Row(s.FullName, byStudent[s.Id]
                .GroupBy(a => a.Date.Day)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.CircleId != null).ThenByDescending(a => a.Id).First().Status)))
            .ToList();

        var settings = await _context.LoadSettingsAsync();
        var pdfBytes = new MonthlyAttendanceSheet
        {
            CenterName = settings?.CenterName ?? string.Empty,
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

    private static byte[] GenerateSummaryReportPdf(string title, string from, string to, List<(string Label, string Value)> rows)
    {
        ArabicPdfFonts.EnsureRegistered();
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(ArabicPdfFonts.DefaultStyle(12));

                page.Header().Background("#1a5c3a").Padding(15).Column(col =>
                {
                    col.Item().AlignCenter().Text(title).FontSize(22).FontColor(Colors.White).Bold();
                    col.Item().AlignCenter().Text($"الفترة: {from} إلى {to}").FontSize(13).FontColor("#e8f5e9");
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(10);
                    foreach (var (label, value) in rows)
                    {
                        col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Row(row =>
                        {
                            row.RelativeItem().Text(label).FontColor(Colors.Grey.Darken1);
                            row.RelativeItem().AlignRight().Text(value).Bold();
                        });
                    }
                });

                page.Footer().AlignCenter().Text($"تم إنشاء هذا التقرير تلقائياً بواسطة منصة نور — {DateTime.UtcNow:yyyy/MM/dd}").FontSize(10).FontColor(Colors.Grey.Medium);
            });
        }).GeneratePdf();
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
        var studentIds = await ScopedStudents(circleId, teacherUserId).Select(s => s.Id).ToListAsync();
        var rows = await _context.Attendances.AsNoTracking()
            .Where(a => a.Date >= fromDt && a.Date < toExclusive && studentIds.Contains(a.StudentId))
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Present = g.Count(a => a.Status == AttendanceStatus.Present),
                Late = g.Count(a => a.Status == AttendanceStatus.Late),
                Excused = g.Count(a => a.Status == AttendanceStatus.ExcusedAbsence),
                Unexcused = g.Count(a => a.Status == AttendanceStatus.UnexcusedAbsence)
            })
            .FirstOrDefaultAsync();

        var total = rows?.Total ?? 0;
        var present = rows?.Present ?? 0;
        var late = rows?.Late ?? 0;
        return new
        {
            studentsInScope = studentIds.Count,
            totalRecords = total,
            present,
            late,
            excusedAbsence = rows?.Excused ?? 0,
            unexcusedAbsence = rows?.Unexcused ?? 0,
            attendanceRate = total == 0 ? 0 : (int)Math.Round((double)(present + late) / total * 100)
        };
    }

    private async Task<object> BuildHifzSummaryAsync(DateTime fromDt, DateTime toExclusive, int? circleId, int? teacherUserId)
    {
        var studentIds = await ScopedStudents(circleId, teacherUserId).Select(s => s.Id).ToListAsync();
        var records = await _context.HifzRecords.AsNoTracking()
            .Where(r => r.Date >= fromDt && r.Date < toExclusive && studentIds.Contains(r.StudentId))
            .Select(r => new { r.Type, r.VerseCount, r.Verses, r.Evaluation })
            .ToListAsync();

        var mem = records.Where(r => r.Type == RecordType.Memorization).ToList();
        var verses = mem.Sum(r => r.VerseCount > 0 ? r.VerseCount : HifzRecord.ParseVerseCount(r.Verses));
        return new
        {
            studentsInScope = studentIds.Count,
            sessions = records.Count,
            memorizationSessions = mem.Count,
            reviewSessions = records.Count - mem.Count,
            versesMemorized = verses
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
            .Select(p => new { p.Status, p.Amount })
            .ToListAsync();

        return new
        {
            studentsInScope = studentIds.Count,
            totalInvoices = payments.Count,
            paid = payments.Count(p => p.Status == PaymentStatus.Paid),
            unpaid = payments.Count(p => p.Status != PaymentStatus.Paid),
            amountPaid = payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount),
            amountDue = payments.Where(p => p.Status != PaymentStatus.Paid).Sum(p => p.Amount)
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
                .ToList()
        };
    }

    // ─────────────────────────────────────────────────
    // PDF Generation via QuestPDF
    // ─────────────────────────────────────────────────

    private static byte[] GenerateCertificatePdf(
        string studentName, string teacherName, string circleName,
        string achievement, int progress, string date)
    {
        ArabicPdfFonts.EnsureRegistered();
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(ArabicPdfFonts.DefaultStyle(14));

                page.Content().Border(5).BorderColor("#b8860b").Padding(30).Column(col =>
                {
                    col.Spacing(20);
                    col.Item().AlignCenter().Text("📚").FontSize(40);
                    col.Item().AlignCenter().Text("مركز نور لتحفيظ القرآن الكريم").FontSize(22).FontColor("#1a5c3a").Bold();
                    col.Item().AlignCenter().Text("شهـادة تقـدير").FontSize(36).FontColor("#b8860b").Bold();
                    
                    col.Item().PaddingTop(20).AlignCenter().Text("يُشهد المركز بأن الطالب/ة").FontSize(18).FontColor("#444");
                    col.Item().AlignCenter().Text(studentName).FontSize(32).FontColor("#1a3a2a").Bold();
                    
                    col.Item().PaddingTop(10).AlignCenter().Text("قد أتم/أتمت بعون الله تعالى").FontSize(18);
                    col.Item().AlignCenter().Text(achievement).FontSize(24).Bold();
                    
                    col.Item().PaddingTop(10).AlignCenter().Text($"نسبة الحفظ الإجمالية: {progress}%").FontSize(22).FontColor("#1a5c3a").Bold();
                    col.Item().AlignCenter().Text($"في حلقة {circleName}").FontSize(16).FontColor("#555");

                    col.Item().PaddingTop(40).Row(row =>
                    {
                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().LineHorizontal(1).LineColor(Colors.Black);
                            c.Item().PaddingTop(5).Text($"المحفظ: {teacherName}");
                        });
                        row.RelativeItem().AlignCenter().PaddingTop(10).Text($"التاريخ: {date}").FontColor("#888").FontSize(12);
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
        int sessionsCount, List<HifzRecord> hifzRecords)
    {
        ArabicPdfFonts.EnsureRegistered();
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(ArabicPdfFonts.DefaultStyle(12));

                page.Header().Background("#1a5c3a").Padding(15).Column(col =>
                {
                    col.Item().AlignCenter().Text("التقرير الشهري").FontSize(24).FontColor(Colors.White).Bold();
                    col.Item().AlignCenter().Text($"مركز نور لتحفيظ القرآن الكريم — {month} {year}").FontSize(14).FontColor("#e8f5e9");
                });

                page.Content().PaddingVertical(20).Column(col =>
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
                        row.RelativeItem().Background("#f0fdf4").Border(1).BorderColor("#bbf7d0").Padding(10).AlignCenter().Column(c => { c.Item().Text($"{attendanceRate}%").FontSize(20).FontColor("#16a34a").Bold(); c.Item().Text("نسبة الحضور").FontSize(10).FontColor("#166534"); });
                        row.RelativeItem().Background("#f0fdf4").Border(1).BorderColor("#bbf7d0").Padding(10).AlignCenter().Column(c => { c.Item().Text($"{sessionsCount}").FontSize(20).FontColor("#16a34a").Bold(); c.Item().Text("جلسات التسميع").FontSize(10).FontColor("#166534"); });
                        row.RelativeItem().Background("#f0fdf4").Border(1).BorderColor("#bbf7d0").Padding(10).AlignCenter().Column(c => { c.Item().Text($"{totalVerses}").FontSize(20).FontColor("#16a34a").Bold(); c.Item().Text("آيات محفوظة").FontSize(10).FontColor("#166534"); });
                    });

                    col.Item().Text($"الحضور: {presentDays} يوم | الغياب: {absentDays} يوم").FontSize(11).FontColor(Colors.Grey.Darken2);

                    // Table
                    col.Item().PaddingTop(10).Text("سجل التسميع الشهري").FontSize(16).Bold();
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(30);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("#").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("السورة").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("الآيات").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("التقييم").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("ملاحظات").Bold();
                        });

                        int i = 1;
                        foreach (var r in hifzRecords)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(i.ToString());
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(r.SurahName);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(r.Verses);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(r.Evaluation);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(r.Notes ?? "—");
                            i++;
                        }
                    });
                });

                page.Footer().AlignCenter().Text($"تم إنشاء هذا التقرير تلقائياً بواسطة منصة نور — {DateTime.UtcNow:yyyy/MM/dd}").FontSize(10).FontColor(Colors.Grey.Medium);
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
        "attendanceRate" => "نسبة الحضور %",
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
