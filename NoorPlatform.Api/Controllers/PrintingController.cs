using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Api.Security;
using NoorPlatform.Api.Services;
using NoorPlatform.Api.Services.Printing;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;

namespace NoorPlatform.Api.Controllers;

/// <summary>المطبوعات الإدارية: استمارة التسجيل، كشف الطلاب (PDF وExcel)، وكشف الحضور اليومي.</summary>
[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Admin,Teacher")]
[EmbeddedFile]
public class PrintingController : ControllerBase
{
    private readonly NoorDbContext _context;

    public PrintingController(NoorDbContext context) => _context = context;

    /// <summary>استمارة تسجيل فارغة للتعبئة بخط اليد.</summary>
    [HttpGet("registration-form")]
    public async Task<IActionResult> GetRegistrationForm()
    {
        var settings = await _context.LoadSettingsAsync();
        var pdf = new RegistrationFormDocument
        {
            CenterName = PrintLayout.CenterOrDefault(settings?.CenterName),
            ContactPhone = settings?.ContactPhone,
            Address = settings?.Address
        }.GeneratePdf();
        return File(pdf, "application/pdf", "استمارة_تسجيل_طالب.pdf");
    }

    [HttpGet("students-list/pdf")]
    public async Task<IActionResult> GetStudentsListPdf([FromQuery] int? circleId)
    {
        var (table, circleName, error) = await LoadStudentsListAsync(circleId);
        if (error != null) return error;

        var pdf = new TableReportDocument
        {
            CenterName = await CenterNameAsync(),
            Title = "كشف بيانات الطلاب المسجلين",
            Subtitle = circleName,
            TotalLine = $"الإجمالي: {table!.Rows.Count} طالب/ة",
            Tables = [table],
            Landscape = true,
            SignatureTitles = ["اعتماد إدارة المركز"]
        }.GeneratePdf();
        return File(pdf, "application/pdf", "كشف_الطلاب.pdf");
    }

    [HttpGet("students-list/excel")]
    public async Task<IActionResult> GetStudentsListExcel([FromQuery] int? circleId)
    {
        var (table, circleName, error) = await LoadStudentsListAsync(circleId);
        if (error != null) return error;

        var heading = $"{await CenterNameAsync()} — كشف الطلاب{(circleName == null ? "" : $" — {circleName}")}";
        return File(XlsxWriter.Write("الطلاب", heading, table!), XlsxWriter.ContentType, "كشف_الطلاب.xlsx");
    }

    /// <summary>كشف حضور يوم واحد لحلقة، من السجلات المحفوظة.</summary>
    [HttpGet("attendance-daily/{circleId:int}")]
    public async Task<IActionResult> GetDailyAttendance(int circleId, [FromQuery] DateTime? date)
    {
        if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, circleId)) return Forbid();
        var circle = await _context.Circles.AsNoTracking().Include(c => c.Teacher).FirstOrDefaultAsync(c => c.Id == circleId);
        if (circle == null) return NotFound(new { message = "الحلقة غير موجودة" });

        var day = (date ?? LibyaTime.Today).Date;
        var isExtra = circle.IsExtra;
        var students = await _context.Students.AsNoTracking()
            .Where(s => isExtra ? s.ExtraEnrollments.Any(e => e.CircleId == circleId) : s.CircleId == circleId)
            .Select(s => new { s.Id, s.User.FullName })
            .ToListAsync();
        if (students.Count == 0) return BadRequest(new { message = "لا يوجد طلاب في هذه الحلقة" });

        var ids = students.Select(s => s.Id).ToList();
        var nextDay = day.AddDays(1);
        var records = await _context.Attendances.AsNoTracking()
            .Where(a => a.Date >= day && a.Date < nextDay && ids.Contains(a.StudentId) &&
                        (a.CircleId == circleId || (!isExtra && a.CircleId == null)))
            .Select(a => new { a.Id, a.StudentId, a.Status, a.CircleId })
            .ToListAsync();
        // سجل الحلقة يُقدَّم على سجل قديم بلا حلقة في اليوم نفسه
        var byStudent = records.GroupBy(a => a.StudentId).ToDictionary(g => g.Key,
            g => g.OrderByDescending(a => a.CircleId != null).ThenByDescending(a => a.Id).First().Status);
        string Count(AttendanceStatus s) => byStudent.Values.Count(v => v == s).ToString();

        var arabic = new CultureInfo("ar");
        var pdf = new TableReportDocument
        {
            CenterName = await CenterNameAsync(),
            Title = "كشف الحضور والغياب اليومي",
            Subtitle = $"{circle.Name} — المحفّظ: {circle.Teacher?.FullName ?? "—"}",
            TotalLine = $"اليوم: {arabic.DateTimeFormat.GetDayName(day.DayOfWeek)} {PrintLayout.Date(day)}",
            Summary =
            [
                ("حاضر", Count(AttendanceStatus.Present)), ("متأخر", Count(AttendanceStatus.Late)),
                ("غائب بإذن", Count(AttendanceStatus.ExcusedAbsence)), ("غائب بدون إذن", Count(AttendanceStatus.UnexcusedAbsence))
            ],
            Tables =
            [
                new PrintTable("حضور الطلاب",
                    [new("اسم الطالب", 3, false), new("الحالة", 1.5f), new("ملاحظات", 3)],
                    students.OrderBy(s => s.FullName, ArabicNames)
                        .Select(s => new[] { s.FullName, byStudent.TryGetValue(s.Id, out var st) ? StatusText(st) : "لم يُسجَّل", "" })
                        .ToList())
            ],
            SignatureTitles = ["توقيع المحفّظ", "اعتماد إدارة المركز"]
        }.GeneratePdf();
        return File(pdf, "application/pdf", $"حضور_{circle.Name}_{day:yyyy-MM-dd}.pdf");
    }

    internal static readonly StringComparer ArabicNames = StringComparer.Create(new CultureInfo("ar"), false);

    internal static string StatusText(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present => "حاضر",
        AttendanceStatus.Late => "متأخر",
        AttendanceStatus.ExcusedAbsence => "غائب بإذن",
        _ => "غائب بدون إذن"
    };

    private async Task<string> CenterNameAsync() =>
        PrintLayout.CenterOrDefault((await _context.LoadSettingsAsync())?.CenterName);

    private async Task<(PrintTable? Table, string? CircleName, IActionResult? Error)> LoadStudentsListAsync(int? circleId)
    {
        // المحفّظ يرى طلاب حلقاته فقط (الرسمية والإضافية)
        var query = StudentQueryHelper.ScopeForUser(_context, User).AsNoTracking();
        string? circleName = null;
        if (circleId is { } id)
        {
            if (!await AuthorizationHelpers.CanAccessCircleAsync(_context, User, id)) return (null, null, Forbid());
            circleName = await _context.Circles.Where(c => c.Id == id).Select(c => c.Name).FirstOrDefaultAsync();
            if (circleName == null) return (null, null, NotFound(new { message = "الحلقة غير موجودة" }));
            query = query.Where(s => s.CircleId == id || s.ExtraEnrollments.Any(e => e.CircleId == id));
        }
        var table = await BuildStudentsTableAsync(query);
        return table.Rows.Count == 0
            ? (null, null, BadRequest(new { message = "لا يوجد طلاب لعرضهم" }))
            : (table, circleName, null);
    }

    internal static async Task<PrintTable> BuildStudentsTableAsync(IQueryable<Student> query)
    {
        var students = await query.Select(s => new
        {
            s.User.FullName,
            s.Residence,
            s.DateOfBirth,
            Phone = s.Parent != null ? s.Parent.PhoneNumber ?? s.ParentPhone : s.ParentPhone,
            Circle = s.Circle != null ? s.Circle.Name : null,
            s.RegistrationDate,
            s.Level,
            Records = s.HifzRecords.Where(r => r.Type == RecordType.Memorization)
                .Select(r => new { r.Id, r.Date, r.SurahName, r.ToSurahName, r.Verses, r.Evaluation }).ToList()
        }).AsSplitQuery().ToListAsync();

        return new PrintTable("قائمة الطلاب",
            [
                new("اسم الطالب", 2.6f, false), new("السكن", 1.3f), new("تاريخ الميلاد", 1.25f), new("هاتف ولي الأمر", 1.35f),
                new("الحلقة", 1.6f), new("تاريخ التسجيل", 1.25f), new("آخر محفوظ", 1.1f), new("المستوى", 0.95f), new("المحفوظ", 0.9f)
            ],
            students.OrderBy(s => s.FullName, ArabicNames).Select(s => new[]
            {
                s.FullName,
                string.IsNullOrWhiteSpace(s.Residence) ? "—" : s.Residence,
                PrintLayout.Date(s.DateOfBirth),
                string.IsNullOrWhiteSpace(s.Phone) ? "—" : AccountProvisioningService.ToDisplayPhone(s.Phone),
                s.Circle ?? "بدون حلقة",
                PrintLayout.Date(s.RegistrationDate),
                s.Records.OrderByDescending(r => r.Date).ThenByDescending(r => r.Id)
                    .Select(r => string.IsNullOrWhiteSpace(r.ToSurahName) ? r.SurahName : r.ToSurahName).FirstOrDefault() ?? "—",
                s.Level,
                $"{Math.Round((double)HifzProgressCalculator.Calculate(s.Records.Select(r => new HifzRecord
                {
                    Type = RecordType.Memorization, SurahName = r.SurahName, ToSurahName = r.ToSurahName,
                    Verses = r.Verses, Evaluation = r.Evaluation
                })))}%"
            }).ToList());
    }
}
