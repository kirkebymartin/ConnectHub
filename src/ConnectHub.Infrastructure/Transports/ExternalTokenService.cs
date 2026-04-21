using System.Text.Json;
using ConnectHub.Application.Services;
using ConnectHub.Database.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace ConnectHub.Infrastructure.Transports;

public class ExternalTokenService : IExternalTokenService
{
    public const string DataProtectionPurpose = "ConnectHub.ApiClientSecret";

    private readonly IHttpClientFactory _httpFactory;
    private readonly IMemoryCache _cache;
    private readonly IDataProtector _protector;
    private readonly ILogger<ExternalTokenService> _log;

    public ExternalTokenService(
        IHttpClientFactory httpFactory,
        IMemoryCache cache,
        IDataProtectionProvider protection,
        ILogger<ExternalTokenService> log)
    {
        _httpFactory = httpFactory;
        _cache = cache;
        _protector = protection.CreateProtector(DataProtectionPurpose);
        _log = log;
    }

    public async Task<string> GetAccessTokenAsync(string tokenUrl, ApiClient client, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(client.EncryptedClientSecret))
            throw new InvalidOperationException(
                $"ApiClient '{client.ClientId}' has no encrypted secret stored. Rotate its secret to populate it.");

        var cacheKey = $"ext-token::{tokenUrl}::{client.ClientId}";
        if (_cache.TryGetValue<string>(cacheKey, out var cached) && cached is not null)
            return cached;

        var plain = _protector.Unprotect(client.EncryptedClientSecret);
        var http = _httpFactory.CreateClient("broker");
        var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = client.ClientId,
            ["client_secret"] = plain,
            ["scope"] = client.AllowedScopes ?? ""
        });

        _log.LogInformation("Fetching external JWT from {TokenUrl} for client {ClientId}", tokenUrl, client.ClientId);
        using var resp = await http.PostAsync(tokenUrl, body, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Token endpoint {tokenUrl} returned {(int)resp.StatusCode}: {raw}");

        using var doc = JsonDocument.Parse(raw);
        if (!doc.RootElement.TryGetProperty("access_token", out var tokenEl))
            throw new InvalidOperationException($"Token endpoint {tokenUrl} did not return an access_token.");

        var token = tokenEl.GetString()!;
        // Cache until 60s before the declared expiry to account for clock skew
        // and in-flight requests. Fall back to 5 min if the IdP didn't say.
        var lifetimeSeconds = doc.RootElement.TryGetProperty("expires_in", out var exp)
            && exp.TryGetInt32(out var secs) ? Math.Max(secs - 60, 30) : 300;

        _cache.Set(cacheKey, token, TimeSpan.FromSeconds(lifetimeSeconds));
        return token;
    }
}
