using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace StampFinder.Core;

/// <summary>
/// Reads the cell text of an Excel workbook (.xlsx): each sheet is a list of rows, each row maps
/// a column letter ("A", "H") to that cell's text. Only what a checklist import needs: values,
/// not formats or formulas. A workbook is a zip of XML parts, read here without any Excel library.
/// </summary>
public static class XlsxReader
{
    private const string SharedStringsPart = "xl/sharedStrings.xml";
    private const string SheetPartPrefix = "xl/worksheets/sheet";
    private const string SheetPartSuffix = ".xml";
    private const long MaxPartBytes = 64L * 1024 * 1024;   // no checklist comes near this; a zip bomb does
    private const int LettersInAlphabet = 26;
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    /// <summary>The sheets in workbook order. Throws InvalidDataException when the file is not a readable workbook.</summary>
    public static IReadOnlyList<IReadOnlyList<IReadOnlyDictionary<string, string>>> Read(string path)
    {
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var shared = zip.GetEntry(SharedStringsPart) is { } stringsPart
                ? Load(stringsPart).Root!.Elements(Main + "si").Select(TextOf).ToList()
                : new List<string>();

            var sheetParts = zip.Entries
                .Where(e => e.FullName.StartsWith(SheetPartPrefix, StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(SheetPartSuffix, StringComparison.OrdinalIgnoreCase))
                .Select(e => (Entry: e, Number: int.TryParse(e.FullName[SheetPartPrefix.Length..^SheetPartSuffix.Length], out var n) ? n : int.MaxValue))
                .OrderBy(s => s.Number)
                .ToList();
            if (sheetParts.Count == 0) throw new InvalidDataException($"{path} has no worksheets; it does not look like an Excel workbook.");

            return sheetParts.Select(s => ReadSheet(Load(s.Entry), shared)).ToList();
        }
        catch (XmlException ex)
        {
            throw new InvalidDataException($"{path} could not be read as an Excel workbook: {ex.Message}", ex);
        }
    }

    private static XDocument Load(ZipArchiveEntry part)
    {
        if (part.Length > MaxPartBytes) throw new InvalidDataException($"{part.FullName} is too large to be a checklist.");
        using var stream = part.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }

    private static IReadOnlyList<IReadOnlyDictionary<string, string>> ReadSheet(XDocument sheet, IReadOnlyList<string> shared)
    {
        var rows = new List<IReadOnlyDictionary<string, string>>();
        foreach (var row in sheet.Descendants(Main + "row"))
        {
            var cells = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var position = 0;
            foreach (var cell in row.Elements(Main + "c"))
            {
                // A cell normally names itself ("H12"); when it does not, it follows the one before.
                var reference = (string?)cell.Attribute("r") ?? "";
                var column = new string(reference.TakeWhile(char.IsLetter).ToArray());
                position = column.Length > 0 ? ColumnIndex(column) + 1 : position + 1;
                cells[ColumnName(position - 1)] = ValueOf(cell, shared);
            }
            rows.Add(cells);
        }
        return rows;
    }

    private static string ValueOf(XElement cell, IReadOnlyList<string> shared)
    {
        var kind = (string?)cell.Attribute("t") ?? "";
        if (kind == "inlineStr") return cell.Element(Main + "is") is { } inline ? TextOf(inline) : "";
        var value = (string?)cell.Element(Main + "v") ?? "";
        if (kind != "s") return value.Trim();
        return int.TryParse(value, out var index) && index >= 0 && index < shared.Count ? shared[index] : "";
    }

    /// <summary>The text of a string item: its runs joined, without phonetic guides.</summary>
    private static string TextOf(XElement item) =>
        string.Concat(item.Descendants(Main + "t").Where(t => t.Ancestors(Main + "rPh").FirstOrDefault() is null).Select(t => t.Value)).Trim();

    private static int ColumnIndex(string letters) =>
        letters.ToUpperInvariant().Aggregate(0, (total, letter) => total * LettersInAlphabet + (letter - 'A' + 1)) - 1;

    private static string ColumnName(int index)
    {
        var name = "";
        for (var n = index + 1; n > 0; n = (n - 1) / LettersInAlphabet)
            name = (char)('A' + (n - 1) % LettersInAlphabet) + name;
        return name;
    }
}
