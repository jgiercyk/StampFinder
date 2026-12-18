namespace StampFinder.Core;

/// <summary>
/// The "Find" boxes above the tables: a row is shown when every word typed appears somewhere in
/// its text, in any column and in any order, whatever the capitals ("1881 rapid" keeps
/// "1881 5c American Rapid Telegraph"). Nothing typed shows every row.
/// </summary>
public static class TextFilter
{
    private static readonly char[] WordBreaks = { ' ', '\t', ',', ';' };

    public static IReadOnlyList<string> Words(string? typed) =>
        (typed ?? "").Split(WordBreaks, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static bool Matches(IReadOnlyList<string> words, params string?[] cells) =>
        words.All(word => cells.Any(cell => cell is not null && cell.Contains(word, StringComparison.CurrentCultureIgnoreCase)));

    public static bool Matches(string? typed, params string?[] cells) => Matches(Words(typed), cells);
}
