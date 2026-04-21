using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using ConnectHub.Database.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Commands;

public enum InvoiceCommandOutcome
{
    Ok,
    NotFound,
    MunicipalityNotFound,
    NoBillableConnections,
    NoPaymentMethod,
    AlreadySent,
    InvalidState
}

public sealed record InvoiceCommandResult(InvoiceCommandOutcome Outcome, InvoiceDto? Invoice = null, string? Error = null);

/// <summary>
/// Builds an invoice for a municipality + billing period by summing the prices
/// of all connections bound to that period. Defaults PeriodStart/PeriodEnd to
/// the current natural month/year if not supplied.
/// </summary>
public sealed record GenerateInvoiceCommand(GenerateInvoiceDto Dto) : IRequest<InvoiceCommandResult>;

public sealed class GenerateInvoiceHandler(IConnectHubContext db)
    : IRequestHandler<GenerateInvoiceCommand, InvoiceCommandResult>
{
    public async Task<InvoiceCommandResult> Handle(GenerateInvoiceCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var municipality = await db.Municipalities.IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.Id == dto.MunicipalityId, ct);
        if (municipality is null) return new(InvoiceCommandOutcome.MunicipalityNotFound);

        var paymentMethod = await db.PaymentMethods.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.MunicipalityId == dto.MunicipalityId, ct);
        if (paymentMethod is null) return new(InvoiceCommandOutcome.NoPaymentMethod);

        var now = DateTimeOffset.UtcNow;
        var (periodStart, periodEnd) = ResolvePeriod(dto, now);

        var connections = await db.Connections.IgnoreQueryFilters()
            .Include(c => c.PricingPlan)
            .Where(c => c.MunicipalityId == dto.MunicipalityId
                        && c.BillingPeriod == dto.BillingPeriod
                        && c.PricingPlanId != null)
            .ToListAsync(ct);
        if (connections.Count == 0) return new(InvoiceCommandOutcome.NoBillableConnections);

        var currency = connections[0].PricingPlan!.Currency;
        var lines = connections.Select(c =>
        {
            var plan = c.PricingPlan!;
            var unitPrice = dto.BillingPeriod == BillingPeriod.Yearly ? plan.YearlyPrice : plan.MonthlyPrice;
            return new InvoiceLine
            {
                ConnectionId = c.Id,
                Description = $"{c.Name} — {plan.Name}",
                Quantity = 1,
                UnitPrice = unitPrice,
                LineTotal = unitPrice,
                Currency = plan.Currency
            };
        }).ToList();

        var subtotal = lines.Sum(l => l.LineTotal);
        const decimal vatRate = 0.25m;     // DK standard rate
        var vatAmount = Math.Round(subtotal * vatRate, 2);
        var total = subtotal + vatAmount;

        var invoiceNumber = await NextInvoiceNumberAsync(db, now.Year, ct);
        var dueDays = dto.BillingPeriod == BillingPeriod.Yearly ? 30 : 14;

        var invoice = new Invoice
        {
            MunicipalityId = municipality.Id,
            InvoiceNumber = invoiceNumber,
            IssuedAt = now,
            DueAt = now.AddDays(dueDays),
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            BillingPeriod = dto.BillingPeriod,
            Status = InvoiceStatus.Issued,
            Subtotal = subtotal,
            VatRate = vatRate,
            VatAmount = vatAmount,
            Total = total,
            Currency = currency,
            PaymentMethodType = paymentMethod.Type,
            Lines = lines
        };
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync(ct);

        // Re-load for projection (populate navs).
        var reloaded = await db.Invoices.IgnoreQueryFilters()
            .Include(i => i.Municipality).Include(i => i.Lines)
            .FirstAsync(i => i.Id == invoice.Id, ct);
        return new(InvoiceCommandOutcome.Ok, InvoiceMapper.Map(reloaded));
    }

    private static (DateTimeOffset start, DateTimeOffset end) ResolvePeriod(GenerateInvoiceDto dto, DateTimeOffset now)
    {
        if (dto.PeriodStart is { } s && dto.PeriodEnd is { } e) return (s, e);
        if (dto.BillingPeriod == BillingPeriod.Yearly)
        {
            var start = new DateTimeOffset(now.Year, 1, 1, 0, 0, 0, TimeSpan.Zero);
            return (start, start.AddYears(1).AddSeconds(-1));
        }
        var ms = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        return (ms, ms.AddMonths(1).AddSeconds(-1));
    }

    private static async Task<string> NextInvoiceNumberAsync(IConnectHubContext db, int year, CancellationToken ct)
    {
        var prefix = $"INV-{year}-";
        var last = await db.Invoices.IgnoreQueryFilters()
            .Where(i => i.InvoiceNumber.StartsWith(prefix))
            .OrderByDescending(i => i.InvoiceNumber)
            .Select(i => i.InvoiceNumber)
            .FirstOrDefaultAsync(ct);
        var next = 1;
        if (last is { Length: > 0 } && int.TryParse(last.AsSpan(prefix.Length), out var parsed))
            next = parsed + 1;
        return $"{prefix}{next:D5}";
    }
}

/// <summary>
/// Marks the invoice as sent and records what we would have done. Real SMTP /
/// PSP integration is a future plug-in — for now the <c>DeliveryNote</c> captures
/// the intent so UIs can show a believable audit trail.
/// </summary>
public sealed record SendInvoiceCommand(Guid Id) : IRequest<InvoiceCommandResult>;

public sealed class SendInvoiceHandler(IConnectHubContext db)
    : IRequestHandler<SendInvoiceCommand, InvoiceCommandResult>
{
    public async Task<InvoiceCommandResult> Handle(SendInvoiceCommand request, CancellationToken ct)
    {
        var invoice = await db.Invoices.IgnoreQueryFilters()
            .Include(i => i.Municipality).Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, ct);
        if (invoice is null) return new(InvoiceCommandOutcome.NotFound);
        if (invoice.Status is InvoiceStatus.Paid or InvoiceStatus.Cancelled)
            return new(InvoiceCommandOutcome.InvalidState);
        if (invoice.Status is InvoiceStatus.Sent)
            return new(InvoiceCommandOutcome.AlreadySent);

        var pm = await db.PaymentMethods.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.MunicipalityId == invoice.MunicipalityId, ct);

        invoice.Status = InvoiceStatus.Sent;
        invoice.SentAt = DateTimeOffset.UtcNow;
        invoice.DeliveryNote = pm?.Type switch
        {
            PaymentMethodType.Invoice => $"Emailed to {pm.InvoiceEmail ?? "(no address)"}",
            PaymentMethodType.Card => $"Charged card ending {pm.CardLast4 ?? "????"} for {invoice.Total:F2} {invoice.Currency}",
            PaymentMethodType.BankTransfer => $"Bank transfer request to {pm.BankRegistration}/{pm.BankAccount}",
            _ => "No payment method configured at send time."
        };
        await db.SaveChangesAsync(ct);

        return new(InvoiceCommandOutcome.Ok, InvoiceMapper.Map(invoice));
    }
}

public sealed record MarkInvoicePaidCommand(Guid Id) : IRequest<InvoiceCommandResult>;

public sealed class MarkInvoicePaidHandler(IConnectHubContext db)
    : IRequestHandler<MarkInvoicePaidCommand, InvoiceCommandResult>
{
    public async Task<InvoiceCommandResult> Handle(MarkInvoicePaidCommand request, CancellationToken ct)
    {
        var invoice = await db.Invoices.IgnoreQueryFilters()
            .Include(i => i.Municipality).Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, ct);
        if (invoice is null) return new(InvoiceCommandOutcome.NotFound);
        if (invoice.Status == InvoiceStatus.Cancelled) return new(InvoiceCommandOutcome.InvalidState);

        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return new(InvoiceCommandOutcome.Ok, InvoiceMapper.Map(invoice));
    }
}

public sealed record CancelInvoiceCommand(Guid Id) : IRequest<InvoiceCommandResult>;

public sealed class CancelInvoiceHandler(IConnectHubContext db)
    : IRequestHandler<CancelInvoiceCommand, InvoiceCommandResult>
{
    public async Task<InvoiceCommandResult> Handle(CancelInvoiceCommand request, CancellationToken ct)
    {
        var invoice = await db.Invoices.IgnoreQueryFilters()
            .Include(i => i.Municipality).Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, ct);
        if (invoice is null) return new(InvoiceCommandOutcome.NotFound);
        if (invoice.Status == InvoiceStatus.Paid) return new(InvoiceCommandOutcome.InvalidState);

        invoice.Status = InvoiceStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        return new(InvoiceCommandOutcome.Ok, InvoiceMapper.Map(invoice));
    }
}
