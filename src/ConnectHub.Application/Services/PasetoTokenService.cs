using System.Text.Json;
using ConnectHub.Database.Entities;
using Microsoft.Extensions.Options;
using Paseto;
using Paseto.Builder;

namespace ConnectHub.Application.Services;

public class PasetoOptions
{
    /// <summary>Hex-encoded 32-byte symmetric key for v4.local.</summary>
    public string SymmetricKeyHex { get; set; } = string.Empty;
    public string Issuer { get; set; } = "connecthub";
    public string Audience { get; set; } = "connecthub-api";
    public int DefaultLifetimeSeconds { get; set; } = 3600;
}

public class PasetoTokenService : IPasetoTokenService
{
    private readonly PasetoOptions _opt;
    private readonly byte[] _key;

    public PasetoTokenService(IOptions<PasetoOptions> opt)
    {
        _opt = opt.Value;
        if (string.IsNullOrWhiteSpace(_opt.SymmetricKeyHex))
            throw new InvalidOperationException("Paseto:SymmetricKeyHex must be configured (64 hex chars = 32 bytes).");
        _key = Convert.FromHexString(_opt.SymmetricKeyHex);
        if (_key.Length != 32)
            throw new InvalidOperationException("Paseto symmetric key must be 32 bytes (64 hex chars).");
    }

    public string Issue(ApiClient client, TimeSpan? lifetime = null) =>
        IssueForClientId(client.ClientId, client.MunicipalityId, client.ApplicationSystemId, lifetime);

    public string IssueForClientId(string clientId, Guid municipalityId, Guid? applicationSystemId, TimeSpan? lifetime = null)
    {
        var now = DateTime.UtcNow;
        var exp = now.Add(lifetime ?? TimeSpan.FromSeconds(_opt.DefaultLifetimeSeconds));

        var builder = new PasetoBuilder()
            .Use(ProtocolVersion.V4, Purpose.Local)
            .WithKey(_key, Encryption.SymmetricKey)
            .AddClaim("iss", _opt.Issuer)
            .AddClaim("aud", _opt.Audience)
            .AddClaim("sub", clientId)
            .AddClaim("iat", now.ToString("O"))
            .AddClaim("exp", exp.ToString("O"))
            .AddClaim("municipality_id", municipalityId.ToString());

        if (applicationSystemId.HasValue)
            builder.AddClaim("system_id", applicationSystemId.Value.ToString());

        return builder.Encode();
    }

    public PasetoClaims? Validate(string token)
    {
        try
        {
            var result = new PasetoBuilder()
                .Use(ProtocolVersion.V4, Purpose.Local)
                .WithKey(_key, Encryption.SymmetricKey)
                .Decode(token);

            if (!result.IsValid || string.IsNullOrWhiteSpace(result.Paseto.RawPayload))
                return null;

            using var doc = JsonDocument.Parse(result.Paseto.RawPayload);
            var root = doc.RootElement;

            var iss = root.TryGetProperty("iss", out var issEl) ? issEl.GetString() : null;
            if (!string.Equals(iss, _opt.Issuer, StringComparison.Ordinal)) return null;

            var sub = root.GetProperty("sub").GetString() ?? string.Empty;
            var exp = DateTimeOffset.Parse(root.GetProperty("exp").GetString()!);
            if (exp < DateTimeOffset.UtcNow) return null;
            var iat = DateTimeOffset.Parse(root.GetProperty("iat").GetString()!);

            var munId = Guid.Parse(root.GetProperty("municipality_id").GetString()!);
            Guid? sysId = root.TryGetProperty("system_id", out var s) ? Guid.Parse(s.GetString()!) : null;
            var scopes = root.TryGetProperty("scopes", out var sc) && sc.ValueKind == JsonValueKind.String
                ? sc.GetString()!.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                : Array.Empty<string>();

            return new PasetoClaims(sub, munId, sysId, scopes, iat, exp);
        }
        catch
        {
            return null;
        }
    }
}
