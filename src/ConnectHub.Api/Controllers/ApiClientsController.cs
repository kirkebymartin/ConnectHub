using ConnectHub.Core.CQRS.Commands;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

/// <summary>
/// Manages PASETO client credentials. Admins (via the SPA, OpenIddict-authenticated)
/// create an ApiClient; the secret is returned ONCE and hashed + encrypted on the server.
/// </summary>
[ApiController]
[Route("api/api-clients")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class ApiClientsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<ApiClientDto>> List([FromQuery] Guid? municipalityId, CancellationToken ct) =>
        await mediator.Send(new ListApiClientsQuery(municipalityId), ct);

    [HttpPost]
    public async Task<ActionResult<ApiClientSecretResponseDto>> Create(CreateApiClientDto dto, CancellationToken ct) =>
        await mediator.Send(new CreateApiClientCommand(dto), ct);

    [HttpPost("{id:guid}/rotate-secret")]
    public async Task<ActionResult<ApiClientSecretResponseDto>> RotateSecret(Guid id, CancellationToken ct)
    {
        var r = await mediator.Send(new RotateApiClientSecretCommand(id), ct);
        return r is null ? NotFound() : r;
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiClientDto>> Update(Guid id, UpdateApiClientDto dto, CancellationToken ct)
    {
        var r = await mediator.Send(new UpdateApiClientCommand(id, dto), ct);
        return r is null ? NotFound() : r;
    }

    [HttpPost("{id:guid}/disable")]
    public async Task<IActionResult> Disable(Guid id, CancellationToken ct) =>
        await mediator.Send(new SetApiClientActiveCommand(id, false), ct) ? NoContent() : NotFound();

    [HttpPost("{id:guid}/enable")]
    public async Task<IActionResult> Enable(Guid id, CancellationToken ct) =>
        await mediator.Send(new SetApiClientActiveCommand(id, true), ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await mediator.Send(new DeleteApiClientCommand(id), ct) ? NoContent() : NotFound();
}
