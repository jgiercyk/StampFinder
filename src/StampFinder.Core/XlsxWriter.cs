using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace StampFinder.Core;

/// <summary>One spreadsheet cell: text, optionally a number (so the column sorts by value) or a clickable web link.</summary>
public sealed record SheetCell(string Text, string Link = "", double? Number = null);

/// <summary>
/// Writes one table as an Excel workbook (.xlsx): a bold header row that stays in view and can
/// filter, then the rows. A workbook is a zip of XML parts, written here without any Excel library.
/// </summary>
public static class XlsxWriter
{
    private const int MaxLinkLength = 2079;        // Excel refuses longer link addresses; the text is still written
    private const int MaxLinksPerSheet = 65530;    // Excel's limit
    private const int MaxSheetNameLength = 31;
    private const int MaxCellTextLength = 32767;
    private const double MinColumnWidth = 6;
    private const double MaxColumnWidth = 70;
    private const int LettersInAlphabet = 26;
    private const int HeaderStyle = 1;
    private const int LinkStyle = 2;
    private static readonly char[] SheetNameForbidden = { ':', '\\', '/', '?', '*', '[', ']' };
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace ContentTypes = "http://schemas.openxmlformats.org/package/2006/content-types";

    /// <summary>
    /// Writes the workbook to a temporary file beside the target and then moves it into place, so
    /// a failure never leaves half a workbook. Throws IOException or UnauthorizedAccessException
    /// when the file cannot be written (for example while it is open in Excel).
    /// </summary>
    public static void Write(string path, string sheetName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<SheetCell>> rows)
    {
        var links = new List<string>();
        var sheet = Sheet(headers, rows, links);
        var temporary = path + ".tmp";
        try
        {
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                Add(zip, "[Content_Types].xml", new XElement(ContentTypes + "Types",
                    new XElement(ContentTypes + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                    new XElement(ContentTypes + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                    Override("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
                    Override("/xl/worksheets/sheet1.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"),
                    Override("/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")));
                Add(zip, "_rels/.rels", new XElement(PackageRel + "Relationships",
                    Relationship("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml")));
                Add(zip, "xl/workbook.xml", new XElement(Main + "workbook", new XAttribute(XNamespace.Xmlns + "r", Rel),
                    new XElement(Main + "sheets", new XElement(Main + "sheet",
                        new XAttribute("name", SafeSheetName(sheetName)), new XAttribute("sheetId", 1), new XAttribute(Rel + "id", "rId1")))));
                Add(zip, "xl/_rels/workbook.xml.rels", new XElement(PackageRel + "Relationships",
                    Relationship("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet1.xml"),
                    Relationship("rId2", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml")));
                Add(zip, "xl/styles.xml", Styles());
                Add(zip, "xl/worksheets/sheet1.xml", sheet);
                if (links.Count > 0)
                    Add(zip, "xl/worksheets/_rels/sheet1.xml.rels", new XElement(PackageRel + "Relationships",
                        links.Select((address, index) => new XElement(PackageRel + "Relationship",
                            new XAttribute("Id", LinkId(index)),
                            new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink"),
                            new XAttribute("Target", address), new XAttribute("TargetMode", "External")))));
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static XElement Sheet(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<SheetCell>> rows, List<string> links)
    {
        var widths = headers.Select(h => (double)h.Length).ToArray();
        var linkCells = new List<XElement>();
        var data = new XElement(Main + "sheetData",
            new XElement(Main + "row", new XAttribute("r", 1), headers.Select((h, column) => TextCell(Reference(column, 1), h, HeaderStyle))));

        for (var r = 0; r < rows.Count; r++)
        {
            var number = r + 2;
            var row = new XElement(Main + "row", new XAttribute("r", number));
            for (var column = 0; column < Math.Min(headers.Count, rows[r].Count); column++)
            {
                var cell = rows[r][column];
                var reference = Reference(column, number);
                var text = Clean(cell.Text);
                widths[column] = Math.Max(widths[column], text.Length);
                var linked = links.Count < MaxLinksPerSheet && cell.Link.Length <= MaxLinkLength && SearchUrlBuilder.IsHttpUrl(cell.Link, out _);
                if (linked)
                {
                    linkCells.Add(new XElement(Main + "hyperlink", new XAttribute("ref", reference), new XAttribute(Rel + "id", LinkId(links.Count))));
                    links.Add(cell.Link);
                }
                if (cell.Number is { } value && !linked)
                    row.Add(new XElement(Main + "c", new XAttribute("r", reference), new XElement(Main + "v", value.ToString("R", CultureInfo.InvariantCulture))));
                else if (text.Length > 0)
                    row.Add(TextCell(reference, text, linked ? LinkStyle : 0));
            }
            data.Add(row);
        }

        var last = Reference(Math.Max(headers.Count - 1, 0), rows.Count + 1);
        var sheet = new XElement(Main + "worksheet", new XAttribute(XNamespace.Xmlns + "r", Rel),
            new XElement(Main + "sheetViews", new XElement(Main + "sheetView", new XAttribute("workbookViewId", 0),
                new XElement(Main + "pane", new XAttribute("ySplit", 1), new XAttribute("topLeftCell", "A2"), new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")))),
            new XElement(Main + "cols", widths.Select((w, column) => new XElement(Main + "col",
                new XAttribute("min", column + 1), new XAttribute("max", column + 1),
                new XAttribute("width", Math.Clamp(w + 2, MinColumnWidth, MaxColumnWidth).ToString(CultureInfo.InvariantCulture)), new XAttribute("customWidth", 1)))),
            data,
            new XElement(Main + "autoFilter", new XAttribute("ref", "A1:" + last)));
        if (linkCells.Count > 0) sheet.Add(new XElement(Main + "hyperlinks", linkCells));
        return sheet;
    }

    private static XElement Styles() => new(Main + "styleSheet",
        new XElement(Main + "fonts", new XAttribute("count", 3),
            Font(bold: false, link: false), Font(bold: true, link: false), Font(bold: false, link: true)),
        new XElement(Main + "fills", new XAttribute("count", 2),
            new XElement(Main + "fill", new XElement(Main + "patternFill", new XAttribute("patternType", "none"))),
            new XElement(Main + "fill", new XElement(Main + "patternFill", new XAttribute("patternType", "gray125")))),
        new XElement(Main + "borders", new XAttribute("count", 1), new XElement(Main + "border",
            new XElement(Main + "left"), new XElement(Main + "right"), new XElement(Main + "top"), new XElement(Main + "bottom"), new XElement(Main + "diagonal"))),
        new XElement(Main + "cellStyleXfs", new XAttribute("count", 1), Format(0, apply: false)),
        new XElement(Main + "cellXfs", new XAttribute("count", 3), Format(0, apply: false), Format(1, apply: true), Format(2, apply: true)));

    private static XElement Font(bool bold, bool link) => new(Main + "font",
        bold ? new XElement(Main + "b") : null,
        link ? new XElement(Main + "u") : null,
        new XElement(Main + "sz", new XAttribute("val", 11)),
        link ? new XElement(Main + "color", new XAttribute("rgb", "FF0563C1")) : null,
        new XElement(Main + "name", new XAttribute("val", "Calibri")));

    private static XElement Format(int font, bool apply) => new(Main + "xf",
        new XAttribute("numFmtId", 0), new XAttribute("fontId", font), new XAttribute("fillId", 0), new XAttribute("borderId", 0),
        apply ? new XAttribute("xfId", 0) : null, apply ? new XAttribute("applyFont", 1) : null);

    private static XElement TextCell(string reference, string text, int style) => new(Main + "c",
        new XAttribute("r", reference), new XAttribute("t", "inlineStr"), style == 0 ? null : new XAttribute("s", style),
        new XElement(Main + "is", new XElement(Main + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text)));

    private static XElement Override(string part, string type) =>
        new(ContentTypes + "Override", new XAttribute("PartName", part), new XAttribute("ContentType", type));

    private static XElement Relationship(string id, string type, string target) =>
        new(PackageRel + "Relationship", new XAttribute("Id", id), new XAttribute("Type", type), new XAttribute("Target", target));

    private static string LinkId(int index) => "rLink" + (index + 1).ToString(CultureInfo.InvariantCulture);

    /// <summary>"A1" style reference for a zero-based column and a one-based row.</summary>
    private static string Reference(int column, int row)
    {
        var letters = "";
        for (var n = column + 1; n > 0; n = (n - 1) / LettersInAlphabet)
            letters = (char)('A' + (n - 1) % LettersInAlphabet) + letters;
        return letters + row.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Text a workbook can hold: no control characters XML forbids, and within Excel's cell limit.</summary>
    private static string Clean(string? text)
    {
        var clean = new StringBuilder((text ?? "").Length);
        foreach (var c in text ?? "")
            if (c == '\t' || c == '\n' || c == '\r' || (c >= ' ' && c != '￾' && c != '￿' && !char.IsSurrogate(c))) clean.Append(c);
        return clean.Length <= MaxCellTextLength ? clean.ToString() : clean.ToString(0, MaxCellTextLength);
    }

    private static string SafeSheetName(string name)
    {
        var safe = new string((name ?? "").Select(c => SheetNameForbidden.Contains(c) ? ' ' : c).ToArray()).Trim().Trim('\'');
        if (safe.Length > MaxSheetNameLength) safe = safe[..MaxSheetNameLength].Trim();
        return safe.Length == 0 ? "Sheet1" : safe;
    }

    private static void Add(ZipArchive zip, string name, XElement root)
    {
        using var stream = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
        new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), root).Save(stream);
    }
}
