using System.Security.Cryptography;
using System.Text;
using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Keeps the eBay API keys in credentials.json with the secret encrypted by Windows DPAPI for the
/// current user. The decrypted pair is held in one immutable snapshot, so reading it from a
/// search running on another thread is safe. The secret is never logged or shown.
/// </summary>
public sealed class CredentialStore : IEbayCredentialSource
{
    private sealed class Stored
    {
        public string EbayClientId { get; set; } = "";
        public string EbayClientSecretProtected { get; set; } = "";
    }

    private readonly DataStore _store;
    private volatile EbayCredentials? _current;

    public CredentialStore(DataStore store)
    {
        _store = store;
        try
        {
            var stored = store.LoadFile<Stored>(store.CredentialsPath);
            if (stored is null || stored.EbayClientId.Length == 0 || stored.EbayClientSecretProtected.Length == 0) return;
            var secret = ProtectedData.Unprotect(Convert.FromBase64String(stored.EbayClientSecretProtected), null, DataProtectionScope.CurrentUser);
            _current = new EbayCredentials(stored.EbayClientId, Encoding.UTF8.GetString(secret));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or InvalidDataException or IOException)
        {
            LoadProblem = $"The stored eBay API keys could not be read ({ex.Message}). Enter them again under File > eBay API Keys...";
        }
    }

    /// <summary>Why stored keys were unusable at start-up, or null.</summary>
    public string? LoadProblem { get; }

    public string ClientId => _current?.ClientId ?? "";

    public EbayCredentials? Get() => _current;

    /// <summary>An empty secret keeps the stored one.</summary>
    public void Save(string clientId, string newSecret)
    {
        var secret = newSecret.Length > 0 ? newSecret : _current?.ClientSecret
            ?? throw new InvalidDataException("A Cert ID (Client Secret) is required.");
        if (clientId.Length == 0) throw new InvalidDataException("An App ID (Client ID) is required.");

        var protectedSecret = ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), null, DataProtectionScope.CurrentUser);
        _store.SaveFile(_store.CredentialsPath, new Stored
        {
            EbayClientId = clientId,
            EbayClientSecretProtected = Convert.ToBase64String(protectedSecret),
        });
        _current = new EbayCredentials(clientId, secret);
    }

    public void Clear()
    {
        _store.SaveFile(_store.CredentialsPath, new Stored());
        _current = null;
    }
}
