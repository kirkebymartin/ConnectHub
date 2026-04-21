using System.Security.Claims;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

/// <summary>
/// Returns the currently authenticated user, including their roles and
/// municipality binding. The SPA uses this right after login to decide which
/// nav items and routes to expose.
/// </summary>
[ApiController]
[Route("api/me")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class MeController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CurrentUserDto>> Get(CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var userId)) return Unauthorized();

        var me = await mediator.Send(new GetCurrentUserQuery(userId), ct);
        return me is null ? Unauthorized() : me;
    }
}
