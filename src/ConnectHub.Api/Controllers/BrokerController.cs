using System.Security.Claims;
using ConnectHub.Api.Auth;
using ConnectHub.Application.Transports;
using ConnectHub.Core.CQRS.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConnectHub.Api.Controllers;

/// <summary>
/// Public entry point for source systems. Any request matching
/// <c>/api/broker/{connectionId}/{**path}</c> is authenticated via PASETO; the
/// controller reads claims + the HTTP body into a <see cref="TransportRequest"/>
/// and dispatches a <see cref="ForwardBrokerRequestCommand"/>. All DB access and
/// validation live in the handler.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = PasetoAuthDefaults.Scheme)]
[Route("api/broker")]
public class BrokerController(IMediator mediator) : ControllerBase
{
    [HttpGet("{connectionId:guid}/{**path}")]
    [HttpPost("{connectionId:guid}/{**path}")]
    [HttpPut("{connectionId:guid}/{**path}")]
    [HttpPatch("{connectionId:guid}/{**path}")]
    [HttpDelete("{connectionId:guid}/{**path}")]
    public async Task<IActionResult> Forward(Guid connectionId, string? path, CancellationToken ct)
    {
        var munClaim = User.FindFirstValue(ConnectHubClaims.MunicipalityId);
        if (!Guid.TryParse(munClaim, out var municipalityId))
            return Forbid();

        var callerSub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(ClaimTypes.Name);
        Guid? callerSystemId = Guid.TryParse(User.FindFirstValue("chub:system_id"), out var sys) ? sys : null;

        string? body = null;
        if (Request.ContentLength is > 0)
        {
            using var reader = new StreamReader(Request.Body);
            body = await reader.ReadToEndAsync(ct);
        }

        var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString());
        var transport = new TransportRequest(
            Request.Method,
            "/" + (path ?? string.Empty),
            headers,
            body,
            Request.ContentType);

        var result = await mediator.Send(
            new ForwardBrokerRequestCommand(connectionId, municipalityId, callerSub, callerSystemId, transport),
            ct);

        return result.Outcome switch
        {
            ForwardBrokerOutcome.NotFound => NotFound(),
            ForwardBrokerOutcome.Forbidden => Forbid(),
            ForwardBrokerOutcome.Conflict => Problem(result.ErrorMessage, statusCode: 409),
            ForwardBrokerOutcome.Ok => ReturnContent(result),
            _ => StatusCode(500)
        };
    }

    private IActionResult ReturnContent(ForwardBrokerResult r)
    {
        if (r.CorrelationId is not null) Response.Headers["X-Correlation-Id"] = r.CorrelationId;
        return new ContentResult
        {
            Content = r.Body,
            ContentType = r.ContentType ?? "application/json",
            StatusCode = r.StatusCode
        };
    }
}
