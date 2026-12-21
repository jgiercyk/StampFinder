using System.Security.Cryptography;
using System.Text;
using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Keeps the eBay API keys and the HipStamp API key in credentials.json, the secrets encrypted by
/// Windows DPAPI for the current user. Each decrypted value is held in one immutable snapshot, so
/// reading it from a search running on another thread is safe. Secrets are never logged or shown.
/// </summary>
public sealed class CredentialStore : IEbayCredentialSource, IHipStampKeySource
{
    private sealed class Stored
    {
        public string EbayClientId { get; set; } = "";
        public string EbayClientSecretProtected { get; set; } = "";
        public string HipStampApiKeyProtected { get; set; } = "";
    }

    private readonly DataStore _store;
    private volatile EbayCredentials? _current;
    private volatile string? _hipStampKey;

    public CredentialStore(DataStore store)
    {
        _store = store;
        Stored? stored;
        try
        {
            stored = store.LoadFile<Stored>(store.CredentialsPath);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            LoadProblem = $"The stored API keys could not be read ({ex.Message}). Enter them again under the File menu.";
            return;
        }
        if (stored is null) return;

        // Each is read on its own: one damaged entry does not take the other with it.
        try
        {
            if (stored.EbayClientId.Length > 0 && stored.EbayClientSecretProtected.Length > 0)
                _current = new EbayCredentials(stored.EbayClientId, Unprotect(stored.EbayClientSecretProtected));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            LoadProblem = $"The stored eBay API keys could not be read ({ex.Message}). Enter them again under File > eBay API Keys...";
        }
        try
        {
            if (stored.HipStampApiKeyProtected.Length > 0) _hipStampKey = Unprotect(stored.HipStampApiKeyProtected);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            HipStampLoadProblem = $"The stored HipStamp API key could not be read ({ex.Message}). Enter it again under File > HipStamp API Key...";
        }
    }

    /// <summary>Why stored keys were unusable at start-up, or null.</summary>
    public string? LoadProblem { get; }
    public string? HipStampLoadProblem { get; }

    public string ClientId => _current?.ClientId ?? "";

    public EbayCredentials? Get() => _current;

    public string? GetHipStampKey() => _hipStampKey;

    /// <summary>An empty secret keeps the stored one.</summary>
    public void Save(string clientId, string newSecret)
    {
        var secret = newSecret.Length > 0 ? newSecret : _current?.ClientSecret
            ?? throw new InvalidDataException("A Cert ID (Client Secret) is required.");
        if (clientId.Length == 0) throw new InvalidDataException("An App ID (Client ID) is required.");

        var credentials = new EbayCredentials(clientId, secret);
        Write(credentials, _hipStampKey);
        _current = credentials;
    }

    public void Clear()
    {
        Write(null, _hipStampKey);
        _current = null;
    }

    public void SaveHipStampKey(string key)
    {
        if (key.Length == 0) throw new InvalidDataException("An API key is required.");
        if (key.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) throw new InvalidDataException("The API key must be one run of characters, without spaces or line breaks.");
        Write(_current, key);
        _hipStampKey = key;
    }

    public void ClearHipStampKey()
    {
        Write(_current, null);
        _hipStampKey = null;
    }

    /// <summary>Writes both entries together, so saving one never drops the other.</summary>
    private void Write(EbayCredentials? ebay, string? hipStampKey) =>
        _store.SaveFile(_store.CredentialsPath, new Stored
        {
            EbayClientId = ebay?.ClientId ?? "",
            EbayClientSecretProtected = ebay is null ? "" : Protect(ebay.ClientSecret),
            HipStampApiKeyProtected = hipStampKey is null ? "" : Protect(hipStampKey),
        });

    private static string Protect(string secret) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), null, DataProtectionScope.CurrentUser));

    private static string Unprotect(string stored) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored), null, DataProtectionScope.CurrentUser));
}
