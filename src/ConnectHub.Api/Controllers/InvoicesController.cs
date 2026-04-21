using ConnectHub.Core.CQRS.Commands;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

[ApiController]
[Route("api/invoices")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class InvoicesController(IMediator mediator) : ControllerBase
{
    /// <summary>List invoices. Tenant query filter restricts MunicipalityAdmin to their own.</summary>
    [HttpGet]
    public async Task<IEnumerable<InvoiceSummaryDto>> List(
        [FromQuery] Guid? municipalityId, CancellationToken ct) =>
        await mediator.Send(new ListInvoicesQuery(municipalityId), ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceDto>> Get(Guid id, CancellationToken ct)
    {
        var i = await mediator.Send(new GetInvoiceQuery(id), ct);
        return i is null ? NotFound() : i;
    }

    [HttpPost("generate")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin")]
    public async Task<ActionResult<InvoiceDto>> Generate(GenerateInvoiceDto dto, CancellationToken ct)
    {
        var r = await mediator.Send(new GenerateInvoiceCommand(dto), ct);
        return Map(r);
    }

    [HttpPost("{id:guid}/send")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin")]
    public async Task<ActionResult<InvoiceDto>> Send(Guid id, CancellationToken ct) =>
        Map(await mediator.Send(new SendInvoiceCommand(id), ct));

    [HttpPost("{id:guid}/mark-paid")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin")]
    public async Task<ActionResult<InvoiceDto>> MarkPaid(Guid id, CancellationToken ct) =>
        Map(await mediator.Send(new MarkInvoicePaidCommand(id), ct));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "SystemAdmin")]
    public async Task<ActionResult<InvoiceDto>> Cancel(Guid id, CancellationToken ct) =>
        Map(await mediator.Send(new CancelInvoiceCommand(id), ct));

    private ActionResult<InvoiceDto> Map(InvoiceCommandResult r) => r.Outcome switch
    {
        InvoiceCommandOutcome.Ok => r.Invoice!,
        InvoiceCommandOutcome.NotFound => NotFound(),
        InvoiceCommandOutcome.MunicipalityNotFound => NotFound(new { error = "Unknown municipality" }),
        InvoiceCommandOutcome.NoBillableConnections => Problem(
            "No connections with the selected billing period found for this municipality.", statusCode: 400),
        InvoiceCommandOutcome.NoPaymentMethod => Problem(
            "Municipality has no payment method registered.", statusCode: 400),
        InvoiceCommandOutcome.AlreadySent => Problem("Invoice has already been sent.", statusCode: 409),
        InvoiceCommandOutcome.InvalidState => Problem("Invoice is not in a state that allows this action.", statusCode: 409),
        _ => StatusCode(500)
    };
}
