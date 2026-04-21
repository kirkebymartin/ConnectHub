using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record GetTopConnectionsStatsQuery(int Days) : IRequest<TopConnectionsStatsDto>;

public sealed class GetTopConnectionsStatsHandler(IConnectHubContext db)
    : IRequestHandler<GetTopConnectionsStatsQuery, TopConnectionsStatsDto>
{
    public async Task<TopConnectionsStatsDto> Handle(GetTopConnectionsStatsQuery request, CancellationToken ct)
    {
        var days = Math.Clamp(request.Days, 1, 365);
        var since = DateTimeOffset.UtcNow.AddDays(-days);

        var rows = await (
            from t in db.TransferLogs
            where t.CreatedAt >= since
            join c in db.Connections on t.ConnectionId equals c.Id
            join m in db.Municipalities on t.MunicipalityId equals m.Id
            group new { t.Status } by new { t.MunicipalityId, MuniName = m.Name, t.ConnectionId, ConnName = c.Name }
            into g
            select new
            {
                g.Key.MunicipalityId,
                g.Key.MuniName,
                g.Key.ConnectionId,
                g.Key.ConnName,
                Total = g.Count(),
                Success = g.Count(x => x.Status == TransferStatus.Success),
                Failed = g.Count(x => x.Status == TransferStatus.Failed)
            }
        ).ToListAsync(ct);

        var groups = rows
            .GroupBy(r => (r.MunicipalityId, r.MuniName))
            .OrderByDescending(g => g.Sum(r => r.Total))
            .Select(g => new MunicipalityStatsDto(
                g.Key.MunicipalityId,
                g.Key.MuniName,
                g.Sum(r => r.Total),
                g.OrderByDescending(r => r.Total)
                    .Take(10)
                    .Select(r => new ConnectionStatsDto(r.ConnectionId, r.ConnName, r.Total, r.Success, r.Failed))
                    .ToArray()))
            .ToArray();

        return new TopConnectionsStatsDto(days, groups);
    }
}
