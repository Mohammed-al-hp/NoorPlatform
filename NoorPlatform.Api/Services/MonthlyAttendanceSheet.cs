using NoorPlatform.Api.Services.Printing;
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
    /// <summary>كشف فارغ للتعبئة اليدوية: بلا أعمدة مجاميع.</summary>
    public bool Blank { get; init; }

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
            PrintLayout.Setup(page, landscape: true, marginCm: 1, fontSize: 9);
            page.Header().Element(c => PrintLayout.Header(c, CenterName, $"كشف الحضور والغياب — {MonthName} {Year}",
                $"الحلقة: {CircleName}   •   المحفّظ: {TeacherName}", PrintLayout.IssuedLine, $"عدد الطلاب: {Rows.Count}"));

            page.Content().Element(content =>
            {
                void Columns(TableColumnsDefinitionDescriptor columns)
                {
                    columns.ConstantColumn(18);
                    columns.RelativeColumn();
                    for (var d = 1; d <= daysInMonth; d++) columns.ConstantColumn(17.5f);
                    if (Blank) return;
                    for (var i = 0; i < 4; i++) columns.ConstantColumn(20);
                    columns.ConstantColumn(28);
                }

                static IContainer Cell(IContainer c, string background) =>
                    c.Border(0.5f).BorderColor("#9ca3af").Background(background).AlignMiddle();

                void Header(TableDescriptor header)
                {
                    void Head(string text) =>
                        Cell(header.Cell(), PrintLayout.Green).AlignCenter().Text(text).FontSize(8).Bold().FontColor(Colors.White);

                    Head("م");
                    Head("اسم الطالب");
                    for (var d = 1; d <= daysInMonth; d++)
                    {
                        var offDay = Background(d) != "#ffffff";
                        var name = dayNames[d - 1].Short;
                        var number = d.ToString();
                        Cell(header.Cell(), offDay ? "#e5e7eb" : PrintLayout.GreenSoft).Column(c =>
                        {
                            c.Item().AlignCenter().Text(name).FontSize(6);
                            c.Item().AlignCenter().Text(number).FontSize(8).Bold();
                        });
                    }
                    if (Blank) return;
                    foreach (var status in Enum.GetValues<AttendanceStatus>()) Head(Mark(status));
                    Head("النسبة");
                }

                void StudentRow(TableDescriptor table, int i)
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
                    if (Blank) return;
                    foreach (var status in Enum.GetValues<AttendanceStatus>())
                        Cell(table.Cell(), "#f9fafb").AlignCenter().Text(student.Count(status).ToString());
                    Cell(table.Cell(), "#f9fafb").AlignCenter()
                        .Text(student.Percent is { } p ? $"{p}%" : "—").FontSize(8).Bold();
                }

                // حضور المحفّظ: صفّان للتوقيت والتوقيع في كل يوم
                void TeacherRow(TableDescriptor table, string label)
                {
                    Cell(table.Cell().ColumnSpan(2), PrintLayout.GreenSoft).MinHeight(24).AlignMiddle().AlignCenter()
                        .Text(label).FontSize(8.5f).Bold().FontColor(PrintLayout.Green);
                    for (var d = 1; d <= daysInMonth; d++) Cell(table.Cell(), Background(d));
                    if (!Blank) Cell(table.Cell().ColumnSpan(5), "#f9fafb");
                }

                var rows = Enumerable.Range(0, Rows.Count).Select<int, Action<TableDescriptor>>(i => table => StudentRow(table, i))
                    .Append(table => TeacherRow(table, "المحفّظ — التوقيت"))
                    .Append(table => TeacherRow(table, "المحفّظ — التوقيع"));
                PrintLayout.RowsTable(content, Columns, Header, rows);
            });

            page.Footer().PaddingTop(6).Column(col =>
            {
                col.Item().Text("ح: حاضر    ت: متأخر    ذ: غائب بإذن    غ: غائب بدون إذن    الخانة الفارغة: لم يُسجَّل    المظلَّل: خارج أيام الدوام").FontSize(8);
                col.Item().Element(c => PrintLayout.Footer(c, CenterName, "اعتماد إدارة المركز: ............................"));
            });
        })).GeneratePdf();
    }
}
