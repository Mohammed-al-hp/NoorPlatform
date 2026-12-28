using System.IO.Compression;
using System.Security;
using System.Text;

namespace NoorPlatform.Api.Services.Printing;

/// <summary>
/// كاتب ملف Excel حقيقي (Office Open XML) لجدول واحد من اليمين إلى اليسار، دون مكتبة خارجية.
/// كل الخلايا نصوص، فتبقى أصفار أرقام الهواتف كما هي ولا يُفسَّر أي نص صيغةً حسابية.
/// </summary>
public static class XlsxWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string Pkg = "http://schemas.openxmlformats.org/package/2006";
    private const string Declaration = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";

    public static byte[] Write(string sheetName, string heading, PrintTable table)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(zip, "[Content_Types].xml", $"<Types xmlns=\"{Pkg}/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/></Types>");
            Add(zip, "_rels/.rels", $"<Relationships xmlns=\"{Pkg}/relationships\"><Relationship Id=\"rId1\" Type=\"{Rel}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Add(zip, "xl/workbook.xml", $"<workbook xmlns=\"{Main}\" xmlns:r=\"{Rel}\"><sheets><sheet name=\"{Escape(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            Add(zip, "xl/_rels/workbook.xml.rels", $"<Relationships xmlns=\"{Pkg}/relationships\"><Relationship Id=\"rId1\" Type=\"{Rel}/worksheet\" Target=\"worksheets/sheet1.xml\"/><Relationship Id=\"rId2\" Type=\"{Rel}/styles\" Target=\"styles.xml\"/></Relationships>");
            Add(zip, "xl/styles.xml", Styles);
            Add(zip, "xl/worksheets/sheet1.xml", Sheet(heading, table));
        }
        return stream.ToArray();
    }

    // الأنماط: 0 افتراضي، 1 العنوان، 2 رأس الجدول، 3 خلية نص، 4 خلية وسط
    private static readonly string Styles =
        $"<styleSheet xmlns=\"{Main}\">" +
        "<fonts count=\"3\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"14\"/><color rgb=\"FF1A5C3A\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font></fonts>" +
        "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill><fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1A5C3A\"/></patternFill></fill></fills>" +
        "<borders count=\"2\"><border><left/><right/><top/><bottom/><diagonal/></border><border><left style=\"thin\"><color rgb=\"FFCBD5D0\"/></left><right style=\"thin\"><color rgb=\"FFCBD5D0\"/></right><top style=\"thin\"><color rgb=\"FFCBD5D0\"/></top><bottom style=\"thin\"><color rgb=\"FFCBD5D0\"/></bottom><diagonal/></border></borders>" +
        "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
        "<cellXfs count=\"5\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
        "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
        "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
        "<xf numFmtId=\"49\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" readingOrder=\"2\"/></xf>" +
        "<xf numFmtId=\"49\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\"/></xf></cellXfs></styleSheet>";

    private static string Sheet(string heading, PrintTable table)
    {
        var columnCount = table.Columns.Count + 1;
        var last = ColumnName(columnCount);
        var sb = new StringBuilder($"<worksheet xmlns=\"{Main}\">");
        sb.Append("<sheetPr><pageSetUpPr fitToPage=\"1\"/></sheetPr>");
        sb.Append("<sheetViews><sheetView rightToLeft=\"1\" workbookViewId=\"0\"><pane ySplit=\"2\" topLeftCell=\"A3\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");
        sb.Append("<cols><col min=\"1\" max=\"1\" width=\"6\" customWidth=\"1\"/>");
        for (var c = 0; c < table.Columns.Count; c++)
        {
            var longest = table.Rows.Select(r => r[c].Length).Append(table.Columns[c].Title.Length).Max();
            sb.Append($"<col min=\"{c + 2}\" max=\"{c + 2}\" width=\"{Math.Clamp(longest + 4, 12, 45)}\" customWidth=\"1\"/>");
        }
        sb.Append("</cols><sheetData>");
        sb.Append("<row r=\"1\" ht=\"26\" customHeight=\"1\">").Append(Cell(1, 1, heading, 1)).Append("</row>");
        sb.Append("<row r=\"2\" ht=\"20\" customHeight=\"1\">").Append(Cell(1, 2, "م", 2));
        for (var c = 0; c < table.Columns.Count; c++) sb.Append(Cell(c + 2, 2, table.Columns[c].Title, 2));
        sb.Append("</row>");
        for (var r = 0; r < table.Rows.Count; r++)
        {
            var row = r + 3;
            sb.Append($"<row r=\"{row}\">").Append(Cell(1, row, (r + 1).ToString(), 4));
            for (var c = 0; c < table.Columns.Count; c++)
                sb.Append(Cell(c + 2, row, table.Rows[r][c], table.Columns[c].Centered ? 4 : 3));
            sb.Append("</row>");
        }
        sb.Append("</sheetData>");
        sb.Append($"<autoFilter ref=\"A2:{last}{table.Rows.Count + 2}\"/>");
        sb.Append($"<mergeCells count=\"1\"><mergeCell ref=\"A1:{last}1\"/></mergeCells>");
        sb.Append("<pageSetup paperSize=\"9\" orientation=\"landscape\" fitToHeight=\"0\"/></worksheet>");
        return sb.ToString();
    }

    private static string Cell(int column, int row, string value, int style) =>
        $"<c r=\"{ColumnName(column)}{row}\" s=\"{style}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{Escape(value)}</t></is></c>";

    private static string ColumnName(int index)
    {
        var name = string.Empty;
        for (; index > 0; index = (index - 1) / 26) name = (char)('A' + (index - 1) % 26) + name;
        return name;
    }

    /// <summary>يحذف محارف التحكم غير المسموحة في XML ثم يُهرّب الباقي.</summary>
    private static string Escape(string value) =>
        SecurityElement.Escape(new string(value.Where(System.Xml.XmlConvert.IsXmlChar).ToArray()));

    private static void Add(ZipArchive zip, string path, string xml)
    {
        using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
        writer.Write(Declaration);
        writer.Write(xml);
    }
}
