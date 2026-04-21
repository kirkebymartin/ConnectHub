using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record ListInvoicesQuery(Guid? MunicipalityId = null)
    : IRequest<IReadOnlyList<InvoiceSummaryDto>>;

public sealed class ListInvoicesHandler(IConnectHubContext db)
    : IRequestHandler<ListInvoicesQuery, IReadOnlyList<InvoiceSummaryDto>>
{
    public async Task<IReadOnlyList<InvoiceSummaryDto>> Handle(ListInvoicesQuery request, CancellationToken ct)
    {
        var q = db.Invoices.Include(i => i.Municipality).AsQueryable();
        if (request.MunicipalityId is { } m) q = q.Where(i => i.MunicipalityId == m);

        return await q.OrderByDescending(i => i.IssuedAt)
            .Select(i => new InvoiceSummaryDto(
                i.Id, i.MunicipalityId, i.Municipality.Name,
                i.InvoiceNumber, i.IssuedAt, i.DueAt, i.PaidAt,
                i.BillingPeriod, i.Status, i.Total, i.Currency))
            .ToListAsync(ct);
    }
}

public sealed record GetInvoiceQuery(Guid Id) : IRequest<InvoiceDto?>;

public sealed class GetInvoiceHandler(IConnectHubContext db)
    : IRequestHandler<GetInvoiceQuery, InvoiceDto?>
{
    public async Task<InvoiceDto?> Handle(GetInvoiceQuery request, CancellationToken ct)
    {
        var i = await db.Invoices
            .Include(x => x.Municipality)
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        return i is null ? null : InvoiceMapper.Map(i);
    }
}

internal static class InvoiceMapper
{
    public static InvoiceDto Map(Invoice i) => new(
        i.Id, i.MunicipalityId, i.Municipality.Name, i.InvoiceNumber,
        i.IssuedAt, i.DueAt, i.SentAt, i.PaidAt,
        i.PeriodStart, i.PeriodEnd, i.BillingPeriod, i.Status,
        i.Subtotal, i.VatRate, i.VatAmount, i.Total, i.Currency,
        i.PaymentMethodType, i.DeliveryNote,
        i.Lines.Select(l => new InvoiceLineDto(
            l.Id, l.ConnectionId, l.Description, l.Quantity, l.UnitPrice, l.LineTotal, l.Currency))
            .ToArray());
}
