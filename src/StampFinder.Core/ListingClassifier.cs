using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>Whether the stamp on offer is unused or used, as far as the listing says.</summary>
public enum StampCondition
{
    New,
    Used,
    Unspecified,
}

/// <summary>What a listing offers.</summary>
public enum ListingType
{
    /// <summary>One stamp. Assumed when the listing says nothing else.</summary>
    Individual,
    PlateBlock,
    Sheet,
    /// <summary>Several different stamps: a collection, lot, set, or a run of catalogue numbers.</summary>
    Collection,
    FirstDayCover,
    /// <summary>Another multiple of the one stamp: pair, strip, plain block, booklet.</summary>
    Other,
    /// <summary>A whole year's issues sold together ("1960 Commemorative Year Set").</summary>
    YearSet,
}

/// <param name="IsRange">The title names a run of catalogue numbers covering the wanted one ("#1230-1260").</param>
public readonly record struct ListingTraits(StampCondition Condition, ListingType Type, bool IsRange);

/// <summary>
/// Works out a listing's condition and type from its title and, where the title is silent, from
/// what the website itself says about it (eBay's category, HipStamp's item details). The title
/// comes first because sellers often file a single stamp under a catch-all category.
///
/// Type, first match wins: first day cover; year set; a run of catalogue numbers covering the wanted number
/// (a collection); plate block; sheet; another multiple (pair, strip, block); "single"; a group
/// word (collection, lot, set). A plate block is never a collection. A group word from the
/// "numbered label" list followed by a number or reference is a dealer's label, not a group:
/// "Lot 126 United States #65" and "Lot # MO-5146" are one stamp, "Lot of 12" is a group.
/// A word from the "owned label" list is the seller's heading or the stamp's origin, not a
/// group, when a label mark follows it or an owner precedes it: "MCHs Collection_ US #1529",
/// "from my collection", "John's collection".
/// "Collection" is only ever taken from the title, never from the website's category.
///
/// All words come from settings and match as whole words, singular or plural.
/// </summary>
public sealed class ListingClassifier
{
    private const string NotInsideAWord = @"(?![\p{L}\p{N}])";
    private const string NotAfterAWord = @"(?<![\p{L}\p{N}])";
    // "Lot 126", "LOT #97149", "Lot # MO-5146", "Lot: 12", "Lot HS-E152" are a dealer's reference, not a group.
    private const string NotANumberedLabel = @"(?!\s*(?:[#:]|no\.?(?![\p{L}])|number(?![\p{L}]))|\s*[A-Za-z]{0,4}-?\d)";
    // "John's", "John’s"; the other owner words ("my") must be whole words.
    private const string Possessive = @"['’]s";
    private const int MinAbbreviatedDigits = 2;
    private const string CatalogNumber = @"[A-Za-z]{0,3}\d+(?:[A-Za-z]{1,2}\d+)?[A-Za-z]?";

    private static readonly Regex NumberParts = new(@"^(?<prefix>.*?)(?<digits>\d+)(?<suffix>[A-Za-z]*)$",
        RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);

    private readonly AppSettings _settings;
    private readonly long _maxRangeSpan;
    private readonly Regex? _excluded, _newWords, _usedWords, _firstDay, _yearSet, _plateBlock, _sheet, _multiple, _single, _group, _range;

    public ListingClassifier(AppSettings settings)
    {
        var none = new HashSet<string>();
        _settings = settings;
        _maxRangeSpan = settings.MaxScottRangeSpan;
        var labels = new HashSet<string>(Clean(settings.GroupNumberedLabelWords), StringComparer.OrdinalIgnoreCase);
        _excluded = WordPattern(settings.ExcludedListingWords, none);
        _newWords = WordPattern(settings.NewConditionWords, none);
        _usedWords = WordPattern(settings.UsedConditionWords, none);
        _firstDay = WordPattern(settings.FirstDayCoverWords, none);
        _yearSet = WordPattern(settings.YearSetWords, none);
        _plateBlock = WordPattern(settings.PlateBlockWords, none);
        _sheet = WordPattern(settings.SheetWords, none);
        _multiple = WordPattern(settings.MultipleListingWords, none);
        _single = WordPattern(settings.SingleStampWords, none);
        var owned = new HashSet<string>(Clean(settings.GroupOwnedLabelWords), StringComparer.OrdinalIgnoreCase);
        // "my collection" is somebody's; "Germany collection" is not.
        var owners = string.Join("|", Clean(settings.GroupOwnerWords).Select(w => NotAfterAWord + Regex.Escape(w)).Prepend(Possessive));
        var marks = string.Join("|", Clean(settings.GroupLabelMarks).Select(Regex.Escape));
        _group = WordPattern(settings.GroupListingWords, labels, owned,
            ownedBefore: @"(?<!(?:" + owners + @")\s+)",
            ownedAfter: marks.Length > 0 ? @"(?!\s*(?:" + marks + "))" : "");

        var separators = Clean(settings.ScottRangeSeparators)
            .OrderByDescending(s => s.Length)
            // A word separator ("to") needs spaces round it; a symbol ("-", "/") does not.
            .Select(s => s.All(char.IsLetter) ? @"\s+" + Regex.Escape(s) + @"\s+" : @"\s*" + Regex.Escape(s) + @"\s*")
            .ToList();
        if (separators.Count > 0)
            _range = new Regex(@"(?<![\p{L}\p{N}.$])(?<from>" + CatalogNumber + ")(?:" + string.Join("|", separators) + @")#?(?<to>" + CatalogNumber + @")(?![\p{L}\p{N}])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
    }

    /// <summary>True when the title has one of the configured unwanted words (baseball cards...); never shown.</summary>
    public bool IsExcluded(string? title)
    {
        try
        {
            return Has(_excluded, title);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    public ListingTraits Classify(Listing listing, string? wantedNumber) =>
        Classify(listing.Title, wantedNumber, listing.SourceCondition, listing.SourceFormat);

    public ListingTraits Classify(string? title, string? wantedNumber, string? sourceCondition = null, string? sourceFormat = null)
    {
        try
        {
            var condition = ConditionIn(title) ?? ConditionIn(sourceCondition) ?? StampCondition.Unspecified;
            // A listing found for the set a lettered number is in ("4546" for "4546g") is the whole set.
            var isRange = CoversWanted(title, wantedNumber) || ScottNumber.NamesOnlyTheSetOf(title, wantedNumber, _settings);
            var type = isRange && !Has(_firstDay, title) && !Has(_yearSet, title)
                ? ListingType.Collection
                // The site's condition can also say what the item is ("First Day Cover").
                // The site's word is not taken for "collection": sellers file single stamps under
                // catch-all categories such as eBay's "Collections, Lots". Only the title can say that.
                : TypeIn(title, groupsToo: true) ?? TypeIn(sourceFormat + " | " + sourceCondition, groupsToo: false) ?? ListingType.Individual;
            return new ListingTraits(condition, type, isRange && type == ListingType.Collection);
        }
        catch (RegexMatchTimeoutException)
        {
            // An absurd title: the unremarkable answer is the harmless one.
            return new ListingTraits(StampCondition.Unspecified, ListingType.Individual, false);
        }
    }

    /// <summary>New or used when the text says exactly one of them; null when it says neither or both.</summary>
    private StampCondition? ConditionIn(string? text)
    {
        var isNew = Has(_newWords, text);
        var isUsed = Has(_usedWords, text);
        if (isNew == isUsed) return null;
        return isNew ? StampCondition.New : StampCondition.Used;
    }

    private ListingType? TypeIn(string? text, bool groupsToo)
    {
        if (Has(_firstDay, text)) return ListingType.FirstDayCover;
        if (Has(_yearSet, text)) return ListingType.YearSet;
        if (Has(_plateBlock, text)) return ListingType.PlateBlock;
        if (Has(_sheet, text)) return ListingType.Sheet;
        if (Has(_multiple, text)) return ListingType.Other;
        if (Has(_single, text)) return ListingType.Individual;
        if (groupsToo && Has(_group, text)) return ListingType.Collection;
        return null;
    }

    private static bool Has(Regex? pattern, string? text) =>
        pattern is not null && !string.IsNullOrWhiteSpace(text) && pattern.IsMatch(text);

    /// <summary>
    /// True when the title has "from-to" catalogue numbers with the wanted number at an end or in
    /// between. Tying it to the wanted number is what keeps years ("1963-1964") from counting.
    /// </summary>
    private bool CoversWanted(string? title, string? wantedNumber)
    {
        if (_range is null || string.IsNullOrWhiteSpace(title) || !TrySplit(wantedNumber, out var prefix, out var wanted)) return false;
        foreach (Match match in _range.Matches(title))
        {
            if (!TrySplit(match.Groups["from"].Value, out var fromPrefix, out var from)) continue;
            if (!TrySplit(match.Groups["to"].Value, out var toPrefix, out var to)) continue;
            if (!fromPrefix.Equals(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            // "C1-6" and "16T99-103" leave the prefix off the second number.
            if (toPrefix.Length > 0 && !toPrefix.Equals(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            // "1242-60" abbreviates the second number: its digits replace the end of the first.
            // Written tight and with at least two digits; "1260 - 5 cent" is not that.
            var toDigits = match.Groups["to"].Value.Count(char.IsDigit);
            if (to < from && toPrefix.Length == 0 && toDigits >= MinAbbreviatedDigits && !match.Value.Any(char.IsWhiteSpace))
            {
                var scale = (long)Math.Pow(10, toDigits);
                if (scale < from) to = from / scale * scale + to;
            }
            // A very wide "range" is a number next to a year ("#1260 - 1964"), not a run of stamps.
            if (from < to && to - from <= _maxRangeSpan && from <= wanted && wanted <= to) return true;
        }
        return false;
    }

    /// <summary>"16T99" -> ("16T", 99); "C3a" -> ("C", 3); "65b" -> ("", 65).</summary>
    private static bool TrySplit(string? number, out string prefix, out long digits)
    {
        prefix = "";
        digits = 0;
        var match = NumberParts.Match((number ?? "").Trim());
        if (!match.Success) return false;
        prefix = match.Groups["prefix"].Value;
        return long.TryParse(match.Groups["digits"].Value, out digits);
    }

    private static Regex? WordPattern(IEnumerable<string>? words, ISet<string> labels) =>
        WordPattern(words, labels, labels, "", "");

    private static Regex? WordPattern(IEnumerable<string>? words, ISet<string> labels, ISet<string> owned, string ownedBefore, string ownedAfter)
    {
        var alternatives = Clean(words)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(w => w.Length)
            .Select(w => (owned.Contains(w) ? ownedBefore : "")
                         + string.Join(@"\s+", w.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape))
                         // The plural is never a label: "lots #65 #68" is still a group.
                         + (labels.Contains(w)
                             ? "(?:e?s" + NotInsideAWord + "|" + NotInsideAWord + NotANumberedLabel + ")"
                             : "(?:e?s)?" + NotInsideAWord)
                         + (owned.Contains(w) ? ownedAfter : ""))
            .ToList();
        return alternatives.Count == 0
            ? null
            : new Regex(NotAfterAWord + "(?:" + string.Join("|", alternatives) + ")",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
    }

    private static IEnumerable<string> Clean(IEnumerable<string>? words) =>
        (words ?? Enumerable.Empty<string>()).Select(w => (w ?? "").Trim()).Where(w => w.Length > 0);
}
