using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace StampFinder.Core;

public sealed record EbayCredentials(string ClientId, string ClientSecret);

/// <summary>Supplies the owner's eBay developer keys; null when none are stored.</summary>
public interface IEbayCredentialSource
{
    EbayCredentials? Get();
}

/// <summary>One value of an item detail in a category ("Radio") and how many listings carry it.</summary>
public sealed record EbayTopic(string Name, int Listings);

public sealed class EbayTopicsResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = "";
    public IReadOnlyList<EbayTopic> Topics { get; init; } = Array.Empty<EbayTopic>();
}

public sealed class EbaySearchResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = "";
    public IReadOnlyList<FoundItem> Items { get; init; } = Array.Empty<FoundItem>();

    /// <summary>eBay answered HTTP 429: the allowance of calls is used up for now.</summary>
    public bool RateLimited { get; init; }
}

/// <summary>
/// Searches eBay through its official Browse API (item_summary/search) with an application
/// access token (OAuth client-credentials grant). Addresses and scope come from settings.
/// Safe to call from several tasks at once: HttpClient is thread-safe, and the one piece of
/// shared state, the cached token, is read and renewed behind a gate.
/// </summary>
public sealed class EbayClient : IDisposable
{
    public const string NoKeysMessage = "no eBay API keys are stored (File > eBay API Keys...)";

    private const string MarketplaceHeader = "X-EBAY-C-MARKETPLACE-ID";
    private static readonly TimeSpan TokenSafetyMargin = TimeSpan.FromMinutes(2);

    private readonly HttpClient _client;
    private readonly AppSettings _settings;
    private readonly IEbayCredentialSource _credentials;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _token;
    private string? _tokenClientId;
    private DateTime _tokenExpiresUtc;

    public EbayClient(AppSettings settings, IEbayCredentialSource credentials, HttpMessageHandler? handler = null)
    {
        _settings = settings;
        _credentials = credentials;
        _client = handler is null ? new HttpClient() : new HttpClient(handler);
        _client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
    }

    public bool HasCredentials => _credentials.Get() is not null;

    /// <summary>Forgets the cached token, e.g. after the keys were changed.</summary>
    public void ForgetToken() => _token = null;

    public Task<EbaySearchResult> SearchAsync(
        string query, string marketplaceId, string categoryId, int maxPages, CancellationToken ct) =>
        SearchAsync(query, marketplaceId, categoryId, maxPages, "", "", ct);

    /// <summary>The topics eBay offers in a category (the values of one item detail), most-listed first.</summary>
    public async Task<EbayTopicsResult> TopicsAsync(string marketplaceId, string categoryId, string aspectName, CancellationToken ct)
    {
        var search = await RunAsync(async () =>
        {
            var credentials = _credentials.Get();
            if (credentials is null) return (Fail(NoKeysMessage), Array.Empty<EbayTopic>());
            var url = _settings.EbaySearchUrl + "?category_ids=" + Uri.EscapeDataString(categoryId) + "&limit=1&fieldgroups=ASPECT_REFINEMENTS";
            var (status, body) = await GetWithTokenAsync(url, marketplaceId, credentials, ct).ConfigureAwait(false);
            if (status is null) return (Fail(body), Array.Empty<EbayTopic>());
            if (status != HttpStatusCode.OK) return (Fail($"eBay answered HTTP {(int)status}: {DescribeError(body)}"), Array.Empty<EbayTopic>());

            using var json = JsonDocument.Parse(body);
            var topics = new List<EbayTopic>();
            if (json.RootElement.TryGetProperty("refinement", out var refinement) &&
                refinement.TryGetProperty("aspectDistributions", out var aspects) && aspects.ValueKind == JsonValueKind.Array)
            {
                foreach (var aspect in aspects.EnumerateArray())
                {
                    if (!string.Equals(Text(aspect, "localizedAspectName"), aspectName, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!aspect.TryGetProperty("aspectValueDistributions", out var values) || values.ValueKind != JsonValueKind.Array) continue;
                    foreach (var value in values.EnumerateArray())
                    {
                        var name = Text(value, "localizedAspectValue");
                        var count = value.TryGetProperty("matchCount", out var matches) && matches.TryGetInt32(out var n) ? n : 0;
                        if (name.Length > 0) topics.Add(new EbayTopic(name, count));
                    }
                }
            }
            return (new EbaySearchResult { Ok = true }, topics.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToArray());
        }, error => (Fail(error), Array.Empty<EbayTopic>()), ct).ConfigureAwait(false);
        return new EbayTopicsResult { Ok = search.Item1.Ok, Error = search.Item1.Error, Topics = search.Item2 };
    }

    /// <summary>
    /// Searches a category; with an aspect name and value, only listings carrying that item detail
    /// (Topic = Radio). The query may be empty when a category is given.
    /// </summary>
    public Task<EbaySearchResult> SearchAsync(
        string query, string marketplaceId, string categoryId, int maxPages, string aspectName, string aspectValue, CancellationToken ct) =>
        RunAsync(() => SearchCoreAsync(query, marketplaceId, categoryId, maxPages, aspectName, aspectValue, ct), Fail, ct);

    /// <summary>Runs one eBay call and turns transport failures into a described failure.</summary>
    private async Task<T> RunAsync<T>(Func<Task<T>> call, Func<string, T> fail, CancellationToken ct)
    {
        try
        {
            return await call().ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return fail("eBay did not answer in time");
        }
        catch (HttpRequestException ex)
        {
            return fail("network error talking to eBay: " + (ex.InnerException?.Message ?? ex.Message));
        }
        catch (JsonException ex)
        {
            return fail("eBay sent an answer that could not be read: " + ex.Message);
        }
    }

    private async Task<EbaySearchResult> SearchCoreAsync(
        string query, string marketplaceId, string categoryId, int maxPages, string aspectName, string aspectValue, CancellationToken ct)
    {
        // eBay's form is aspect_filter=categoryId:261,Topic:{Radio}; a comma inside the value needs no escaping.
        var aspect = aspectName.Length > 0 && aspectValue.Length > 0 && categoryId.Length > 0
            ? "&aspect_filter=" + Uri.EscapeDataString($"categoryId:{categoryId},{aspectName}:{{{aspectValue}}}")
            : "";
        var credentials = _credentials.Get();
        if (credentials is null) return Fail(NoKeysMessage);

        var items = new List<FoundItem>();
        var seen = new HashSet<string>();
        var pageSize = _settings.EbayPageSize;

        for (var page = 0; page < Math.Max(1, maxPages); page++)
        {
            var url = _settings.EbaySearchUrl +
                      (query.Length > 0 ? "?q=" + Uri.EscapeDataString(query) + "&" : "?") +
                      "limit=" + pageSize +
                      aspect +
                      "&offset=" + (page * pageSize) +
                      (categoryId.Length > 0 ? "&category_ids=" + Uri.EscapeDataString(categoryId) : "");

            var (status, body) = await GetWithTokenAsync(url, marketplaceId, credentials, ct).ConfigureAwait(false);
            if (status is null) return Fail(body);
            if (status == HttpStatusCode.TooManyRequests)
                return new EbaySearchResult { Ok = false, RateLimited = true, Error = $"eBay answered HTTP 429 (its allowance of searches is used up for now): {DescribeError(body)}" };
            if (status != HttpStatusCode.OK) return Fail($"eBay answered HTTP {(int)status}: {DescribeError(body)}");

            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            // eBay omits itemSummaries entirely when nothing matches; that is a genuine empty result.
            if (!root.TryGetProperty("itemSummaries", out var summaries) || summaries.ValueKind != JsonValueKind.Array) break;

            foreach (var summary in summaries.EnumerateArray())
            {
                var item = ToFoundItem(summary);
                if (item is not null && seen.Add(item.ItemKey)) items.Add(item);
            }
            if (!root.TryGetProperty("next", out _)) break;
        }

        return new EbaySearchResult { Ok = true, Items = items };
    }

    /// <summary>Status is null when no token could be obtained; the string then holds the reason.</summary>
    private async Task<(HttpStatusCode? Status, string Body)> GetWithTokenAsync(
        string url, string marketplaceId, EbayCredentials credentials, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            var (token, tokenError) = await TokenAsync(credentials, ct).ConfigureAwait(false);
            if (token is null) return (null, tokenError);

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.TryAddWithoutValidation(MarketplaceHeader, marketplaceId);
            using var response = await _client.SendAsync(request, ct).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            // A token can be revoked before its stated expiry; fetch a fresh one once.
            if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
            {
                // Only the token this call used is dropped: another call may already have renewed it.
                Interlocked.CompareExchange(ref _token, null, token);
                continue;
            }
            return (response.StatusCode, body);
        }
    }

    /// <summary>The token to call with, fetched once however many calls are waiting for it; null plus the reason when there is none.</summary>
    private async Task<(string? Token, string Error)> TokenAsync(EbayCredentials credentials, CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var error = await EnsureTokenAsync(credentials, ct).ConfigureAwait(false);
            return error is null ? (_token, "") : (null, error);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Call only behind the gate.</summary>
    private async Task<string?> EnsureTokenAsync(EbayCredentials credentials, CancellationToken ct)
    {
        if (_token is not null && _tokenClientId == credentials.ClientId && DateTime.UtcNow < _tokenExpiresUtc) return null;

        using var request = new HttpRequestMessage(HttpMethod.Post, _settings.EbayTokenUrl);
        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials.ClientId + ":" + credentials.ClientSecret));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["scope"] = _settings.EbayScope,
        });

        using var response = await _client.SendAsync(request, ct).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            return $"eBay rejected the API keys (HTTP {(int)response.StatusCode}: {DescribeError(body)}). Check them under File > eBay API Keys...";

        using var json = JsonDocument.Parse(body);
        if (!json.RootElement.TryGetProperty("access_token", out var token) || token.GetString() is not { Length: > 0 } value)
            return "eBay's token answer contained no access token";

        var lifetime = json.RootElement.TryGetProperty("expires_in", out var expires) && expires.TryGetInt32(out var seconds)
            ? TimeSpan.FromSeconds(seconds)
            : TimeSpan.Zero;
        _token = value;
        _tokenClientId = credentials.ClientId;
        _tokenExpiresUtc = DateTime.UtcNow + lifetime - TokenSafetyMargin;
        return null;
    }

    private static FoundItem? ToFoundItem(JsonElement summary)
    {
        var url = Text(summary, "itemWebUrl");
        var id = Text(summary, "legacyItemId");
        if (id.Length == 0) id = Text(summary, "itemId");
        if (id.Length == 0 || !SearchUrlBuilder.IsHttpUrl(url, out _)) return null;

        var price = "";
        if (summary.TryGetProperty("price", out var amount) && amount.ValueKind == JsonValueKind.Object)
            price = (Text(amount, "value") + " " + Text(amount, "currency")).Trim();
        else if (summary.TryGetProperty("currentBidPrice", out var bid) && bid.ValueKind == JsonValueKind.Object)
            price = (Text(bid, "value") + " " + Text(bid, "currency") + " (bid)").Trim();

        var seller = summary.TryGetProperty("seller", out var who) && who.ValueKind == JsonValueKind.Object ? Text(who, "username") : "";

        // eBay gives stamps no condition; the category the seller filed the item under says both
        // condition and format ("1941-Now: Unused", "Plate Blocks/Multiples", "Covers > FDCs").
        var category = "";
        if (summary.TryGetProperty("categories", out var categories) && categories.ValueKind == JsonValueKind.Array)
            category = string.Join(" > ", categories.EnumerateArray().Select(c => Text(c, "categoryName")).Where(n => n.Length > 0).Reverse());
        var condition = string.Join(" | ", new[] { Text(summary, "condition"), category }.Where(s => s.Length > 0));

        // itemCreationDate is when this listing started; itemOriginDate (the first of a relisted series) is the fallback.
        var listed = ListingExtractor.ParseListed(Text(summary, "itemCreationDate")) ?? ListingExtractor.ParseListed(Text(summary, "itemOriginDate"));

        // thumbnailImages holds the full-size photo; image is the small one shown in search results.
        var image = "";
        if (summary.TryGetProperty("thumbnailImages", out var large) && large.ValueKind == JsonValueKind.Array)
            image = large.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.Object).Select(i => Text(i, "imageUrl")).FirstOrDefault(u => u.Length > 0) ?? "";
        if (image.Length == 0 && summary.TryGetProperty("image", out var small) && small.ValueKind == JsonValueKind.Object)
            image = Text(small, "imageUrl");

        return new FoundItem("ebay/" + id, url, Text(summary, "title"), price, seller, condition, category, listed, image);
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    /// <summary>Pulls the human message out of eBay's error JSON; never echoes keys or tokens.</summary>
    private static string DescribeError(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
            {
                var first = errors[0];
                var message = Text(first, "longMessage");
                return message.Length > 0 ? message : Text(first, "message");
            }
            var description = Text(root, "error_description");
            return description.Length > 0 ? description : Text(root, "error");
        }
        catch (JsonException)
        {
            return "no details given"; // a non-JSON error body carries nothing worth showing
        }
    }

    private static EbaySearchResult Fail(string error) => new() { Ok = false, Error = error };

    public void Dispose()
    {
        _client.Dispose();
        _gate.Dispose();
    }
}
