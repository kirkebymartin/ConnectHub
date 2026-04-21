using ConnectHub.Application.Services;
using ConnectHub.Application.Transports;
using ConnectHub.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Commands;

public enum ForwardBrokerOutcome { Ok, NotFound, Forbidden, Conflict }

public sealed record ForwardBrokerResult(
    ForwardBrokerOutcome Outcome,
    int StatusCode = 0,
    string? Body = null,
    string? ContentType = null,
    string? CorrelationId = null,
    string? ErrorMessage = null);

/// <summary>
/// Validates the caller against the configured connection (municipality match +
/// source ApiClient / system_id match) and forwards the request via the broker
/// engine. Claims are passed in from the controller rather than resolved here so
/// the handler stays independent of ASP.NET Core.
/// </summary>
public sealed record ForwardBrokerRequestCommand(
    Guid ConnectionId,
    Guid MunicipalityId,
    string? CallerSub,
    Guid? CallerSystemId,
    TransportRequest Request) : IRequest<ForwardBrokerResult>;

public sealed class ForwardBrokerRequestHandler(IConnectHubContext db, IBrokerEngine engine)
    : IRequestHandler<ForwardBrokerRequestCommand, ForwardBrokerResult>
{
    public async Task<ForwardBrokerResult> Handle(ForwardBrokerRequestCommand request, CancellationToken ct)
    {
        // Load with the source ApiClient so we can validate its ClientId, and ignore
        // the tenant filter because the caller is authenticated via PASETO, not via
        // the admin tenant context that drives the global query filter.
        var connection = await db.Connections
            .IgnoreQueryFilters()
            .Include(c => c.SourceApiClient)
            .FirstOrDefaultAsync(c => c.Id == request.ConnectionId, ct);

        if (connection is null)
            return new ForwardBrokerResult(ForwardBrokerOutcome.NotFound);
        if (connection.MunicipalityId != request.MunicipalityId)
            return new ForwardBrokerResult(ForwardBrokerOutcome.Forbidden);

        if (connection.SourceApiClientId is not null)
        {
            // A specific client is pinned: PASETO subject must match exactly.
            if (!string.Equals(request.CallerSub, connection.SourceApiClient?.ClientId, StringComparison.Ordinal))
                return new ForwardBrokerResult(ForwardBrokerOutcome.Forbidden);
        }
        else if (request.CallerSystemId is { } callerSys
                 && callerSys != connection.SourceApplicationSystemId)
        {
            // Looser fallback: if the caller carries a system_id claim, it must
            // at least match the connection's source application system.
            return new ForwardBrokerResult(ForwardBrokerOutcome.Forbidden);
        }

        try
        {
            var result = await engine.ForwardAsync(request.MunicipalityId, request.ConnectionId, request.Request, ct);
            return new ForwardBrokerResult(
                ForwardBrokerOutcome.Ok,
                result.StatusCode,
                result.Body,
                result.ContentType,
                result.CorrelationId);
        }
        catch (KeyNotFoundException)
        {
            return new ForwardBrokerResult(ForwardBrokerOutcome.NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return new ForwardBrokerResult(ForwardBrokerOutcome.Conflict, ErrorMessage: ex.Message);
        }
    }
}
