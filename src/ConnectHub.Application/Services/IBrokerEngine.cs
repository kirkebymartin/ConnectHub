using ConnectHub.Application.Transports;

namespace ConnectHub.Application.Services;

public record BrokerResult(int StatusCode, string? Body, string? ContentType, string CorrelationId);

public interface IBrokerEngine
{
    /// <summary>
    /// Locates the connection + matching flow for (municipality, connectionId, path, method),
    /// applies the configured transform, forwards via the target transport, and logs the outcome.
    /// </summary>
    Task<BrokerResult> ForwardAsync(
        Guid municipalityId,
        Guid connectionId,
        TransportRequest request,
        CancellationToken ct);
}
