using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record ListApiClientsQuery(Guid? MunicipalityId = null)
    : IRequest<IReadOnlyList<ApiClientDto>>;

public sealed class ListApiClientsHandler(IConnectHubContext db)
    : IRequestHandler<ListApiClientsQuery, IReadOnlyList<ApiClientDto>>
{
    public async Task<IReadOnlyList<ApiClientDto>> Handle(ListApiClientsQuery request, CancellationToken ct)
    {
        var q = db.ApiClients.AsQueryable();
        if (request.MunicipalityId is { } m) q = q.Where(c => c.MunicipalityId == m);
        return await q.OrderBy(c => c.DisplayName).Select(c => ApiClientMapper.Map(c)).ToListAsync(ct);
    }
}

internal static class ApiClientMapper
{
    public static ApiClientDto Map(ApiClient c) => new(
        c.Id, c.MunicipalityId, c.ApplicationSystemId, c.ClientId, c.DisplayName,
        c.AllowedScopes, c.IsActive, c.LastUsedAt, c.CreatedAt);
}
