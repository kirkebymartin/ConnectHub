using ConnectHub.Database;
using ConnectHub.Core.Dtos;
using ConnectHub.Application.Services;
using ConnectHub.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Api.Controllers;

/// <summary>
/// PASETO issuance + introspection. This is the endpoint every registered system
/// (source or target) hits with its client_id + client_secret to obtain a bearer token.
/// Accepts both form-encoded (RFC 6749) and JSON bodies.
/// </summary>
[ApiController]
[Route("auth")]
public class TokenController : ControllerBase
{
    private readonly IConnectHubContext _db;
    private readonly IPasetoTokenService _paseto;
    private readonly IPasswordHasher<ApiClient> _hasher;

    public TokenController(IConnectHubContext db, IPasetoTokenService paseto, IPasswordHasher<ApiClient> hasher)
    {
        _db = db; _paseto = paseto; _hasher = hasher;
    }

    [HttpPost("token")]
    [Consumes("application/x-www-form-urlencoded", "application/json")]
    public async Task<IActionResult> Token(CancellationToken ct)
    {
        var (grantType, clientId, clientSecret, scope) = await ReadRequestAsync();

        if (!string.Equals(grantType, "client_credentials", StringComparison.Ordinal))
            return BadRequest(new { error = "unsupported_grant_type" });

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            return BadRequest(new { error = "invalid_request" });

        // Query ignoring the tenant filter — token issuance happens pre-authentication.
        var client = await _db.ApiClients
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.ClientId == clientId && c.IsActive, ct);

        if (client is null)
            return Unauthorized(new { error = "invalid_client" });

        var verify = _hasher.VerifyHashedPassword(client, client.ClientSecretHash, clientSecret);
        if (verify == PasswordVerificationResult.Failed)
            return Unauthorized(new { error = "invalid_client" });

        var token = _paseto.Issue(client);
        client.LastUsedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new TokenResponseDto(
            AccessToken: token,
            TokenType: "Bearer",
            ExpiresIn: 3600,
            Scope: scope ?? client.AllowedScopes ?? ""));
    }

    /// <summary>
    /// OAuth2-style introspection. Targets (or anyone holding a PASETO we issued)
    /// can call this with a token to see whether it's still valid.
    /// </summary>
    [HttpPost("introspect")]
    [Consumes("application/x-www-form-urlencoded", "application/json")]
    public async Task<ActionResult<IntrospectionResponseDto>> Introspect(CancellationToken ct)
    {
        var token = Request.HasFormContentType
            ? Request.Form["token"].ToString()
            : (await Request.ReadFromJsonAsync<Dictionary<string, string>>(cancellationToken: ct))?
                .GetValueOrDefault("token") ?? string.Empty;

        if (string.IsNullOrWhiteSpace(token))
            return Ok(new IntrospectionResponseDto(false));

        var claims = _paseto.Validate(token);
        if (claims is null) return Ok(new IntrospectionResponseDto(false));

        return Ok(new IntrospectionResponseDto(
            Active: true,
            Sub: claims.ClientId,
            MunicipalityId: claims.MunicipalityId.ToString(),
            SystemId: claims.ApplicationSystemId?.ToString(),
            Scopes: claims.Scopes,
            Iat: claims.IssuedAt.ToUnixTimeSeconds(),
            Exp: claims.ExpiresAt.ToUnixTimeSeconds()));
    }

    private async Task<(string? grant, string? id, string? secret, string? scope)> ReadRequestAsync()
    {
        if (Request.HasFormContentType)
        {
            var f = await Request.ReadFormAsync();
            return (f["grant_type"], f["client_id"], f["client_secret"], f["scope"]);
        }

        var dto = await Request.ReadFromJsonAsync<TokenRequestDto>();
        return (dto?.GrantType, dto?.ClientId, dto?.ClientSecret, dto?.Scope);
    }
}
