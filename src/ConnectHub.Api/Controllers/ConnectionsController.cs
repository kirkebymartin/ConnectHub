using ConnectHub.Core.CQRS.Commands;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

[ApiController]
[Route("api/connections")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class ConnectionsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<ConnectionDto>> List(CancellationToken ct) =>
        await mediator.Send(new ListConnectionsQuery(), ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConnectionDto>> Get(Guid id, CancellationToken ct)
    {
        var c = await mediator.Send(new GetConnectionQuery(id), ct);
        return c is null ? NotFound() : c;
    }

    [HttpPost]
    public async Task<ActionResult<ConnectionDto>> Create(CreateConnectionDto dto, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateConnectionCommand(dto), ct);
        return ToActionResult(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ConnectionDto>> Update(Guid id, UpdateConnectionDto dto, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdateConnectionCommand(id, dto), ct);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) =>
        await mediator.Send(new ActivateConnectionCommand(id), ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await mediator.Send(new DeleteConnectionCommand(id), ct) ? NoContent() : NotFound();

    [HttpGet("{id:guid}/flows")]
    public async Task<IEnumerable<IntegrationFlowDto>> ListFlows(Guid id, CancellationToken ct) =>
        await mediator.Send(new ListIntegrationFlowsQuery(id), ct);

    [HttpPost("{id:guid}/flows")]
    public async Task<ActionResult<IntegrationFlowDto>> AddFlow(Guid id, CreateIntegrationFlowDto dto, CancellationToken ct)
    {
        if (dto.ConnectionId != id) return BadRequest();
        var created = await mediator.Send(new AddIntegrationFlowCommand(id, dto), ct);
        return created is null ? NotFound() : created;
    }

    [HttpPut("{id:guid}/flows/{flowId:guid}")]
    public async Task<ActionResult<IntegrationFlowDto>> UpdateFlow(Guid id, Guid flowId, UpdateIntegrationFlowDto dto, CancellationToken ct)
    {
        var updated = await mediator.Send(new UpdateIntegrationFlowCommand(id, flowId, dto), ct);
        return updated is null ? NotFound() : updated;
    }

    [HttpDelete("{id:guid}/flows/{flowId:guid}")]
    public async Task<IActionResult> DeleteFlow(Guid id, Guid flowId, CancellationToken ct) =>
        await mediator.Send(new DeleteIntegrationFlowCommand(id, flowId), ct) ? NoContent() : NotFound();

    [HttpGet("{id:guid}/transfers")]
    public async Task<IEnumerable<TransferLogDto>> ListTransfers(Guid id, CancellationToken ct) =>
        await mediator.Send(new ListTransferLogsQuery(id), ct);

    private ActionResult<ConnectionDto> ToActionResult(ConnectionCommandResult r) => r.Outcome switch
    {
        ConnectionCommandOutcome.Ok => r.Connection!,
        ConnectionCommandOutcome.NotFound => NotFound(),
        ConnectionCommandOutcome.Forbidden => Forbid(),
        ConnectionCommandOutcome.InvalidApiClient =>
            BadRequest(new { error = "API client must belong to the selected municipality." }),
        _ => StatusCode(500)
    };
}
