using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Common;
using ConnectHub.Database.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record GetBillingOverviewQuery : IRequest<BillingOverviewDto>;

public sealed class GetBillingOverviewHandler(IConnectHubContext db, ITenantContext tenant)
    : IRequestHandler<GetBillingOverviewQuery, BillingOverviewDto>
{
    public async Task<BillingOverviewDto> Handle(GetBillingOverviewQuery request, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var yearStart = new DateTimeOffset(now.Year, 1, 1, 0, 0, 0, TimeSpan.Zero);

        // IgnoreQueryFilters so SystemAdmin sees every tenant; restrict manually if non-admin.
        var connectionsQ = db.Connections.IgnoreQueryFilters()
            .Include(c => c.Municipality)
            .Include(c => c.PricingPlan)
            .AsQueryable();
        if (!tenant.IsSystemAdmin && tenant.MunicipalityId is { } mid)
            connectionsQ = connectionsQ.Where(c => c.MunicipalityId == mid);

        var connections = await connectionsQ.ToListAsync(ct);

        // Collect transfer counts for the current billing period per connection.
        // Monthly-billed connections get a month's worth; yearly-billed get a year's.
        var ids = connections.Select(c => c.Id).ToArray();
        var periodStarts = connections.ToDictionary(
            c => c.Id,
            c => c.BillingPeriod == BillingPeriod.Yearly ? yearStart : monthStart);

        var counts = await db.TransferLogs.IgnoreQueryFilters()
            .Where(t => ids.Contains(t.ConnectionId) && t.CreatedAt >= monthStart)
            .GroupBy(t => t.ConnectionId)
            .Select(g => new { ConnectionId = g.Key, Month = g.Count() })
            .ToListAsync(ct);
        var monthCount = counts.ToDictionary(x => x.ConnectionId, x => (long)x.Month);

        // Yearly counts only needed for yearly-billed connections.
        var yearlyIds = connections.Where(c => c.BillingPeriod == BillingPeriod.Yearly).Select(c => c.Id).ToArray();
        var yearCountsRows = yearlyIds.Length == 0 ? new List<(Guid, long)>() : await db.TransferLogs.IgnoreQueryFilters()
            .Where(t => yearlyIds.Contains(t.ConnectionId) && t.CreatedAt >= yearStart)
            .GroupBy(t => t.ConnectionId)
            .Select(g => new { ConnectionId = g.Key, Year = g.LongCount() })
            .ToListAsync(ct)
            .ContinueWith(t => t.Result.Select(x => (x.ConnectionId, x.Year)).ToList(), ct);
        var yearCount = yearCountsRows.ToDictionary(x => x.Item1, x => x.Item2);

        long CurrentPeriodTransfers(Guid connectionId, BillingPeriod period) =>
            period == BillingPeriod.Yearly
                ? yearCount.GetValueOrDefault(connectionId, 0)
                : monthCount.GetValueOrDefault(connectionId, 0);

        var primaryCurrency = connections.FirstOrDefault(c => c.PricingPlan is not null)?.PricingPlan!.Currency ?? "DKK";

        var grouped = connections
            .GroupBy(c => new { c.MunicipalityId, Name = c.Municipality?.Name ?? "" })
            .OrderBy(g => g.Key.Name)
            .Select(g =>
            {
                var rows = g.OrderBy(c => c.Name).Select(c =>
                {
                    var plan = c.PricingPlan;
                    decimal? periodPrice = plan is null
                        ? null
                        : c.BillingPeriod == BillingPeriod.Yearly ? plan.YearlyPrice : plan.MonthlyPrice;
                    var transfers = CurrentPeriodTransfers(c.Id, c.BillingPeriod);
                    var overLimit = plan?.MaxTransfers is { } cap && transfers > cap;
                    return new ConnectionBillingDto(
                        c.Id, c.Name, c.Status,
                        plan?.Id, plan?.Name,
                        plan?.MinTransfers, plan?.MaxTransfers,
                        c.BillingPeriod, periodPrice, plan?.Currency,
                        transfers, overLimit);
                }).ToArray();

                var monthly = g.Sum(c => c.PricingPlan?.MonthlyPrice ?? 0m);
                var yearly = g.Sum(c => c.PricingPlan?.YearlyPrice ?? 0m);
                var currency = g.FirstOrDefault(c => c.PricingPlan is not null)?.PricingPlan!.Currency ?? primaryCurrency;

                return new MunicipalityBillingDto(
                    g.Key.MunicipalityId, g.Key.Name, rows.Length,
                    monthly, yearly, currency, rows);
            })
            .ToArray();

        return new BillingOverviewDto(
            now,
            grouped.Sum(m => m.TotalMonthlyPrice),
            grouped.Sum(m => m.TotalYearlyPrice),
            primaryCurrency,
            grouped);
    }
}
