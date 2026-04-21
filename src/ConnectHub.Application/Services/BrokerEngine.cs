using System.Diagnostics;
using ConnectHub.Database;
using ConnectHub.Application.Transports;
using ConnectHub.Database.Entities;
using ConnectHub.Database.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ConnectHub.Application.Services;

public class BrokerEngine : IBrokerEngine
{
    private readonly IConnectHubContext _db;
    private readonly ITransportHandlerRegistry _transports;
    private readonly ILogger<BrokerEngine> _log;

    public BrokerEngine(IConnectHubContext db, ITransportHandlerRegistry transports, ILogger<BrokerEngine> log)
    {
        _db = db;
        _transports = transports;
        _log = log;
    }

    public async Task<BrokerResult> ForwardAsync(
        Guid municipalityId,
        Guid connectionId,
        TransportRequest request,
        CancellationToken ct)
    {
        var connection = await _db.Connections
            .Include(c => c.TargetApplicationSystem)
            .Include(c => c.TargetApiClient)
            .Include(c => c.Flows)
            .ThenInclude(f => f.TargetEndpointDefinition)
            .FirstOrDefaultAsync(c => c.Id == connectionId && c.MunicipalityId == municipalityId, ct)
            ?? throw new KeyNotFoundException($"Connection {connectionId} not found for municipality {municipalityId}.");

        if (connection.Status != ConnectionStatus.Active)
            throw new InvalidOperationException($"Connection '{connection.Name}' is not active (status: {connection.Status}).");

        var flow = MatchFlow(connection, request);
        var transformedBody = flow?.TransformJson is { Length: > 0 }
            ? JsonTransformer.Apply(request.Body, flow.TransformJson)
            : request.Body;

        var outbound = request with { Body = transformedBody };
        var correlationId = Guid.NewGuid().ToString("N");
        var sw = Stopwatch.StartNew();

        var log = new TransferLog
        {
            MunicipalityId = municipalityId,
            ConnectionId = connection.Id,
            IntegrationFlowId = flow?.Id,
            Direction = TransferDirection.Outbound,
            Status = TransferStatus.Pending,
            SourcePath = request.Path,
            TargetPath = flow?.TargetPath ?? request.Path,
            RequestPreview = Preview(outbound.Body),
            CorrelationId = correlationId
        };
        _db.TransferLogs.Add(log);
        await _db.SaveChangesAsync(ct);

        try
        {
            var handler = _transports.Resolve(connection.TargetTransport);
            var resp = await handler.SendAsync(connection, flow, outbound, ct);
            sw.Stop();

            log.Status = resp.StatusCode is >= 200 and < 300 ? TransferStatus.Success : TransferStatus.Failed;
            log.HttpStatusCode = resp.StatusCode;
            log.ResponsePreview = Preview(resp.Body);
            log.DurationMs = sw.ElapsedMilliseconds;
            await _db.SaveChangesAsync(ct);

            return new BrokerResult(resp.StatusCode, resp.Body, resp.ContentType, correlationId);
        }
        catch (Exception ex)
        {
            sw.Stop();
            log.Status = TransferStatus.Failed;
            log.ErrorMessage = ex.Message;
            log.DurationMs = sw.ElapsedMilliseconds;
            await _db.SaveChangesAsync(ct);
            _log.LogError(ex, "Broker forward failed for connection {ConnectionId} ({CorrelationId})", connectionId, correlationId);
            throw;
        }
    }

    private static IntegrationFlow? MatchFlow(Connection connection, TransportRequest request)
    {
        // First exact match on method + path, then path-only, then first enabled flow.
        return connection.Flows.FirstOrDefault(f =>
                f.IsEnabled &&
                string.Equals(f.SourceMethod, request.Method, StringComparison.OrdinalIgnoreCase) &&
                PathMatches(f.SourcePath, request.Path))
            ?? connection.Flows.FirstOrDefault(f => f.IsEnabled && PathMatches(f.SourcePath, request.Path))
            ?? connection.Flows.FirstOrDefault(f => f.IsEnabled);
    }

    private static bool PathMatches(string pattern, string actual)
    {
        if (string.IsNullOrWhiteSpace(pattern)) return true;
        pattern = pattern.TrimStart('/');
        actual = actual.TrimStart('/');
        if (pattern.EndsWith("/*"))
            return actual.StartsWith(pattern[..^2], StringComparison.OrdinalIgnoreCase);
        return string.Equals(pattern, actual, StringComparison.OrdinalIgnoreCase);
    }

    private static string? Preview(string? body, int max = 2000)
    {
        if (string.IsNullOrEmpty(body)) return null;
        return body.Length <= max ? body : body[..max] + "…";
    }
}
