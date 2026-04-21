using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Common;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Commands;

public enum PaymentMethodCommandOutcome { Ok, Forbidden, MunicipalityNotFound }

public sealed record PaymentMethodCommandResult(PaymentMethodCommandOutcome Outcome, PaymentMethodDto? PaymentMethod = null);

public sealed record UpsertPaymentMethodCommand(Guid MunicipalityId, UpsertPaymentMethodDto Dto)
    : IRequest<PaymentMethodCommandResult>;

public sealed class UpsertPaymentMethodHandler(IConnectHubContext db, ITenantContext tenant)
    : IRequestHandler<UpsertPaymentMethodCommand, PaymentMethodCommandResult>
{
    public async Task<PaymentMethodCommandResult> Handle(UpsertPaymentMethodCommand request, CancellationToken ct)
    {
        if (!tenant.IsSystemAdmin && tenant.MunicipalityId != request.MunicipalityId)
            return new(PaymentMethodCommandOutcome.Forbidden);

        var exists = await db.Municipalities.IgnoreQueryFilters()
            .AnyAsync(m => m.Id == request.MunicipalityId, ct);
        if (!exists) return new(PaymentMethodCommandOutcome.MunicipalityNotFound);

        var pm = await db.PaymentMethods.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.MunicipalityId == request.MunicipalityId, ct);
        if (pm is null)
        {
            pm = new PaymentMethod { MunicipalityId = request.MunicipalityId };
            db.PaymentMethods.Add(pm);
        }

        var d = request.Dto;
        pm.Type = d.Type;
        pm.InvoiceEmail = d.InvoiceEmail;
        pm.InvoiceAddress = d.InvoiceAddress;
        pm.InvoiceReference = d.InvoiceReference;
        pm.CardHolderName = d.CardHolderName;
        pm.CardLast4 = d.CardLast4;
        pm.CardExpiryMonth = d.CardExpiryMonth;
        pm.CardExpiryYear = d.CardExpiryYear;
        pm.BankRegistration = d.BankRegistration;
        pm.BankAccount = d.BankAccount;

        await db.SaveChangesAsync(ct);
        return new(PaymentMethodCommandOutcome.Ok, PaymentMethodMapper.Map(pm));
    }
}

public sealed record DeletePaymentMethodCommand(Guid MunicipalityId) : IRequest<bool>;

public sealed class DeletePaymentMethodHandler(IConnectHubContext db, ITenantContext tenant)
    : IRequestHandler<DeletePaymentMethodCommand, bool>
{
    public async Task<bool> Handle(DeletePaymentMethodCommand request, CancellationToken ct)
    {
        if (!tenant.IsSystemAdmin && tenant.MunicipalityId != request.MunicipalityId) return false;
        var pm = await db.PaymentMethods.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.MunicipalityId == request.MunicipalityId, ct);
        if (pm is null) return false;
        db.PaymentMethods.Remove(pm);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
