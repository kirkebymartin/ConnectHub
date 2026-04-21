using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record GetPaymentMethodQuery(Guid MunicipalityId) : IRequest<PaymentMethodDto?>;

public sealed class GetPaymentMethodHandler(IConnectHubContext db)
    : IRequestHandler<GetPaymentMethodQuery, PaymentMethodDto?>
{
    public async Task<PaymentMethodDto?> Handle(GetPaymentMethodQuery request, CancellationToken ct)
    {
        var pm = await db.PaymentMethods.FirstOrDefaultAsync(p => p.MunicipalityId == request.MunicipalityId, ct);
        return pm is null ? null : PaymentMethodMapper.Map(pm);
    }
}

internal static class PaymentMethodMapper
{
    public static PaymentMethodDto Map(PaymentMethod p) => new(
        p.Id, p.MunicipalityId, p.Type,
        p.InvoiceEmail, p.InvoiceAddress, p.InvoiceReference,
        p.CardHolderName, p.CardLast4, p.CardExpiryMonth, p.CardExpiryYear,
        p.BankRegistration, p.BankAccount);
}
