using System.Net;
using System.Text;

namespace StampFinder.Core;

public sealed class FetchResult
{
    public int Status { get; init; }
    public string Html { get; init; } = "";
    public Uri FinalUri { get; init; } = null!;
    public string? Error { get; init; }

    public bool Ok => Error is null && Status is >= 200 and < 300;

    public string Describe() => Error ?? $"HTTP {Status}";
}

public interface IPageFetcher
{
    Task<FetchResult> GetAsync(Uri uri, CancellationToken ct);
}

/// <summary>
/// HTTP GET with a timeout and a response size cap. Network failures come back as
/// <see cref="FetchResult.Error"/>; only caller cancellation throws.
/// Safe to share: HttpClient is thread-safe and this class holds no other mutable state.
/// </summary>
public sealed class HttpPageFetcher : IPageFetcher, IDisposable
{
    private readonly HttpClient _client;
    private readonly int _maxBytes;

    public HttpPageFetcher(AppSettings settings)
    {
        _maxBytes = settings.MaxResponseBytes;
        _client = new HttpClient(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            UseCookies = true,
        })
        {
            Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds),
        };
        _client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", settings.UserAgent);
        _client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        _client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
    }

    public async Task<FetchResult> GetAsync(Uri uri, CancellationToken ct)
    {
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return new FetchResult { FinalUri = uri, Error = $"Unsupported address scheme '{uri.Scheme}'." };

        try
        {
            using var response = await _client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            var finalUri = response.RequestMessage?.RequestUri ?? uri;
            await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);

            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, ct).ConfigureAwait(false)) > 0)
            {
                buffer.Write(chunk, 0, read);
                if (buffer.Length > _maxBytes)
                    return new FetchResult { FinalUri = finalUri, Status = (int)response.StatusCode, Error = $"Response larger than {_maxBytes} bytes; skipped." };
            }

            return new FetchResult
            {
                FinalUri = finalUri,
                Status = (int)response.StatusCode,
                Html = Decode(buffer.ToArray(), response.Content.Headers.ContentType?.CharSet),
            };
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new FetchResult { FinalUri = uri, Error = "Timed out." };
        }
        catch (HttpRequestException ex)
        {
            return new FetchResult { FinalUri = uri, Error = "Network error: " + (ex.InnerException?.Message ?? ex.Message) };
        }
        catch (IOException ex)
        {
            return new FetchResult { FinalUri = uri, Error = "Network error: " + ex.Message };
        }
    }

    /// <summary>Downloads a file (a picture) with the same timeout and size cap; null plus a reason on failure.</summary>
    public async Task<(byte[]? Bytes, string Error)> GetBytesAsync(Uri uri, CancellationToken ct)
    {
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return (null, $"Unsupported address scheme '{uri.Scheme}'.");
        try
        {
            using var response = await _client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return (null, $"HTTP {(int)response.StatusCode}");
            await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, ct).ConfigureAwait(false)) > 0)
            {
                buffer.Write(chunk, 0, read);
                if (buffer.Length > _maxBytes) return (null, $"larger than {_maxBytes} bytes");
            }
            return (buffer.ToArray(), "");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return (null, "timed out");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            return (null, "network error: " + (ex.InnerException?.Message ?? ex.Message));
        }
    }

    private static string Decode(byte[] bytes, string? charset)
    {
        var encoding = Encoding.UTF8;
        if (!string.IsNullOrWhiteSpace(charset))
        {
            try { encoding = Encoding.GetEncoding(charset.Trim('"')); }
            catch (ArgumentException) { /* unknown charset label from the server: UTF-8 is the sane fallback */ }
        }
        return encoding.GetString(bytes);
    }

    public void Dispose() => _client.Dispose();
}
