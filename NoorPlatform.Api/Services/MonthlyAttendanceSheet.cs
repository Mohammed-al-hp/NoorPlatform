using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NoorPlatform.Api.Services;

/// <summary>
/// كشف الحضور الشهري لحلقة: صف لكل طالب وعمود لكل يوم، مع مجاميع الشهر ونسبة الحضور.
/// الخانة الفارغة تعني أن الحضور لم يُسجَّل، فيمكن تعبئتها يدوياً على الورق.
/// </summary>
public class MonthlyAttendanceSheet
{
    public record Row(string StudentName, IReadOnlyDictionary<int, AttendanceStatus> Days)
    {
        public int Count(AttendanceStatus status) => Days.Values.Count(s => s == status);

        /// <summary>نسبة الحضور من الأيام المسجّلة فقط؛ null إن لم يُسجَّل شيء.</summary>
        public int? Percent => Days.Count == 0 ? null : (int)Math.Round(AttendanceScore.Percent(Days.Values));
    }

    public required string CenterName { get; init; }
    public required string CircleName { get; init; }
    public required string TeacherName { get; init; }
    public required string MonthName { get; init; }
    public required int Year { get; init; }
    public required int Month { get; init; }
    /// <summary>أيام الدوام من الإعدادات (CSV)؛ الأيام الأخرى تُظلَّل.</summary>
    public required string WorkDays { get; init; }
    public required IReadOnlyList<Row> Rows { get; init; }

    public static string Mark(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present => "ح",
        AttendanceStatus.Late => "ت",
        AttendanceStatus.ExcusedAbsence => "ذ",
        _ => "غ"
    };

    private static string MarkColor(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present => "#166534",
        AttendanceStatus.Late => "#a16207",
        AttendanceStatus.ExcusedAbsence => "#1d4ed8",
        _ => "#b91c1c"
    };

    private static (string Full, string Short) DayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Saturday => ("السبت", "سبت"),
        DayOfWeek.Sunday => ("الأحد", "أحد"),
        DayOfWeek.Monday => ("الاثنين", "اثن"),
        DayOfWeek.Tuesday => ("الثلاثاء", "ثلا"),
        DayOfWeek.Wednesday => ("الأربعاء", "أرب"),
        DayOfWeek.Thursday => ("الخميس", "خمي"),
        _ => ("الجمعة", "جمع")
    };

    public byte[] GeneratePdf()
    {
        ArabicPdfFonts.EnsureRegistered();
        var daysInMonth = DateTime.DaysInMonth(Year, Month);
        var workDays = WorkDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var dayNames = Enumerable.Range(1, daysInMonth)
            .Select(d => DayName(new DateTime(Year, Month, d).DayOfWeek)).ToList();
        string Background(int day) =>
            workDays.Length == 0 || workDays.Contains(dayNames[day - 1].Full) ? "#ffffff" : "#e5e7eb";

        return Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(1, Unit.Centimetre);
            page.PageColor(Colors.White);
            page.ContentFromRightToLeft();
            page.DefaultTextStyle(ArabicPdfFonts.DefaultStyle(9));

            page.Header().PaddingBottom(8).Column(col =>
            {
                col.Item().Background("#1a5c3a").Padding(8).Column(c =>
                {
                    c.Item().AlignCenter().Text($"كشف الحضور الشهري — {MonthName} {Year}").FontSize(16).FontColor(Colors.White).Bold();
                    if (!string.IsNullOrWhiteSpace(CenterName))
                        c.Item().AlignCenter().Text(CenterName).FontSize(11).FontColor("#e8f5e9");
                });
                col.Item().PaddingTop(6).Row(row =>
                {
                    row.RelativeItem().Text($"الحلقة: {CircleName}").FontSize(11).Bold();
                    row.RelativeItem().Text($"المحفّظ: {TeacherName}").FontSize(11).Bold();
                    row.RelativeItem().Text($"عدد الطلاب: {Rows.Count}").FontSize(11).Bold();
                });
            });

            page.Content().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(18);
                    columns.RelativeColumn();
                    for (var d = 1; d <= daysInMonth; d++) columns.ConstantColumn(17.5f);
                    for (var i = 0; i < 4; i++) columns.ConstantColumn(20);
                    columns.ConstantColumn(28);
                });

                static IContainer Cell(IContainer c, string background) =>
                    c.Border(0.5f).BorderColor("#9ca3af").Background(background).AlignMiddle();

                // يتكرر رأس الجدول في كل صفحة
                table.Header(header =>
                {
                    void Head(string text) =>
                        Cell(header.Cell(), "#d1fae5").AlignCenter().Text(text).FontSize(8).Bold();

                    Head("م");
                    Head("اسم الطالب");
                    for (var d = 1; d <= daysInMonth; d++)
                    {
                        var offDay = Background(d) != "#ffffff";
                        var name = dayNames[d - 1].Short;
                        var number = d.ToString();
                        Cell(header.Cell(), offDay ? "#e5e7eb" : "#d1fae5").Column(c =>
                        {
                            c.Item().AlignCenter().Text(name).FontSize(6);
                            c.Item().AlignCenter().Text(number).FontSize(8).Bold();
                        });
                    }
                    foreach (var status in Enum.GetValues<AttendanceStatus>()) Head(Mark(status));
                    Head("النسبة");
                });

                for (var i = 0; i < Rows.Count; i++)
                {
                    var student = Rows[i];
                    Cell(table.Cell(), "#ffffff").MinHeight(17).AlignMiddle().AlignCenter().Text((i + 1).ToString());
                    Cell(table.Cell(), "#ffffff").PaddingHorizontal(3).Text(student.StudentName);
                    for (var d = 1; d <= daysInMonth; d++)
                    {
                        var cell = Cell(table.Cell(), Background(d)).AlignCenter();
                        if (student.Days.TryGetValue(d, out var status))
                            cell.Text(Mark(status)).FontColor(MarkColor(status)).Bold();
                    }
                    foreach (var status in Enum.GetValues<AttendanceStatus>())
                        Cell(table.Cell(), "#f9fafb").AlignCenter().Text(student.Count(status).ToString());
                    Cell(table.Cell(), "#f9fafb").AlignCenter()
                        .Text(student.Percent is { } p ? $"{p}%" : "—").FontSize(8).Bold();
                }
            });

            page.Footer().PaddingTop(6).Column(col =>
            {
                col.Item().Text("ح: حاضر    ت: متأخر    ذ: غائب بإذن    غ: غائب بدون إذن    الخانة الفارغة: لم يُسجَّل    المظلَّل: خارج أيام الدوام").FontSize(8);
                col.Item().PaddingTop(4).Row(row =>
                {
                    row.RelativeItem().Text("توقيع المحفّظ: ....................").FontSize(9);
                    row.RelativeItem().AlignCenter().Text(t =>
                    {
                        t.DefaultTextStyle(s => s.FontSize(8));
                        t.Span("صفحة ");
                        t.CurrentPageNumber();
                        t.Span(" من ");
                        t.TotalPages();
                    });
                    row.RelativeItem().AlignLeft().Text($"منصة نور — {LibyaTime.Today:yyyy/MM/dd}").FontSize(8);
                });
            });
        })).GeneratePdf();
    }
}
