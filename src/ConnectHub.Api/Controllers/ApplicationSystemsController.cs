using ConnectHub.Core.CQRS.Commands;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

[ApiController]
[Route("api/application-systems")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class ApplicationSystemsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<ApplicationSystemDto>> List(CancellationToken ct) =>
        await mediator.Send(new ListApplicationSystemsQuery(), ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApplicationSystemDto>> Get(Guid id, CancellationToken ct)
    {
        var a = await mediator.Send(new GetApplicationSystemQuery(id), ct);
        return a is null ? NotFound() : a;
    }

    [HttpPost]
    public async Task<ActionResult<ApplicationSystemDto>> Create(CreateApplicationSystemDto dto, CancellationToken ct)
    {
        var created = await mediator.Send(new CreateApplicationSystemCommand(dto), ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApplicationSystemDto>> Update(Guid id, UpdateApplicationSystemDto dto, CancellationToken ct)
    {
        var updated = await mediator.Send(new UpdateApplicationSystemCommand(id, dto), ct);
        return updated is null ? NotFound() : updated;
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new DeleteApplicationSystemCommand(id), ct);
        return result switch
        {
            DeleteApplicationSystemResult.Deleted => NoContent(),
            DeleteApplicationSystemResult.NotFound => NotFound(),
            DeleteApplicationSystemResult.BuiltIn => Problem("Built-in application systems cannot be deleted.", statusCode: 409),
            DeleteApplicationSystemResult.InUse => Problem("This application system is used by at least one connection.", statusCode: 409),
            _ => StatusCode(500)
        };
    }
}
