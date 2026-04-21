using System.Security.Claims;
using System.Text.Encodings.Web;
using ConnectHub.Application.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ConnectHub.Api.Auth;

public static class PasetoAuthDefaults
{
    public const string Scheme = "Paseto";
}

public class PasetoAuthenticationOptions : AuthenticationSchemeOptions { }

/// <summary>
/// Validates <c>Authorization: Bearer v4.local.xxx</c> headers using <see cref="IPasetoTokenService"/>
/// and produces a ClaimsPrincipal whose subject is the client_id. Used to gate the broker
/// endpoint — the admin SPA still uses OpenIddict (a separate scheme).
/// </summary>
public class PasetoAuthenticationHandler : AuthenticationHandler<PasetoAuthenticationOptions>
{
    private readonly IPasetoTokenService _paseto;

    public PasetoAuthenticationHandler(
        IOptionsMonitor<PasetoAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IPasetoTokenService paseto)
        : base(options, logger, encoder)
    {
        _paseto = paseto;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            return Task.FromResult(AuthenticateResult.NoResult());

        var value = authHeader.ToString();
        if (string.IsNullOrEmpty(value) || !value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var token = value["Bearer ".Length..].Trim();
        if (!token.StartsWith("v4.local.", StringComparison.Ordinal))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = _paseto.Validate(token);
        if (claims is null)
            return Task.FromResult(AuthenticateResult.Fail("Invalid or expired PASETO."));

        var identity = new ClaimsIdentity(PasetoAuthDefaults.Scheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, claims.ClientId));
        identity.AddClaim(new Claim(ClaimTypes.Name, claims.ClientId));
        identity.AddClaim(new Claim(ConnectHubClaims.MunicipalityId, claims.MunicipalityId.ToString()));
        if (claims.ApplicationSystemId is { } sid)
            identity.AddClaim(new Claim("chub:system_id", sid.ToString()));
        foreach (var scope in claims.Scopes)
            identity.AddClaim(new Claim("scope", scope));

        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(principal, PasetoAuthDefaults.Scheme)));
    }
}
