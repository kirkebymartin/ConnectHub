using ConnectHub.Core.CQRS.Commands;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

/// <summary>
/// Manages human users (the ones who log in to the admin UI). Separate from
/// <see cref="ApiClientsController"/>, which manages PASETO client credentials
/// for applications. SystemAdmin can manage any user; MunicipalityAdmin can
/// manage users within their own tenant — but may not grant the SystemAdmin
/// role. Tenant + role enforcement lives in the command handlers.
/// </summary>
[ApiController]
[Route("api/users")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class UsersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<UserDto>> List(CancellationToken ct) =>
        await mediator.Send(new ListUsersQuery(), ct);

    [HttpPost]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin,MunicipalityAdmin")]
    public async Task<ActionResult<UserDto>> Create(CreateUserDto dto, CancellationToken ct)
    {
        var r = await mediator.Send(new CreateUserCommand(dto), ct);
        return r.Outcome switch
        {
            UserCommandOutcome.Ok => r.User!,
            UserCommandOutcome.Forbidden => Forbid(),
            UserCommandOutcome.InvalidMunicipality => BadRequest(new { error = "Unknown municipality" }),
            UserCommandOutcome.ValidationFailed => BadRequest(new { errors = r.Errors }),
            _ => StatusCode(500)
        };
    }

    [HttpPut("{id:guid}/roles")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin,MunicipalityAdmin")]
    public async Task<IActionResult> SetRoles(Guid id, UpdateUserRolesDto dto, CancellationToken ct)
    {
        var r = await mediator.Send(new SetUserRolesCommand(id, dto.Roles), ct);
        return r.Outcome switch
        {
            UserCommandOutcome.Ok => NoContent(),
            UserCommandOutcome.NotFound => NotFound(),
            UserCommandOutcome.Forbidden => Forbid(),
            _ => StatusCode(500)
        };
    }

    [HttpPost("{id:guid}/reset-password")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin,MunicipalityAdmin")]
    public async Task<IActionResult> ResetPassword(Guid id, ResetUserPasswordDto dto, CancellationToken ct)
    {
        var r = await mediator.Send(new ResetUserPasswordCommand(id, dto.NewPassword), ct);
        return r.Outcome switch
        {
            UserCommandOutcome.Ok => NoContent(),
            UserCommandOutcome.NotFound => NotFound(),
            UserCommandOutcome.Forbidden => Forbid(),
            UserCommandOutcome.ValidationFailed => BadRequest(new { errors = r.Errors }),
            _ => StatusCode(500)
        };
    }

    [HttpPost("{id:guid}/disable")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin,MunicipalityAdmin")]
    public async Task<IActionResult> Disable(Guid id, CancellationToken ct)
    {
        var r = await mediator.Send(new SetUserLockoutCommand(id, true), ct);
        return r.Outcome switch
        {
            UserCommandOutcome.Ok => NoContent(),
            UserCommandOutcome.NotFound => NotFound(),
            UserCommandOutcome.Forbidden => Forbid(),
            _ => StatusCode(500)
        };
    }

    [HttpPost("{id:guid}/enable")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin,MunicipalityAdmin")]
    public async Task<IActionResult> Enable(Guid id, CancellationToken ct)
    {
        var r = await mediator.Send(new SetUserLockoutCommand(id, false), ct);
        return r.Outcome switch
        {
            UserCommandOutcome.Ok => NoContent(),
            UserCommandOutcome.NotFound => NotFound(),
            UserCommandOutcome.Forbidden => Forbid(),
            _ => StatusCode(500)
        };
    }
}
