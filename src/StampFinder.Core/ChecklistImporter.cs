namespace StampFinder.Core;

/// <summary>What a checklist spreadsheet held: its title, its stamps, and the rows that could not become stamps.</summary>
public sealed record ChecklistImport(string Name, IReadOnlyList<WantedStamp> Stamps, int WithoutNumber, int Repeats);

/// <summary>
/// Turns a checklist spreadsheet the owner holds (an American Topical Association checklist:
/// one row per stamp with Country, Scott and Description columns) into a wanted list. The
/// checklist stays on this computer, in the data folder; it is never sent anywhere or put in
/// the program's own files. Column headings come from settings.
/// </summary>
public static class ChecklistImporter
{
    private const int MaxNotesLength = 200;   // what the wanted list's Notes box holds
    private const string NoDatePart = "0";    // the checklists write 0 for an unknown year, month or day

    /// <summary>Throws InvalidDataException when the file is not a workbook or has no checklist sheet.</summary>
    public static ChecklistImport Read(string path, AppSettings settings)
    {
        foreach (var sheet in XlsxReader.Read(path))
        {
            var headerIndex = sheet.ToList().FindIndex(row => ColumnOf(row, settings.ChecklistColumnCountry) is not null && ColumnOf(row, settings.ChecklistColumnNumber) is not null);
            if (headerIndex < 0) continue;

            var header = sheet[headerIndex];
            string country = ColumnOf(header, settings.ChecklistColumnCountry)!, number = ColumnOf(header, settings.ChecklistColumnNumber)!;
            var description = ColumnOf(header, settings.ChecklistColumnDescription);
            var year = ColumnOf(header, settings.ChecklistColumnYear);
            var denomination = ColumnOf(header, settings.ChecklistColumnDenomination);

            // The sheet's first line of text is the checklist's title ("ATA Checklist 589: Technology - Radio").
            var title = sheet.Take(headerIndex).SelectMany(row => row.OrderBy(c => c.Key.Length).ThenBy(c => c.Key).Select(c => c.Value))
                .FirstOrDefault(text => text.Length > 0) ?? Path.GetFileNameWithoutExtension(path);

            var stamps = new List<WantedStamp>();
            var seen = new HashSet<string>();
            int withoutNumber = 0, repeats = 0;
            foreach (var row in sheet.Skip(headerIndex + 1))
            {
                var countryName = Cell(row, country);
                if (countryName.Length == 0) continue;   // a blank or footer row
                var stamp = new WantedStamp
                {
                    Country = settings.HomeCountryNames.Contains(countryName, StringComparer.OrdinalIgnoreCase) ? settings.DefaultCountry : countryName,
                    Number = Cell(row, number),
                    Notes = Notes(Cell(row, year), Cell(row, denomination), Cell(row, description)),
                    // A checklist can hold hundreds of stamps; the owner ticks the ones to search for.
                    Include = false,
                };
                if (ConfigValidator.ValidateWanted(stamp).Count > 0) withoutNumber++;
                else if (!seen.Add(stamp.Key)) repeats++;
                else stamps.Add(stamp);
            }
            return new ChecklistImport(title.Trim(), stamps, withoutNumber, repeats);
        }
        throw new InvalidDataException(
            $"{path} has no sheet with \"{settings.ChecklistColumnCountry}\" and \"{settings.ChecklistColumnNumber}\" column headings, so it does not look like a checklist.");
    }

    private static string? ColumnOf(IReadOnlyDictionary<string, string> row, string heading) =>
        row.FirstOrDefault(c => string.Equals(c.Value.Trim(), heading.Trim(), StringComparison.OrdinalIgnoreCase)).Key;

    private static string Cell(IReadOnlyDictionary<string, string> row, string? column) =>
        column is not null && row.TryGetValue(column, out var text) ? text.Trim() : "";

    private static string Notes(string year, string denomination, string description)
    {
        var issue = string.Join(" ", new[] { year == NoDatePart ? "" : year, denomination }.Where(p => p.Length > 0));
        var notes = issue.Length > 0 && description.Length > 0 ? issue + ": " + description : issue + description;
        return notes.Length > MaxNotesLength ? notes[..MaxNotesLength] : notes;
    }
}
