using System.Collections.Concurrent;
using System.Text;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace Canallas.Api.Authentication;

public sealed class FirebaseSigningKeyCache(IHttpClientFactory httpClientFactory)
{
    private static readonly Uri SigningCertificatesUri = new(
        "https://www.googleapis.com/robot/v1/metadata/x509/securetoken@system.gserviceaccount.com");

    private readonly HttpClient _httpClient = httpClientFactory.CreateClient(nameof(FirebaseSigningKeyCache));
    private readonly ConcurrentDictionary<string, RsaSecurityKey> _keys = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private volatile int _refreshMaxAgeSeconds = 3600;
    private long _lastRefreshUnix;

    public IReadOnlyCollection<SecurityKey> GetSigningKeys(string? kid)
    {
        if (!string.IsNullOrEmpty(kid) && _keys.TryGetValue(kid, out var matched))
        {
            return [matched];
        }

        return _keys.Values.Cast<SecurityKey>().ToArray();
    }

    public bool ContainsKey(string kid) => _keys.ContainsKey(kid);

    public int RefreshMaxAgeSeconds => _refreshMaxAgeSeconds;

    public bool ShouldRefresh() =>
        _keys.IsEmpty || DateTimeOffset.UtcNow.ToUnixTimeSeconds() - _lastRefreshUnix >= _refreshMaxAgeSeconds;

    public void SignalRefreshFromUnknownKid() => _ = RefreshAsync(CancellationToken.None);

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        if (!await _refreshLock.WaitAsync(0, cancellationToken))
        {
            return;
        }

        try
        {
            using var response = await _httpClient.GetAsync(SigningCertificatesUri, cancellationToken);

            response.EnsureSuccessStatusCode();

            if (response.Headers.CacheControl?.MaxAge is { } maxAge)
            {
                _refreshMaxAgeSeconds = Math.Max(60, (int)maxAge.TotalSeconds);
            }

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);

            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);

            var refreshed = new ConcurrentDictionary<string, RsaSecurityKey>(StringComparer.Ordinal);

            foreach (var property in document.RootElement.EnumerateObject())
            {
                var pem = property.Value.GetString();

                if (string.IsNullOrWhiteSpace(pem))
                {
                    continue;
                }

                var certificate = X509CertificateLoader.LoadCertificate(Encoding.UTF8.GetBytes(pem));

                var rsa = certificate.GetRSAPublicKey()
                    ?? throw new InvalidOperationException("Firebase signing certificate does not contain an RSA public key.");

                var securityKey = new RsaSecurityKey(rsa) { KeyId = property.Name };

                refreshed[property.Name] = securityKey;
            }

            if (refreshed.IsEmpty)
            {
                throw new InvalidOperationException("Firebase signing key endpoint returned no keys.");
            }

            _keys.Clear();

            foreach (var pair in refreshed)
            {
                _keys[pair.Key] = pair.Value;
            }

            _lastRefreshUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
        finally
        {
            _refreshLock.Release();
        }
    }
}