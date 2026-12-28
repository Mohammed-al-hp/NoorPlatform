using QuestPDF.Fluent;

namespace NoorPlatform.Api.Services.Printing;

/// <summary>تقرير من ملخص (اختياري) وجدول واحد أو أكثر — كشف الطلاب، الحضور اليومي، وتقارير الفترة.</summary>
public class TableReportDocument
{
    public required string CenterName { get; init; }
    public required string Title { get; init; }
    public string? Subtitle { get; init; }
    public string? TotalLine { get; init; }
    public IReadOnlyList<(string Label, string Value)> Summary { get; init; } = [];
    public required IReadOnlyList<PrintTable> Tables { get; init; }
    public string[] SignatureTitles { get; init; } = [];
    public bool Landscape { get; init; }

    public byte[] GeneratePdf()
    {
        ArabicPdfFonts.EnsureRegistered();
        var hasSections = Summary.Count > 0;
        return Document.Create(container => container.Page(page =>
        {
            PrintLayout.Setup(page, Landscape);
            page.Header().Element(c => PrintLayout.Header(c, CenterName, Title, Subtitle,
                TotalLine is null ? [PrintLayout.IssuedLine] : [PrintLayout.IssuedLine, TotalLine]));
            page.Content().Column(col =>
            {
                col.Spacing(10);
                var section = 1;
                if (hasSections)
                {
                    col.Item().Element(c => PrintLayout.SectionTitle(c, $"{section++}. ملخص التقرير"));
                    col.Item().Element(c => PrintLayout.SummaryGrid(c, Summary));
                }
                foreach (var table in Tables)
                {
                    if (hasSections)
                        col.Item().Element(c => PrintLayout.SectionTitle(c, $"{section++}. {table.Title}", $"العدد: {table.Rows.Count}"));
                    if (table.Rows.Count > 0)
                        col.Item().Element(c => PrintLayout.DataTable(c, table));
                    else
                        col.Item().PaddingVertical(12).AlignCenter().Text("لا توجد بيانات").FontColor(PrintLayout.Muted);
                }
                if (SignatureTitles.Length > 0)
                    col.Item().Element(c => PrintLayout.Signatures(c, SignatureTitles));
            });
            page.Footer().Element(c => PrintLayout.Footer(c, CenterName));
        })).GeneratePdf();
    }
}
