using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>A category of the dealer catalogue: its full path ("US Stamps>Stamp Types>Telegraph"), its own name and how many items it holds.</summary>
public sealed record CatalogTopic(string Path, string Name, int Count);

/// <summary>One page of a category: the stamps on it, the categories below it, and the items that are not single stamps.</summary>
public sealed record CatalogTopicPage(int TotalPages, int TotalItems, int Items, IReadOnlyList<WantedStamp> Stamps, int Skipped, IReadOnlyList<CatalogTopic> Children);

/// <summary>A whole category read from the catalogue. <see cref="Error"/> is empty only when every page was read.</summary>
public sealed record CatalogTopicImport(string Path, IReadOnlyList<WantedStamp> Stamps, int Items, int Skipped, string Error)
{
    public bool Ok => Error.Length == 0;
}

/// <summary>What bringing a list up to date changed.</summary>
public sealed record CatalogTopicUpdate(List<WantedStamp> Stamps, int Added, int Removed, int KeptTicked);

/// <summary>
/// Reads the categories of the dealer catalogue (Mystic Stamp Company) and the stamps filed under
/// one, from the product search service the catalogue's own pages load their listings from. The
/// answer is JSON: one item per product, with a stock code "&lt;country&gt; &lt;number&gt;" and a name
/// "&lt;number&gt; - &lt;description&gt;". Every address, field name and limit comes from settings.
/// </summary>
public static class CatalogTopics
{
    private const int MaxNotesLength = 200;   // what the wanted list's Notes box holds
    private const int FirstPage = 1;

    public static Uri PageUrl(AppSettings settings, string path, int page, int pageSize) =>
        new(settings.CatalogTopicApiUrlTemplate
            .Replace("{topic}", Uri.EscapeDataString(path.Trim()))
            .Replace("{page}", page.ToString(CultureInfo.InvariantCulture))
            .Replace("{size}", pageSize.ToString(CultureInfo.InvariantCulture)));

    /// <summary>The last part of a category path: "Telegraph" for "US Stamps>Stamp Types>Telegraph".</summary>
    public static string NameOf(AppSettings settings, string path)
    {
        var cut = path.LastIndexOf(settings.CatalogTopicSeparator, StringComparison.Ordinal);
        return (cut < 0 ? path : path[(cut + settings.CatalogTopicSeparator.Length)..]).Trim();
    }

    /// <summary>The name a category's list goes by, e.g. "Mystic: Telegraph".</summary>
    public static string ListName(AppSettings settings, string path) => settings.CatalogTopicListPrefix + NameOf(settings, path);

    /// <summary>Throws InvalidDataException when the text is not the search service's answer.</summary>
    public static CatalogTopicPage ParsePage(string json, string path, AppSettings settings)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The catalogue's answer could not be read: " + ex.Message);
        }
        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("pagination", out var pagination) || pagination.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("The catalogue's answer has no page count, so it is not a product list.");

            var stamps = new List<WantedStamp>();
            int items = 0, skipped = 0;
            if (root.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in results.EnumerateArray())
                {
                    items++;
                    var found = StampsOf(item, settings);
                    if (found.Count == 0) skipped++;
                    stamps.AddRange(found);
                }
            }
            return new CatalogTopicPage(Number(pagination, "totalPages"), Number(pagination, "totalResults"), items, stamps, skipped, ChildrenOf(root, path, settings));
        }
    }

    /// <summary>The categories directly below <paramref name="path"/>, by name.</summary>
    public static async Task<(IReadOnlyList<CatalogTopic> Topics, string Error)> ChildrenAsync(IPageFetcher fetcher, string path, AppSettings settings, CancellationToken ct)
    {
        var answer = await fetcher.GetAsync(PageUrl(settings, path, FirstPage, 1), ct).ConfigureAwait(false);
        if (!answer.Ok) return (Array.Empty<CatalogTopic>(), answer.Describe());
        try
        {
            return (ParsePage(answer.Html, path, settings).Children, "");
        }
        catch (InvalidDataException ex)
        {
            return (Array.Empty<CatalogTopic>(), ex.Message);
        }
    }

    /// <summary>
    /// Reads every page of a category, one request at a time with the configured pause. A page that
    /// fails ends the read with <see cref="CatalogTopicImport.Error"/> set: a part of a category is
    /// never passed off as the whole. Only cancellation throws.
    /// </summary>
    public static async Task<CatalogTopicImport> ReadAsync(IPageFetcher fetcher, string path, AppSettings settings, IProgress<string>? progress, CancellationToken ct)
    {
        var stamps = new List<WantedStamp>();
        var seen = new HashSet<string>();
        int items = 0, skipped = 0, totalPages = FirstPage;
        for (var page = FirstPage; page <= totalPages; page++)
        {
            if (page > settings.CatalogTopicMaxPages)
                return Failed($"it has more than {settings.CatalogTopicMaxPages} pages of {settings.CatalogTopicPageSize} items (Settings.CatalogTopicMaxPages). Pick a narrower topic.");
            if (page > FirstPage) await Task.Delay(settings.CatalogTopicDelayMs, ct).ConfigureAwait(false);
            progress?.Report(page == FirstPage ? "Reading page 1..." : $"Reading page {page} of {totalPages} ({stamps.Count} stamps so far)...");

            var answer = await fetcher.GetAsync(PageUrl(settings, path, page, settings.CatalogTopicPageSize), ct).ConfigureAwait(false);
            if (!answer.Ok) return Failed($"page {page} could not be read ({answer.Describe()}).");
            CatalogTopicPage read;
            try
            {
                read = ParsePage(answer.Html, path, settings);
            }
            catch (InvalidDataException ex)
            {
                return Failed($"page {page}: {ex.Message}");
            }
            // A page with nothing on it before the last one would otherwise end the list short without a word.
            if (read.Items == 0 && page < read.TotalPages) return Failed($"page {page} came back empty.");
            totalPages = read.TotalPages;
            items += read.Items;
            skipped += read.Skipped;
            stamps.AddRange(read.Stamps.Where(s => seen.Add(s.Key)));
        }
        return new CatalogTopicImport(path, stamps, items, skipped, "");

        CatalogTopicImport Failed(string why) => new(path, Array.Empty<WantedStamp>(), items, skipped, why);
    }

    /// <summary>
    /// The stamps a list should hold after an update: everything the catalogue files under the
    /// topic now, ticks kept. A stamp the catalogue no longer lists stays if it is ticked (the
    /// owner is searching for it); an unticked one goes.
    /// </summary>
    public static CatalogTopicUpdate Apply(IReadOnlyList<WantedStamp> existing, IReadOnlyList<WantedStamp> fresh)
    {
        var before = existing.ToDictionary(s => s.Key);
        var result = new List<WantedStamp>();
        var added = 0;
        foreach (var stamp in fresh)
        {
            var copy = stamp.Clone();
            if (before.TryGetValue(copy.Key, out var old)) copy.Include = old.Include;
            else added++;
            result.Add(copy);
        }
        var now = result.Select(s => s.Key).ToHashSet();
        var gone = existing.Where(s => !now.Contains(s.Key)).ToList();
        var kept = gone.Where(s => s.Include).Select(s => s.Clone()).ToList();
        result.AddRange(kept);
        return new CatalogTopicUpdate(result, added, gone.Count - kept.Count, kept.Count);
    }

    private static IReadOnlyList<CatalogTopic> ChildrenOf(JsonElement root, string path, AppSettings settings)
    {
        var children = new List<CatalogTopic>();
        if (!root.TryGetProperty("facets", out var facets) || facets.ValueKind != JsonValueKind.Array) return children;
        var below = path.Trim() + settings.CatalogTopicSeparator;
        foreach (var facet in facets.EnumerateArray())
        {
            if (Text(facet, "field") != settings.CatalogTopicFacetField) continue;
            if (!facet.TryGetProperty("values", out var values) || values.ValueKind != JsonValueKind.Array) continue;
            foreach (var value in values.EnumerateArray())
            {
                var child = Text(value, "value");
                if (!child.StartsWith(below, StringComparison.OrdinalIgnoreCase) || child.Length == below.Length) continue;
                if (child[below.Length..].Contains(settings.CatalogTopicSeparator, StringComparison.Ordinal)) continue;   // a grandchild
                children.Add(new CatalogTopic(child, NameOf(settings, child), Number(value, "count")));
            }
        }
        return children.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>The single stamps one catalogue item stands for: one, the members of a plain set ("54-55"), or none (a packet, a coin, a partial run).</summary>
    private static IReadOnlyList<WantedStamp> StampsOf(JsonElement item, AppSettings settings)
    {
        var none = Array.Empty<WantedStamp>();
        var name = Text(item, "name");
        var cut = name.IndexOf(settings.CatalogPictureCaptionSeparator, StringComparison.Ordinal);
        if (cut <= 0) return none;
        var number = name[..cut].Trim();
        var description = name[(cut + settings.CatalogPictureCaptionSeparator.Length)..].Trim();

        // The stock code is "<country> <number>"; an item whose code does not end with its number is not a catalogued stamp.
        var code = Text(item, "sku");
        if (!code.EndsWith(" " + number, StringComparison.OrdinalIgnoreCase)) return none;
        var countryName = code[..^(number.Length + 1)].Trim();
        if (countryName.Length == 0 || settings.CatalogTopicSkipCountries.Contains(countryName, StringComparer.OrdinalIgnoreCase)) return none;
        var home = settings.HomeCountryNames.Contains(countryName, StringComparer.OrdinalIgnoreCase);
        var country = home ? settings.DefaultCountry : countryName;

        var single = new Regex(settings.CatalogTopicNumberPattern, RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
        var members = single.IsMatch(number) ? new List<string> { number } : SetMembers(number, settings);
        var stamps = new List<WantedStamp>();
        foreach (var member in members)
        {
            if (!single.IsMatch(member) || IsHouseNumber(member, settings)) return none;
            var stamp = new WantedStamp
            {
                Country = country,
                Number = member,
                Notes = Shorten(members.Count == 1 ? description : $"{description} (set {number})"),
                // A topic can hold thousands of stamps; the owner ticks the ones to search for.
                Include = false,
            };
            if (ConfigValidator.ValidateWanted(stamp).Count > 0) return none;
            stamps.Add(stamp);
        }
        if (stamps.Count == 1 && home) RememberPicture(stamps[0], item, name, settings);
        return stamps;
    }

    /// <summary>
    /// The numbers of a plain set: "54-55" is 54 and 55, "C19-20" is C19 and C20 (the catalogue
    /// shortens the second number). Anything else ("431//1258", "118a-b") gives none: those name
    /// some stamps of a run, not all of them.
    /// </summary>
    private static List<string> SetMembers(string number, AppSettings settings)
    {
        var members = new List<string>();
        var set = Regex.Match(number, settings.CatalogTopicSetPattern, RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
        if (!set.Success || set.Groups.Count < 4) return members;
        string prefix = set.Groups[1].Value, first = set.Groups[2].Value, last = set.Groups[3].Value;
        if (last.Length < first.Length) last = first[..^last.Length] + last;
        if (!int.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out var from)
            || !int.TryParse(last, NumberStyles.None, CultureInfo.InvariantCulture, out var to)) return members;
        if (to <= from || to - from + 1 > settings.CatalogTopicMaxSetSize) return members;
        for (var n = from; n <= to; n++) members.Add(prefix + n.ToString(CultureInfo.InvariantCulture));
        return members;
    }

    private static bool IsHouseNumber(string number, AppSettings settings)
    {
        var letters = new string(number.TakeWhile(char.IsLetter).ToArray());
        return letters.Length > 0 && settings.CatalogTopicHouseNumberPrefixes.Contains(letters, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The item's own picture is the stamp's catalogue picture: its caption starts with exactly this number.</summary>
    private static void RememberPicture(WantedStamp stamp, JsonElement item, string caption, AppSettings settings)
    {
        if (!Uri.TryCreate(settings.CatalogTopicSiteUrl, UriKind.Absolute, out var site)) return;
        if (!ListingExtractor.TryResolve(site, Text(item, "imageUrl"), out var image)) return;
        if (settings.CatalogPicturePlaceholderMarkers.Any(m => m.Length > 0 && image.AbsoluteUri.Contains(m, StringComparison.OrdinalIgnoreCase))) return;
        if (!ListingExtractor.TryResolve(site, Text(item, "url"), out var page)) return;
        stamp.PictureTitle = caption;
        stamp.PictureImageUrl = image.AbsoluteUri;
        stamp.PicturePageUrl = page.AbsoluteUri;
    }

    private static string Shorten(string text) => text.Length > MaxNotesLength ? text[..MaxNotesLength] : text;

    /// <summary>A text field, with the service's HTML escapes ("&amp;quot;", "&amp;gt;") undone.</summary>
    private static string Text(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? WebUtility.HtmlDecode(value.GetString() ?? "").Trim()
            : "";

    private static int Number(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value)) return 0;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)) return Math.Max(0, number);
        return value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
    }
}
