using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace StampFinder.Core;

/// <param name="Condition">What the website itself says about condition, if anything.</param>
/// <param name="Format">What the website itself says about format (single, plate block...), if anything.</param>
/// <param name="ListedUtc">When the website says the item was listed, if it says.</param>
public sealed record FoundItem(string ItemKey, string Url, string Title, string Price, string Seller = "", string Condition = "", string Format = "", DateTime? ListedUtc = null, string ImageUrl = "");

/// <summary>Pulls listings out of a search results page using a site's item link pattern.</summary>
public static class ListingExtractor
{
    private const int MaxTitleLength = 300;
    private const int MaxContainerDepth = 8;
    private const int MinMarkedTitleLength = 3;
    private const string TitleClassHint = "title";
    private const string PriceClassHint = "price";
    private const string SellerClassHint = "seller";
    private const int MaxDetailLength = 120;
    private const int EarliestListingYear = 1995;   // before online stamp selling: such a "date" is a default value, not a listing date

    /// <summary>
    /// Id of the block the built-in browser appends to a page: a JSON array of
    /// {url, seller, condition, format, listed} read from the data the page carries about its listings.
    /// </summary>
    public const string PageDataElementId = "stampfinder-page-data";

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);
    private static readonly Regex PricePattern = new(
        @"(?:US\s*|C\s*|AU\s*)?[$€£]\s?\d[\d,]*(?:\.\d{1,2})?|\b\d[\d,]*(?:\.\d{2})?\s?(?:USD|EUR|GBP|CAD|AUD)\b",
        RegexOptions.CultureInvariant);

    // Phrases that only appear on bot-check / refusal pages, never on an ordinary "no results" page.
    private static readonly string[] ChallengeMarkers =
    {
        "verify you are human", "verify you are a human", "are you a robot", "pardon our interruption",
        "access denied", "unusual traffic", "px-captcha", "<title>just a moment",
        "enable javascript and cookies to continue",
    };

    public static IHtmlDocument Parse(string html) => new HtmlParser().ParseDocument(html);

    public static bool LooksLikeChallengePage(string html) =>
        ChallengeMarkers.Any(m => html.Contains(m, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Identity of a listing: host plus the part of the address the pattern matched, so
    /// tracking parameters never make one listing look like two. A named group "id" narrows
    /// the identity to one query parameter.
    /// </summary>
    public static string? ItemKeyFor(Uri uri, Regex itemLinkPattern)
    {
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return null;
        var match = itemLinkPattern.Match(uri.PathAndQuery);
        if (!match.Success || match.Length == 0) return null;
        var host = uri.Host.ToLowerInvariant();
        var id = match.Groups["id"];
        return id.Success ? $"{host}{uri.AbsolutePath}?{id.Value}" : host + match.Value;
    }

    public static bool TryResolve(Uri pageUri, string? href, out Uri resolved)
    {
        resolved = null!;
        if (string.IsNullOrWhiteSpace(href)) return false;
        if (!Uri.TryCreate(pageUri, href.Trim(), out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        resolved = uri;
        return true;
    }

    /// <summary>
    /// The listing's title. When a link wraps a whole card (picture, title, price, shipping),
    /// the element the site itself marks as the title is used instead of all the card's text.
    /// </summary>
    public static string AnchorText(IElement anchor)
    {
        var marked = MarkedText(anchor, TitleClassHint);
        if (marked.Length >= MinMarkedTitleLength) return marked;

        var text = Clean(anchor.TextContent);
        if (text.Length > 0) return text;
        var alt = anchor.QuerySelector("img[alt]")?.GetAttribute("alt");
        if (!string.IsNullOrWhiteSpace(alt)) return Clean(alt);
        return Clean(anchor.GetAttribute("title") ?? "");
    }

    /// <summary>Text of the first descendant whose class name contains the hint, or "".</summary>
    private static string MarkedText(IElement root, string classHint, Func<string, bool>? accept = null)
    {
        foreach (var element in root.QuerySelectorAll("[class]"))
        {
            if (element.ClassName?.Contains(classHint, StringComparison.OrdinalIgnoreCase) != true) continue;
            var text = Clean(element.TextContent);
            if (text.Length > 0 && (accept is null || accept(text))) return text;
        }
        return "";
    }

    /// <summary>
    /// Price from the element the site marks as a price; otherwise the first price-looking text
    /// in the listing's block that is not part of its title ("CV $125" in a title is not the price).
    /// </summary>
    private static string PriceIn(IElement container, string title)
    {
        var marked = MarkedText(container, PriceClassHint, PricePattern.IsMatch);
        var text = marked.Length > 0 ? marked : Clean(container.TextContent);
        if (marked.Length == 0 && title.Length > 0) text = text.Replace(title, " ");
        var price = PricePattern.Match(text);
        return price.Success ? Clean(price.Value) : "";
    }

    public static IReadOnlyList<FoundItem> Extract(string html, Uri pageUri, Regex itemLinkPattern) =>
        Extract(Parse(html), pageUri, itemLinkPattern);

    public static IReadOnlyList<FoundItem> Extract(IHtmlDocument document, Uri pageUri, Regex itemLinkPattern)
    {
        var anchorKeys = new Dictionary<IElement, string>();
        var best = new Dictionary<string, (Uri Url, string Title, IElement Anchor)>();
        var order = new List<string>();

        foreach (var anchor in document.QuerySelectorAll("a[href]"))
        {
            if (!TryResolve(pageUri, anchor.GetAttribute("href"), out var uri)) continue;
            var key = ItemKeyFor(uri, itemLinkPattern);
            if (key is null) continue;

            anchorKeys[anchor] = key;
            var title = AnchorText(anchor);
            if (!best.TryGetValue(key, out var current))
            {
                best[key] = (uri, title, anchor);
                order.Add(key);
            }
            else if (title.Length > current.Title.Length)
            {
                best[key] = (current.Url, title, anchor);
            }
        }

        var details = PageData(document, pageUri, itemLinkPattern);
        var items = new List<FoundItem>(order.Count);
        foreach (var key in order)
        {
            var (url, title, anchor) = best[key];
            var container = ContainerOf(anchor, key, anchorKeys);
            if (title.Length == 0)
                title = Clean(container.QuerySelector("h1,h2,h3,h4,h5,h6")?.TextContent ?? "");
            details.TryGetValue(key, out var detail);
            var seller = detail.Seller is { Length: > 0 } named ? named : Detail(MarkedText(container, SellerClassHint));
            var image = detail.Image is { Length: > 0 } pictured ? pictured : ImageIn(container, pageUri);
            items.Add(new FoundItem(key, url.AbsoluteUri, title, PriceIn(container, title), seller, detail.Condition ?? "", detail.Format ?? "", detail.Listed, image));
        }
        return items;
    }

    /// <summary>Seller, condition and format per listing from the page-data block, keyed like the listings; empty when there is none.</summary>
    /// <summary>The listing's own photo in its block of the page; "" when it has none or it is drawn later by script.</summary>
    private static string ImageIn(IElement container, Uri pageUri)
    {
        foreach (var image in container.QuerySelectorAll("img"))
        {
            var source = image.GetAttribute("src");
            if (string.IsNullOrWhiteSpace(source) || source.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                source = image.GetAttribute("data-src");
            if (TryResolve(pageUri, source, out var uri)) return uri.AbsoluteUri;
        }
        return "";
    }

    private static Dictionary<string, (string Seller, string Condition, string Format, DateTime? Listed, string Image)> PageData(IHtmlDocument document, Uri pageUri, Regex itemLinkPattern)
    {
        var found = new Dictionary<string, (string, string, string, DateTime?, string)>();
        var block = document.GetElementById(PageDataElementId)?.TextContent;
        if (string.IsNullOrWhiteSpace(block)) return found;
        try
        {
            using var json = JsonDocument.Parse(block);
            if (json.RootElement.ValueKind != JsonValueKind.Array) return found;
            foreach (var entry in json.RootElement.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object) continue;
                if (!TryResolve(pageUri, Field(entry, "url"), out var uri)) continue;
                var key = ItemKeyFor(uri, itemLinkPattern);
                if (key is null || found.ContainsKey(key)) continue;
                found[key] = (Detail(Field(entry, "seller")), Detail(Field(entry, "condition")), Detail(Field(entry, "format")), ParseListed(Field(entry, "listed")),
                    TryResolve(pageUri, Field(entry, "image"), out var picture) ? picture.AbsoluteUri : "");
            }
        }
        catch (JsonException)
        {
            // The block is a convenience read from the page's own data; without it the title still classifies the listing.
        }
        return found;
    }

    /// <summary>A website's listing time as UTC; null when it is missing or not a date.</summary>
    public static DateTime? ParseListed(string? text) =>
        DateTimeOffset.TryParse(text, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal, out var when) && when.Year >= EarliestListingYear
            ? when.UtcDateTime
            : null;

    private static string Field(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private static string Detail(string text)
    {
        var clean = Whitespace.Replace(text, " ").Trim();
        return clean.Length <= MaxDetailLength ? clean : clean[..MaxDetailLength];
    }

    /// <summary>The largest enclosing element that still belongs to this one listing.</summary>
    private static IElement ContainerOf(IElement anchor, string key, Dictionary<IElement, string> anchorKeys)
    {
        var container = anchor;
        var candidate = anchor.ParentElement;
        for (var depth = 0; candidate is not null && depth < MaxContainerDepth; depth++)
        {
            var foreign = candidate.QuerySelectorAll("a[href]")
                .Any(a => anchorKeys.TryGetValue(a, out var other) && other != key);
            if (foreign) break;
            container = candidate;
            candidate = candidate.ParentElement;
        }
        return container;
    }

    private static string Clean(string text)
    {
        var clean = Whitespace.Replace(text, " ").Trim();
        return clean.Length <= MaxTitleLength ? clean : clean[..MaxTitleLength];
    }
}
