using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record ListPricingPlansQuery(bool IncludeInactive = false)
    : IRequest<IReadOnlyList<PricingPlanDto>>;

public sealed class ListPricingPlansHandler(IConnectHubContext db)
    : IRequestHandler<ListPricingPlansQuery, IReadOnlyList<PricingPlanDto>>
{
    public async Task<IReadOnlyList<PricingPlanDto>> Handle(ListPricingPlansQuery request, CancellationToken ct)
    {
        var q = db.PricingPlans.AsQueryable();
        if (!request.IncludeInactive) q = q.Where(p => p.IsActive);

        return await q.OrderBy(p => p.MonthlyPrice)
            .Select(p => new PricingPlanDto(
                p.Id, p.Name, p.Description, p.MinTransfers, p.MaxTransfers,
                p.MonthlyPrice, p.YearlyPrice, p.Currency, p.IsActive,
                db.Connections.IgnoreQueryFilters().Count(c => c.PricingPlanId == p.Id)))
            .ToListAsync(ct);
    }
}

public sealed record GetPricingPlanQuery(Guid Id) : IRequest<PricingPlanDto?>;

public sealed class GetPricingPlanHandler(IConnectHubContext db)
    : IRequestHandler<GetPricingPlanQuery, PricingPlanDto?>
{
    public async Task<PricingPlanDto?> Handle(GetPricingPlanQuery request, CancellationToken ct)
    {
        var p = await db.PricingPlans.FindAsync([request.Id], ct);
        if (p is null) return null;
        var count = await db.Connections.IgnoreQueryFilters()
            .CountAsync(c => c.PricingPlanId == p.Id, ct);
        return new PricingPlanDto(p.Id, p.Name, p.Description, p.MinTransfers, p.MaxTransfers,
            p.MonthlyPrice, p.YearlyPrice, p.Currency, p.IsActive, count);
    }
}

internal static class PricingPlanMapper
{
    public static PricingPlanDto Map(PricingPlan p, int connectionCount) => new(
        p.Id, p.Name, p.Description, p.MinTransfers, p.MaxTransfers,
        p.MonthlyPrice, p.YearlyPrice, p.Currency, p.IsActive, connectionCount);
}
