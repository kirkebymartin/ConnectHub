using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using ConnectHub.Database.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record ListConnectionsQuery : IRequest<IReadOnlyList<ConnectionDto>>;

public sealed class ListConnectionsHandler(IConnectHubContext db)
    : IRequestHandler<ListConnectionsQuery, IReadOnlyList<ConnectionDto>>
{
    public async Task<IReadOnlyList<ConnectionDto>> Handle(ListConnectionsQuery request, CancellationToken ct)
    {
        var rows = await db.Connections
            .Include(c => c.SourceApplicationSystem)
            .Include(c => c.TargetApplicationSystem)
            .Include(c => c.SourceApiClient)
            .Include(c => c.TargetApiClient)
            .Include(c => c.PricingPlan)
            .Include(c => c.Flows)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);
        return rows.Select(ConnectionMapper.Map).ToList();
    }
}

public sealed record GetConnectionQuery(Guid Id) : IRequest<ConnectionDto?>;

public sealed class GetConnectionHandler(IConnectHubContext db)
    : IRequestHandler<GetConnectionQuery, ConnectionDto?>
{
    public async Task<ConnectionDto?> Handle(GetConnectionQuery request, CancellationToken ct)
    {
        var c = await db.Connections
            .Include(x => x.SourceApplicationSystem)
            .Include(x => x.TargetApplicationSystem)
            .Include(x => x.SourceApiClient)
            .Include(x => x.TargetApiClient)
            .Include(x => x.PricingPlan)
            .Include(x => x.Flows)
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        return c is null ? null : ConnectionMapper.Map(c);
    }
}

public sealed record ListIntegrationFlowsQuery(Guid ConnectionId) : IRequest<IReadOnlyList<IntegrationFlowDto>>;

public sealed class ListIntegrationFlowsHandler(IConnectHubContext db)
    : IRequestHandler<ListIntegrationFlowsQuery, IReadOnlyList<IntegrationFlowDto>>
{
    public async Task<IReadOnlyList<IntegrationFlowDto>> Handle(ListIntegrationFlowsQuery request, CancellationToken ct) =>
        await db.IntegrationFlows.Where(f => f.ConnectionId == request.ConnectionId)
            .Select(f => new IntegrationFlowDto(f.Id, f.ConnectionId, f.Name, f.SourcePath, f.SourceMethod,
                f.TargetPath, f.TargetMethod, f.TransformJson, f.IsEnabled))
            .ToListAsync(ct);
}

public sealed record ListTransferLogsQuery(Guid ConnectionId, int Take = 200)
    : IRequest<IReadOnlyList<TransferLogDto>>;

public sealed class ListTransferLogsHandler(IConnectHubContext db)
    : IRequestHandler<ListTransferLogsQuery, IReadOnlyList<TransferLogDto>>
{
    public async Task<IReadOnlyList<TransferLogDto>> Handle(ListTransferLogsQuery request, CancellationToken ct) =>
        await db.TransferLogs.Where(t => t.ConnectionId == request.ConnectionId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(Math.Clamp(request.Take, 1, 1000))
            .Select(t => new TransferLogDto(t.Id, t.ConnectionId, t.Direction, t.Status,
                t.HttpStatusCode, t.SourcePath, t.TargetPath, t.DurationMs, t.CorrelationId,
                t.CreatedAt, t.ErrorMessage))
            .ToListAsync(ct);
}

internal static class ConnectionMapper
{
    public static ConnectionDto Map(Connection c) => new(
        c.Id, c.MunicipalityId, c.Name, c.Description, c.Status,
        c.SourceApplicationSystemId, c.SourceApplicationSystem.Name, c.SourceTransport,
        c.SourceApiClientId, c.SourceApiClient?.DisplayName,
        c.TargetApplicationSystemId, c.TargetApplicationSystem.Name, c.TargetTransport,
        c.TargetBaseUrl,
        c.TargetApiClientId, c.TargetApiClient?.DisplayName,
        c.TargetTokenUrl,
        MapSftp(c),
        c.PricingPlanId, c.PricingPlan?.Name, c.BillingPeriod,
        c.Flows.Count);

    public static SftpConfigDto? MapSftp(Connection c) =>
        c.TargetTransport == TransportType.Sftp
            ? new SftpConfigDto(c.TargetSftpHost, c.TargetSftpPort, c.TargetSftpPath, c.TargetSftpUsername,
                !string.IsNullOrEmpty(c.TargetSftpPasswordEncrypted),
                !string.IsNullOrEmpty(c.TargetSftpPrivateKeyEncrypted))
            : null;
}
