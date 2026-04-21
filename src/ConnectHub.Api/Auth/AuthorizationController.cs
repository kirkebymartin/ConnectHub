using System.Collections.Immutable;
using System.Security.Claims;
using ConnectHub.Database.Entities;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace ConnectHub.Api.Auth;

[ApiController]
public class AuthorizationController : ControllerBase
{
    private readonly SignInManager<AppUser> _signIn;
    private readonly UserManager<AppUser> _users;

    public AuthorizationController(SignInManager<AppUser> signIn, UserManager<AppUser> users)
    {
        _signIn = signIn;
        _users = users;
    }

    [HttpPost("~/connect/token")]
    [Produces("application/json")]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("OpenID request not found.");

        if (request.IsClientCredentialsGrantType())
        {
            var identity = new ClaimsIdentity(
                TokenValidationParameters.DefaultAuthenticationType,
                Claims.Name,
                Claims.Role);
            identity.SetClaim(Claims.Subject, request.ClientId!)
                    .SetClaim(Claims.Name, request.ClientId!)
                    .SetClaim(ConnectHubClaims.IsSystemAdmin, "true");
            identity.SetScopes(request.GetScopes());
            identity.SetResources("connecthub-api");
            identity.SetDestinations(GetDestinations);
            return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsPasswordGrantType())
        {
            var user = await _users.FindByNameAsync(request.Username!);
            if (user is null) return Denied("Invalid username or password.");

            if (!await _users.CheckPasswordAsync(user, request.Password!))
                return Denied("Invalid username or password.");

            if (await _users.IsLockedOutAsync(user))
                return Denied("The account is locked.");

            var identity = new ClaimsIdentity(
                TokenValidationParameters.DefaultAuthenticationType,
                Claims.Name,
                Claims.Role);

            identity.SetClaim(Claims.Subject, (await _users.GetUserIdAsync(user))!)
                    .SetClaim(Claims.Name, (await _users.GetUserNameAsync(user))!)
                    .SetClaim(Claims.Email, (await _users.GetEmailAsync(user))!)
                    .SetClaims(Claims.Role, (await _users.GetRolesAsync(user)).ToImmutableArray());

            if (user.MunicipalityId is { } mid)
                identity.SetClaim(ConnectHubClaims.MunicipalityId, mid.ToString());

            identity.SetScopes(request.GetScopes());
            identity.SetResources("connecthub-api");
            identity.SetDestinations(GetDestinations);
            return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType())
        {
            var info = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            if (info.Principal is null) return Denied("The token is no longer valid.");
            return SignIn(info.Principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return BadRequest(new { error = "unsupported_grant_type" });
    }

    private static ForbidResult Denied(string description) =>
        new(
            new[] { OpenIddictServerAspNetCoreDefaults.AuthenticationScheme },
            new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
            }));

    /// <summary>
    /// Decides which token each claim lands on. User identity / tenant claims go on
    /// both the access token and the id token; everything else is access-token-only.
    /// </summary>
    private static IEnumerable<string> GetDestinations(Claim claim) =>
        claim.Type switch
        {
            Claims.Name or Claims.Email or Claims.Role
                or ConnectHubClaims.MunicipalityId or ConnectHubClaims.IsSystemAdmin
                => new[] { Destinations.AccessToken, Destinations.IdentityToken },
            _ => new[] { Destinations.AccessToken }
        };
}
