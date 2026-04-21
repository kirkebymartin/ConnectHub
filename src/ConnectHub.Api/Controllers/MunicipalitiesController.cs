using ConnectHub.Core.CQRS.Commands;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

[ApiController]
[Route("api/municipalities")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class MunicipalitiesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<MunicipalityDto>> List(CancellationToken ct) =>
        await mediator.Send(new ListMunicipalitiesQuery(), ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MunicipalityDto>> Get(Guid id, CancellationToken ct)
    {
        var m = await mediator.Send(new GetMunicipalityQuery(id), ct);
        return m is null ? NotFound() : m;
    }

    [HttpPost]
    public async Task<ActionResult<MunicipalityDto>> Create(CreateMunicipalityDto dto, CancellationToken ct)
    {
        var created = await mediator.Send(new CreateMunicipalityCommand(dto), ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }
}
