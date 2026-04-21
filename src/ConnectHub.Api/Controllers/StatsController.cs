using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ConnectHub.Api.Controllers;

[ApiController]
[Route("api/stats")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class StatsController(IMediator mediator) : ControllerBase
{
    [HttpGet("top-connections")]
    public async Task<TopConnectionsStatsDto> TopConnections([FromQuery] int days = 30, CancellationToken ct = default) =>
        await mediator.Send(new GetTopConnectionsStatsQuery(days), ct);
}
