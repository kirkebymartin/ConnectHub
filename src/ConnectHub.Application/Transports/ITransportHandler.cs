using ConnectHub.Database.Entities;
using ConnectHub.Database.Enums;

namespace ConnectHub.Application.Transports;

public record TransportRequest(
    string Method,
    string Path,
    IDictionary<string, string> Headers,
    string? Body,
    string? ContentType);

public record TransportResponse(
    int StatusCode,
    string? Body,
    string? ContentType,
    IDictionary<string, string>? Headers = null);

/// <summary>
/// Forwards a broker request to an external target system using the transport
/// type configured on the connection (REST/JSON, webhook send).
/// </summary>
public interface ITransportHandler
{
    TransportType Transport { get; }
    Task<TransportResponse> SendAsync(Connection connection, IntegrationFlow? flow, TransportRequest request, CancellationToken ct);
}
