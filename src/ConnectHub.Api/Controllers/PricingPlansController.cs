using ConnectHub.Core.CQRS.Commands;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

/// <summary>
/// Maintenance of the global pricing catalog. Only SystemAdmin may mutate;
/// MunicipalityAdmin users can read the active plans so the Connection form's
/// plan selector has something to render.
/// </summary>
[ApiController]
[Route("api/pricing-plans")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class PricingPlansController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<PricingPlanDto>> List([FromQuery] bool includeInactive = false, CancellationToken ct = default) =>
        await mediator.Send(new ListPricingPlansQuery(includeInactive), ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PricingPlanDto>> Get(Guid id, CancellationToken ct)
    {
        var p = await mediator.Send(new GetPricingPlanQuery(id), ct);
        return p is null ? NotFound() : p;
    }

    [HttpPost]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin")]
    public async Task<ActionResult<PricingPlanDto>> Create(CreatePricingPlanDto dto, CancellationToken ct)
    {
        var created = await mediator.Send(new CreatePricingPlanCommand(dto), ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin")]
    public async Task<ActionResult<PricingPlanDto>> Update(Guid id, UpdatePricingPlanDto dto, CancellationToken ct)
    {
        var updated = await mediator.Send(new UpdatePricingPlanCommand(id, dto), ct);
        return updated is null ? NotFound() : updated;
    }

    [HttpDelete("{id:guid}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new DeletePricingPlanCommand(id), ct);
        return result switch
        {
            DeletePricingPlanResult.Deleted => NoContent(),
            DeletePricingPlanResult.NotFound => NotFound(),
            DeletePricingPlanResult.InUse => Problem("Plan is in use by at least one connection.", statusCode: 409),
            _ => StatusCode(500)
        };
    }
}
