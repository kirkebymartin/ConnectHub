using ConnectHub.Core.CQRS.Commands;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

/// <summary>
/// Municipality-scoped payment method management. Each municipality has one
/// active method; MunicipalityAdmin may manage their own, SystemAdmin any.
/// </summary>
[ApiController]
[Route("api/municipalities/{municipalityId:guid}/payment-method")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class PaymentMethodsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaymentMethodDto>> Get(Guid municipalityId, CancellationToken ct)
    {
        var pm = await mediator.Send(new GetPaymentMethodQuery(municipalityId), ct);
        return pm is null ? NotFound() : pm;
    }

    [HttpPut]
    public async Task<ActionResult<PaymentMethodDto>> Upsert(
        Guid municipalityId, UpsertPaymentMethodDto dto, CancellationToken ct)
    {
        var r = await mediator.Send(new UpsertPaymentMethodCommand(municipalityId, dto), ct);
        return r.Outcome switch
        {
            PaymentMethodCommandOutcome.Ok => r.PaymentMethod!,
            PaymentMethodCommandOutcome.Forbidden => Forbid(),
            PaymentMethodCommandOutcome.MunicipalityNotFound => NotFound(),
            _ => StatusCode(500)
        };
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(Guid municipalityId, CancellationToken ct) =>
        await mediator.Send(new DeletePaymentMethodCommand(municipalityId), ct) ? NoContent() : NotFound();
}
