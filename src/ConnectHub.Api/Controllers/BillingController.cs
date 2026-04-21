using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

[ApiController]
[Route("api/billing")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class BillingController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Returns the current billing picture: per-municipality totals + per-connection
    /// rows with tier, price, current-period transfer count and over-limit flag.
    /// SystemAdmin sees all tenants; MunicipalityAdmin sees only their own.
    /// </summary>
    [HttpGet("overview")]
    public async Task<BillingOverviewDto> Overview(CancellationToken ct) =>
        await mediator.Send(new GetBillingOverviewQuery(), ct);
}
