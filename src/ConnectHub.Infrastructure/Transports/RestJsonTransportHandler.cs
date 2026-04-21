using System.Net.Http.Headers;
using System.Text;
using ConnectHub.Application.Services;
using ConnectHub.Application.Transports;
using ConnectHub.Database.Entities;
using ConnectHub.Database.Enums;
using Microsoft.Extensions.Logging;

namespace ConnectHub.Infrastructure.Transports;

/// <summary>
/// Forwards a request as REST/JSON. Shared by the <see cref="TransportType.RestJson"/>
/// and <see cref="TransportType.WebhookSend"/> transports — both resolve to HTTP POST/PUT/GET
/// with a JSON body; the distinction is semantic (sync integration vs. fire-and-forward).
/// Auth is always PASETO: a fresh token is minted for the target's registered
/// <see cref="ApiClient"/> and attached as a Bearer header.
/// </summary>
public class RestJsonTransportHandler : ITransportHandler
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IPasetoTokenService _paseto;
    private readonly IExternalTokenService _externalTokens;
    private readonly ILogger<RestJsonTransportHandler> _log;

    public RestJsonTransportHandler(
        IHttpClientFactory httpFactory,
        IPasetoTokenService paseto,
        IExternalTokenService externalTokens,
        ILogger<RestJsonTransportHandler> log)
    {
        _httpFactory = httpFactory;
        _paseto = paseto;
        _externalTokens = externalTokens;
        _log = log;
    }

    public virtual TransportType Transport => TransportType.RestJson;

    public async Task<TransportResponse> SendAsync(Connection connection, IntegrationFlow? flow, TransportRequest request, CancellationToken ct)
    {
        var client = _httpFactory.CreateClient("broker");
        var baseUrl = (connection.TargetBaseUrl ?? connection.TargetApplicationSystem.DefaultBaseUrl ?? "").TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new InvalidOperationException($"Connection '{connection.Name}' has no target base URL.");

        var path = (flow?.TargetPath ?? request.Path).TrimStart('/');
        var url = $"{baseUrl}/{path}";
        var method = new HttpMethod(flow?.TargetMethod ?? request.Method);
        using var req = new HttpRequestMessage(method, url);

        if (!string.IsNullOrEmpty(request.Body) && method != HttpMethod.Get && method != HttpMethod.Delete)
            req.Content = new StringContent(request.Body, Encoding.UTF8, request.ContentType ?? "application/json");

        foreach (var (k, v) in request.Headers)
        {
            if (k.StartsWith("Authorization", StringComparison.OrdinalIgnoreCase)) continue;
            if (k.StartsWith("Host", StringComparison.OrdinalIgnoreCase)) continue;
            req.Headers.TryAddWithoutValidation(k, v);
        }

        await ApplyAuthAsync(req, connection, ct);

        _log.LogInformation("Broker → {Method} {Url}", method, url);
        using var resp = await client.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        return new TransportResponse(
            (int)resp.StatusCode,
            body,
            resp.Content.Headers.ContentType?.ToString() ?? "application/json");
    }

    /// <summary>
    /// Picks the outbound auth strategy based on the connection config:
    /// <list type="bullet">
    ///   <item>If <c>TargetTokenUrl</c> is set, POST client_credentials to that URL,
    ///         cache the resulting JWT, and attach it as Bearer.</item>
    ///   <item>Otherwise mint a fresh PASETO with the TargetApiClient's client_id as subject.</item>
    ///   <item>If neither is configured, forward with no authorization header.</item>
    /// </list>
    /// </summary>
    private async Task ApplyAuthAsync(HttpRequestMessage req, Connection conn, CancellationToken ct)
    {
        if (conn.TargetApiClient is null)
        {
            _log.LogWarning("Connection {ConnectionId} has no TargetApiClient — forwarding without auth.", conn.Id);
            return;
        }

        string token;
        if (!string.IsNullOrWhiteSpace(conn.TargetTokenUrl))
        {
            token = await _externalTokens.GetAccessTokenAsync(conn.TargetTokenUrl, conn.TargetApiClient, ct);
        }
        else
        {
            token = _paseto.IssueForClientId(
                conn.TargetApiClient.ClientId,
                conn.MunicipalityId,
                conn.TargetApplicationSystemId);
        }

        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}

public class WebhookSendTransportHandler : RestJsonTransportHandler
{
    public WebhookSendTransportHandler(IHttpClientFactory f, IPasetoTokenService p, IExternalTokenService e, ILogger<RestJsonTransportHandler> l)
        : base(f, p, e, l) { }
    public override TransportType Transport => TransportType.WebhookSend;
}
