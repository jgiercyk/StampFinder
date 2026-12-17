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
    /// <summary>Several loose copies of the one stamp sold together ("100 used Scott #1173", "lot of 50").</summary>
    Quantity,
}

/// <param name="IsRange">The title names a run of catalogue numbers covering the wanted one ("#1230-1260").</param>
/// <param name="Quantity">How many copies a <see cref="ListingType.Quantity"/> listing offers; null for every other type.</param>
public readonly record struct ListingTraits(StampCondition Condition, ListingType Type, bool IsRange, int? Quantity = null);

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
/// A listing that would be one stamp or a group, names no run of numbers, and gives a count of
/// copies ("100 x", "lot of 50", "25 used stamps", a title starting "100 USED") is a quantity of
/// the one stamp, unless a word says the stamps are different ones ("set", "different") or
/// the title gives a run or a list of numbers ("2111-16", "B1, B2, B3"). The count must be within
/// the configured limits and is never the wanted number itself or, in front of a word, a year.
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

    private readonly long _maxRangeSpan;
    private const string Count = @"(\d{1,3}(?:,\d{3})|\d{1,5})";
    private const string NotAfterAnAmount = @"(?<![\p{L}\p{N}#.$,/-])";
    // "#145 & 146 STAMPS", "Scott 146 stamps": a catalogue number in front of the word, not a count.
    private const string NotACatalogueNumber = @"(?<!(?:[#&]|(?<![\p{L}])(?:scott|sc\.?|no\.?|and))\s*#?\s*)";
    // Several catalogue numbers together mean different stamps: a run written tight ("2111-16",
    // "35/43"; not "8 - 4 cent" or "4 1/2c"), or a list of three or more ("1225, 1229, 1267").
    private const string ListedNumber = @"#?\s*[A-Za-z]{0,3}\d+[A-Za-z]?";
    private const string ListSeparator = @"\s*(?:[,&]|\band\b)\s*";
    private static readonly Regex Thousands = new(@"\d{1,3},\d{3}(?!\d)", RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
    private static readonly Regex SeveralNumbers = new(
        @"\d[A-Za-z]?[-–]#?[A-Za-z]{0,3}\d|\d{2}[A-Za-z]?/#?[A-Za-z]{0,3}\d|\d[A-Za-z]?" + ListSeparator + ListedNumber + ListSeparator + ListedNumber,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);

    private readonly int _minQuantity, _maxQuantity;
    private readonly Regex? _excluded, _newWords, _usedWords, _firstDay, _yearSet, _plateBlock, _sheet, _multiple, _single, _group, _range, _mixed;
    private readonly List<(Regex Pattern, bool MayBeAYear)> _counts = new();

    public ListingClassifier(AppSettings settings)
    {
        var none = new HashSet<string>();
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

        _minQuantity = settings.QuantityMinimum;
        _maxQuantity = settings.QuantityMaximum;
        _mixed = WordPattern(settings.MixedLotWords, none);
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        static string Any(IEnumerable<string> words) =>
            string.Join("|", words.OrderByDescending(w => w.Length).Select(w => string.Join(@"\s+", w.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape))));
        var conditions = Any(Clean(settings.NewConditionWords).Concat(Clean(settings.UsedConditionWords)));
        // "100 x", "#1260 x 100", "x100": a count, never a size ("13x11") or one side of it.
        _counts.Add((new Regex(NotAfterAnAmount + Count + @"\s*[x×]\s+(?!\d)", options, ConfigValidator.RegexTimeout), true));
        _counts.Add((new Regex(@"(?<![\p{L}\p{N}])[x×]\s?" + Count + @"(?![\p{L}\p{N}]|[.,]\d)", options, ConfigValidator.RegexTimeout), true));
        var packs = Any(Clean(settings.QuantityPackWords));
        if (packs.Length > 0)
            _counts.Add((new Regex(NotAfterAWord + "(?:" + packs + @")(?:e?s)?\s+of\s+\(?" + Count + NotInsideAWord, options, ConfigValidator.RegexTimeout), true));
        var units = Any(Clean(settings.QuantityUnitWords));
        var conditionWords = conditions.Length > 0 ? @"(?:(?:" + conditions + @")\s+){0,2}" : "";
        if (units.Length > 0)
            _counts.Add((new Regex(NotAfterAnAmount + NotACatalogueNumber + @"\(?" + Count + @"\)?\s+" + conditionWords + "(?:" + units + ")" + NotInsideAWord, options, ConfigValidator.RegexTimeout), false));
        // A title that starts with the count: "100 USED SCOTT #1173".
        if (conditions.Length > 0)
            _counts.Add((new Regex(@"^\s*\(?" + Count + @"\)?\s+(?:" + conditions + ")" + NotInsideAWord, options, ConfigValidator.RegexTimeout), false));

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
            var isRange = CoversWanted(title, wantedNumber);
            var type = isRange && !Has(_firstDay, title) && !Has(_yearSet, title)
                ? ListingType.Collection
                // The site's condition can also say what the item is ("First Day Cover").
                // The site's word is not taken for "collection": sellers file single stamps under
                // catch-all categories such as eBay's "Collections, Lots". Only the title can say that.
                : TypeIn(title, groupsToo: true) ?? TypeIn(sourceFormat + " | " + sourceCondition, groupsToo: false) ?? ListingType.Individual;
            if (!isRange && type is ListingType.Individual or ListingType.Collection && QuantityIn(title, wantedNumber) is { } quantity)
                return new ListingTraits(condition, ListingType.Quantity, false, quantity);
            return new ListingTraits(condition, type, isRange && type == ListingType.Collection);
        }
        catch (RegexMatchTimeoutException)
        {
            // An absurd title: the unremarkable answer is the harmless one.
            return new ListingTraits(StampCondition.Unspecified, ListingType.Individual, false);
        }
    }

    /// <summary>How many copies of the one stamp the title offers, or null when it gives no count or says they are different stamps.</summary>
    private int? QuantityIn(string? title, string? wantedNumber)
    {
        if (string.IsNullOrWhiteSpace(title) || Has(_mixed, title)) return null;
        if (SeveralNumbers.IsMatch(Thousands.Replace(title, "0"))) return null;
        var wanted = (wantedNumber ?? "").Trim();
        foreach (var (pattern, mayBeAYear) in _counts)
        {
            foreach (Match match in pattern.Matches(title))
            {
                var digits = match.Groups[1].Value.Replace(",", "");
                if (!int.TryParse(digits, out var count) || count < _minQuantity || count > _maxQuantity) continue;
                if (digits.Equals(wanted, StringComparison.OrdinalIgnoreCase)) continue;   // the stamp's own number
                if (!mayBeAYear && ScottNumber.LooksLikeAYear(digits)) continue;           // "1964 used stamps"
                return count;
            }
        }
        return null;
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
