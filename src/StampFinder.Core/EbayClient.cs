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

public sealed class EbaySearchResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = "";
    public IReadOnlyList<FoundItem> Items { get; init; } = Array.Empty<FoundItem>();
}

/// <summary>
/// Searches eBay through its official Browse API (item_summary/search) with an application
/// access token (OAuth client-credentials grant). Addresses and scope come from settings.
/// Calls are serialised by a gate, so the cached token needs no further locking.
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

    public async Task<EbaySearchResult> SearchAsync(
        string query, string marketplaceId, string categoryId, int maxPages, CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await SearchCoreAsync(query, marketplaceId, categoryId, maxPages, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Fail("eBay did not answer in time");
        }
        catch (HttpRequestException ex)
        {
            return Fail("network error talking to eBay: " + (ex.InnerException?.Message ?? ex.Message));
        }
        catch (JsonException ex)
        {
            return Fail("eBay sent an answer that could not be read: " + ex.Message);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<EbaySearchResult> SearchCoreAsync(
        string query, string marketplaceId, string categoryId, int maxPages, CancellationToken ct)
    {
        var credentials = _credentials.Get();
        if (credentials is null) return Fail(NoKeysMessage);

        var items = new List<FoundItem>();
        var seen = new HashSet<string>();
        var pageSize = _settings.EbayPageSize;

        for (var page = 0; page < Math.Max(1, maxPages); page++)
        {
            var url = _settings.EbaySearchUrl +
                      "?q=" + Uri.EscapeDataString(query) +
                      "&limit=" + pageSize +
                      "&offset=" + (page * pageSize) +
                      (categoryId.Length > 0 ? "&category_ids=" + Uri.EscapeDataString(categoryId) : "");

            var (status, body) = await GetWithTokenAsync(url, marketplaceId, credentials, ct).ConfigureAwait(false);
            if (status is null) return Fail(body);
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
            var tokenError = await EnsureTokenAsync(credentials, ct).ConfigureAwait(false);
            if (tokenError is not null) return (null, tokenError);

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            request.Headers.TryAddWithoutValidation(MarketplaceHeader, marketplaceId);
            using var response = await _client.SendAsync(request, ct).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            // A token can be revoked before its stated expiry; fetch a fresh one once.
            if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
            {
                _token = null;
                continue;
            }
            return (response.StatusCode, body);
        }
    }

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

        return new FoundItem("ebay/" + id, url, Text(summary, "title"), price, seller, condition, category, listed);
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
