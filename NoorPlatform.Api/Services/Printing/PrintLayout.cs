using NoorPlatform.Core.Services;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NoorPlatform.Api.Services.Printing;

/// <summary>
/// القالب الموحّد لكل المطبوعات: الشعار يميناً، اسم المركز وعنوان المستند في الوسط،
/// التاريخ والإجماليات يساراً، ثم خط أخضر. والتذييل: المركز، الاعتماد، ورقم الصفحة.
/// </summary>
public static class PrintLayout
{
    public const string Green = "#1a5c3a";
    public const string GreenSoft = "#edf7f1";
    public const string Border = "#cbd5d0";
    public const string Muted = "#5b6b62";
    public const string Zebra = "#f7faf8";

    private static readonly Lazy<string?> Logo = new(() =>
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "logo-mark.svg");
        return File.Exists(path) ? File.ReadAllText(path) : null;
    });

    /// <summary>اسم المركز من الإعدادات، أو اسم المنصة إن لم يُحفظ بعد.</summary>
    public static string CenterOrDefault(string? centerName) =>
        string.IsNullOrWhiteSpace(centerName) ? "منصة نور لتحفيظ القرآن الكريم" : centerName.Trim();

    public static string Date(DateTime? date) => date is { } d ? d.ToString("yyyy/MM/dd") : "—";

    public static void Setup(PageDescriptor page, bool landscape = false, float marginCm = 1.2f, float fontSize = 10)
    {
        page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
        page.Margin(marginCm, Unit.Centimetre);
        page.PageColor(Colors.White);
        page.ContentFromRightToLeft();
        page.DefaultTextStyle(ArabicPdfFonts.DefaultStyle(fontSize));
    }

    public static void LogoMark(IContainer container)
    {
        if (Logo.Value is { } svg) container.Svg(svg).FitArea();
    }

    public static void Header(IContainer container, string centerName, string title, string? subtitle, params string[] sideLines)
    {
        container.PaddingBottom(10).BorderBottom(1.5f).BorderColor(Green).PaddingBottom(8).Row(row =>
        {
            row.ConstantItem(130).AlignMiddle().AlignRight().Width(50).Height(50).Element(LogoMark);
            row.RelativeItem().AlignMiddle().Column(col =>
            {
                col.Item().AlignCenter().Text(centerName).FontSize(15).Bold().FontColor(Green);
                col.Item().PaddingTop(3).AlignCenter().Border(1).BorderColor(Green).CornerRadius(4)
                    .Background(GreenSoft).PaddingHorizontal(14).PaddingVertical(2)
                    .Text(title).FontSize(11).Bold().FontColor(Green);
                if (!string.IsNullOrWhiteSpace(subtitle))
                    col.Item().PaddingTop(3).AlignCenter().Text(subtitle).FontSize(9).FontColor(Muted);
            });
            row.ConstantItem(130).AlignMiddle().Column(col =>
            {
                foreach (var line in sideLines)
                    col.Item().AlignLeft().Text(line).FontSize(8.5f).Bold();
            });
        });
    }

    public static string IssuedLine => $"تاريخ الإصدار: {Date(LibyaTime.Today)}";

    public static void Footer(IContainer container, string centerName, string? note = null)
    {
        container.PaddingTop(8).BorderTop(0.75f).BorderColor(Border).PaddingTop(5).DefaultTextStyle(s => s.FontSize(8)).Row(row =>
        {
            row.RelativeItem().Text(centerName).Bold().FontColor(Green);
            row.RelativeItem().AlignCenter().Text(note ?? "أُصدر من منصة نور").FontColor(Muted);
            row.RelativeItem().AlignLeft().Text(t =>
            {
                t.Span("صفحة ");
                t.CurrentPageNumber();
                t.Span(" من ");
                t.TotalPages();
            });
        });
    }

    /// <summary>سطر الاعتماد في نهاية المستند: خانات توقيع متجاورة.</summary>
    public static void Signatures(IContainer container, params string[] titles)
    {
        container.ShowEntire().PaddingTop(24).Row(row =>
        {
            foreach (var title in titles)
                row.RelativeItem().AlignCenter().Width(150).Column(col =>
                {
                    col.Item().AlignCenter().Text(title).Bold().FontColor(Green);
                    col.Item().PaddingTop(26).BorderBottom(0.75f).BorderColor(Muted);
                });
        });
    }

    public static void SectionTitle(IContainer container, string title, string? side = null)
    {
        container.EnsureSpace(70).BorderRight(3).BorderColor(Green).Background(GreenSoft)
            .PaddingVertical(4).PaddingHorizontal(8).Row(row =>
            {
                row.RelativeItem().Text(title).FontSize(11).Bold().FontColor(Green);
                if (side != null) row.AutoItem().AlignMiddle().Text(side).FontSize(9).Bold();
            });
    }

    /// <summary>جدول الملخص: كل صف زوجان (عنوان أخضر + قيمة).</summary>
    public static void SummaryGrid(IContainer container, IReadOnlyList<(string Label, string Value)> items)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(c => { for (var i = 0; i < 4; i++) c.RelativeColumn(); });
            for (var i = 0; i < items.Count + items.Count % 2; i++)
            {
                var (label, value) = i < items.Count ? items[i] : ("", "");
                var labelCell = table.Cell().Border(0.5f).BorderColor(Border);
                (label.Length > 0 ? labelCell.Background(Green) : labelCell).Padding(5).AlignCenter()
                    .Text(label).FontSize(9).Bold().FontColor(Colors.White);
                table.Cell().Border(0.5f).BorderColor(Border).Padding(5).AlignCenter().Text(value).FontSize(9.5f).Bold();
            }
        });
    }

    /// <summary>
    /// جدول كل صف فيه وحدة مستقلة تنتقل كاملة إلى الصفحة التالية (جدول QuestPDF العادي يقسم الاسم الطويل بين صفحتين)،
    /// ورأسه يتكرر في كل صفحة.
    /// </summary>
    public static void RowsTable(IContainer container, Action<TableColumnsDefinitionDescriptor> columns,
        Action<TableDescriptor> header, IEnumerable<Action<TableDescriptor>> rows)
    {
        void Line(IContainer line, Action<TableDescriptor> cells) =>
            line.Table(table => { table.ColumnsDefinition(columns); cells(table); });

        container.Decoration(d =>
        {
            d.Before().Element(c => Line(c, header));
            d.Content().Column(col =>
            {
                foreach (var row in rows) col.Item().PreventPageBreak().Element(c => Line(c, row));
            });
        });
    }

    /// <summary>جدول البيانات: رأس أخضر يتكرر في كل صفحة، وصفوف متناوبة اللون، وترقيم تلقائي.</summary>
    public static void DataTable(IContainer container, PrintTable data)
    {
        RowsTable(container,
            c =>
            {
                c.ConstantColumn(24);
                foreach (var column in data.Columns) c.RelativeColumn(column.Width);
            },
            header =>
            {
                HeadCell(header.Cell()).Text("م").FontSize(8.5f).Bold().FontColor(Colors.White);
                foreach (var column in data.Columns)
                    HeadCell(header.Cell()).Text(column.Title).FontSize(8.5f).Bold().FontColor(Colors.White);
            },
            Enumerable.Range(0, data.Rows.Count).Select<int, Action<TableDescriptor>>(r => table =>
            {
                var background = r % 2 == 0 ? "#ffffff" : Zebra;
                BodyCell(table.Cell(), background).AlignCenter().Text((r + 1).ToString()).FontSize(8.5f);
                for (var c = 0; c < data.Columns.Count; c++)
                {
                    var cell = BodyCell(table.Cell(), background);
                    var text = (data.Columns[c].Centered ? cell.AlignCenter() : cell).Text(data.Rows[r][c]).FontSize(8.5f);
                    if (c == 0) text.Bold();
                }
            }));

        static IContainer HeadCell(IContainer c) =>
            c.Border(0.5f).BorderColor(Border).Background(Green).PaddingVertical(5).PaddingHorizontal(3).AlignMiddle().AlignCenter();
        static IContainer BodyCell(IContainer c, string background) =>
            c.Border(0.5f).BorderColor(Border).Background(background).PaddingVertical(4).PaddingHorizontal(4).AlignMiddle();
    }
}

public record PrintColumn(string Title, float Width = 1, bool Centered = true);

/// <summary>جدول نصي واحد يُعرض على الشاشة ويُطبع PDF ويُصدَّر Excel بالأعمدة نفسها.</summary>
public record PrintTable(string Title, IReadOnlyList<PrintColumn> Columns, IReadOnlyList<string[]> Rows);
