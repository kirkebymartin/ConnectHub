using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record ListMunicipalitiesQuery : IRequest<IReadOnlyList<MunicipalityDto>>;

public sealed class ListMunicipalitiesHandler(IConnectHubContext db, ITenantContext tenant)
    : IRequestHandler<ListMunicipalitiesQuery, IReadOnlyList<MunicipalityDto>>
{
    public async Task<IReadOnlyList<MunicipalityDto>> Handle(ListMunicipalitiesQuery request, CancellationToken ct)
    {
        // Municipality has no global query filter, so apply tenant scoping here:
        // non-admins only ever see their own municipality, which keeps the
        // dropdowns in Connection / ApiClient / User forms locked to their tenant.
        var q = db.Municipalities.AsQueryable();
        if (!tenant.IsSystemAdmin && tenant.MunicipalityId is { } mid)
            q = q.Where(m => m.Id == mid);

        return await q.OrderBy(m => m.Name)
            .Select(m => new MunicipalityDto(m.Id, m.Name, m.Code, m.ContactEmail, m.IsActive))
            .ToListAsync(ct);
    }
}

public sealed record GetMunicipalityQuery(Guid Id) : IRequest<MunicipalityDto?>;

public sealed class GetMunicipalityHandler(IConnectHubContext db)
    : IRequestHandler<GetMunicipalityQuery, MunicipalityDto?>
{
    public async Task<MunicipalityDto?> Handle(GetMunicipalityQuery request, CancellationToken ct)
    {
        var m = await db.Municipalities.FindAsync(new object[] { request.Id }, ct);
        return m is null ? null : new MunicipalityDto(m.Id, m.Name, m.Code, m.ContactEmail, m.IsActive);
    }
}
