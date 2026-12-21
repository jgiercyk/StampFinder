using System.Globalization;
using System.Net;
using System.Text.Json;

namespace StampFinder.Core;

/// <summary>Supplies the owner's HipStamp API key; null when none is stored.</summary>
public interface IHipStampKeySource
{
    string? GetHipStampKey();
}

public sealed class HipStampSearchResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = "";
    public IReadOnlyList<FoundItem> Items { get; init; } = Array.Empty<FoundItem>();

    /// <summary>HipStamp answered HTTP 429: the allowance of calls is used up for now.</summary>
    public bool RateLimited { get; init; }
}

/// <summary>
/// Searches HipStamp through its official API (active listings of every seller, by search words).
/// The key travels in a request header only: it is never put in an address, a message or a log.
/// Safe to call from several tasks at once; the client holds no state between calls.
/// </summary>
public sealed class HipStampClient : IDisposable
{
    public const string NoKeyMessage = "no HipStamp API key is stored (File > HipStamp API Key...)";

    // The service's own parameter and field names; they are part of its interface, not settings.
    private const string KeywordsParameter = "keywords";
    private const string LimitParameter = "limit";
    private const string PageParameter = "page";
    private const string ResultsField = "results";
    private const string CountField = "count";
    private const string ErrorsField = "errors";
    private const string ListedTimeFormat = "yyyy-MM-dd HH:mm:ss";
    private const string KeyPrefix = "/listing/";

    private readonly HttpClient _client;
    private readonly AppSettings _settings;
    private readonly IHipStampKeySource _keys;

    public HipStampClient(AppSettings settings, IHipStampKeySource keys, HttpMessageHandler? handler = null)
    {
        _settings = settings;
        _keys = keys;
        _client = handler is null ? new HttpClient() : new HttpClient(handler);
        _client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
    }

    public bool HasKey => _keys.GetHipStampKey() is not null;

    public async Task<HipStampSearchResult> SearchAsync(string query, int maxPages, CancellationToken ct)
    {
        try
        {
            return await SearchCoreAsync(query, maxPages, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Fail("HipStamp did not answer in time");
        }
        catch (HttpRequestException ex)
        {
            return Fail("network error talking to HipStamp: " + (ex.InnerException?.Message ?? ex.Message));
        }
        catch (JsonException ex)
        {
            return Fail("HipStamp sent an answer that could not be read: " + ex.Message);
        }
    }

    private async Task<HipStampSearchResult> SearchCoreAsync(string query, int maxPages, CancellationToken ct)
    {
        var key = _keys.GetHipStampKey();
        if (key is null) return Fail(NoKeyMessage);
        if (query.Trim().Length == 0) return Fail("there are no search words to send to HipStamp");

        var zone = ListingTimeZone();
        var items = new List<FoundItem>();
        var seen = new HashSet<string>();
        var pageSize = _settings.HipStampPageSize;

        for (var page = 1; page <= Math.Max(1, maxPages); page++)
        {
            if (page > 1 && _settings.HipStampDelayBetweenRequestsMs > 0)
                await Task.Delay(_settings.HipStampDelayBetweenRequestsMs, ct).ConfigureAwait(false);

            var url = $"{_settings.HipStampSearchUrl}?{KeywordsParameter}={Uri.EscapeDataString(query)}&{LimitParameter}={pageSize}&{PageParameter}={page}";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation(_settings.HipStampKeyHeader, key);
            request.Headers.TryAddWithoutValidation("Accept", "application/json");
            using var response = await _client.SendAsync(request, ct).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return new HipStampSearchResult { Ok = false, RateLimited = true, Error = $"HipStamp answered HTTP 429 (its allowance of searches is used up for now): {DescribeError(body)}" };
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return Fail($"HipStamp refused the API key (HTTP {(int)response.StatusCode}: {DescribeError(body)}). Check it under File > HipStamp API Key...");
            if (response.StatusCode != HttpStatusCode.OK) return Fail($"HipStamp answered HTTP {(int)response.StatusCode}: {DescribeError(body)}");

            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            // An answer without a results list is not "nothing for sale": saying so would delete saved listings.
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(ResultsField, out var results) || results.ValueKind != JsonValueKind.Array)
                return Fail("HipStamp's answer held no list of results: " + DescribeError(body));

            var onPage = 0;
            foreach (var listing in results.EnumerateArray())
            {
                onPage++;
                var item = ToFoundItem(listing, zone);
                if (item is not null && seen.Add(item.ItemKey)) items.Add(item);
            }

            var total = root.TryGetProperty(CountField, out var count) ? Number(count) : null;
            if (onPage < pageSize || (total is { } all && page * pageSize >= all)) break;
        }

        return new HipStampSearchResult { Ok = true, Items = items };
    }

    /// <summary>HipStamp gives listing times as clock time in one time zone, with no offset.</summary>
    private TimeZoneInfo ListingTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(_settings.HipStampTimeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new JsonException($"Settings.HipStampTimeZoneId '{_settings.HipStampTimeZoneId}' is not a time zone this PC knows");
        }
    }

    private FoundItem? ToFoundItem(JsonElement listing, TimeZoneInfo zone)
    {
        if (listing.ValueKind != JsonValueKind.Object) return null;
        if (!SearchUrlBuilder.IsHttpUrl(Text(listing, "url"), out var address)) return null;
        if (!address.AbsolutePath.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase)) return null;

        // Host and path only: the same identity the listing has when read from HipStamp's web pages,
        // and "?sponsored=1" never makes one listing look like two.
        var path = address.AbsolutePath.TrimEnd('/');
        var key = address.Host.ToLowerInvariant() + path;
        var url = address.GetLeftPart(UriPartial.Authority) + path;

        var amount = Text(listing, "current_price");
        var currency = Text(listing, "currency");
        var price = amount.Length == 0 ? ""
            : string.Equals(currency, _settings.HipStampDollarCurrency, StringComparison.OrdinalIgnoreCase) ? "$" + amount
            : (amount + " " + currency).Trim();
        if (price.Length > 0 && Text(listing, "listing_type") == "auction") price += " (bid)";

        var image = "";
        if (listing.TryGetProperty("images", out var images) && images.ValueKind == JsonValueKind.Array)
            image = images.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetString() ?? "")
                .FirstOrDefault(u => SearchUrlBuilder.IsHttpUrl(u, out _)) ?? "";

        return new FoundItem(key, url, WebUtility.HtmlDecode(Text(listing, "name")).Trim(), price,
            Text(listing, "username"),
            Text(listing, "item_specifics_04_condition"),
            Text(listing, "item_specifics_05_stamp_format"),
            ParseListed(Text(listing, "start_time"), zone),
            image);
    }

    /// <summary>"2023-12-21 23:09:20" in HipStamp's time zone, as UTC; null when it is not such a time.</summary>
    public static DateTime? ParseListed(string text, TimeZoneInfo zone)
    {
        if (!DateTime.TryParseExact(text, ListedTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local)) return null;
        if (zone.IsInvalidTime(local)) return null;   // the hour skipped when clocks go forward
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), zone);
    }

    /// <summary>HipStamp sends most values as strings ("35.00", "1") but may send numbers.</summary>
    private static string Text(JsonElement element, string name) =>
        !element.TryGetProperty(name, out var value) ? ""
        : value.ValueKind == JsonValueKind.String ? value.GetString() ?? ""
        : value.ValueKind == JsonValueKind.Number ? value.GetRawText()
        : "";

    private static long? Number(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var n) ? n
        : value.ValueKind == JsonValueKind.String && long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed
        : null;

    /// <summary>The service's own words from {"errors":[...]}; a body that is not that carries nothing worth showing.</summary>
    private static string DescribeError(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty(ErrorsField, out var errors) && errors.ValueKind == JsonValueKind.Array)
            {
                var messages = errors.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString() ?? "").Where(m => m.Length > 0).ToList();
                if (messages.Count > 0) return string.Join("; ", messages);
            }
        }
        catch (JsonException)
        {
        }
        return "no details given";
    }

    private static HipStampSearchResult Fail(string error) => new() { Ok = false, Error = error };

    public void Dispose() => _client.Dispose();
}
