using ConnectHub.Database.Common;
using ConnectHub.Database.Enums;

namespace ConnectHub.Database.Entities;

/// <summary>
/// One payment method per municipality. Which fields are populated depends on
/// <see cref="Type"/>: Invoice → InvoiceEmail + InvoiceAddress; Card →
/// CardLast4 + CardHolderName + expiry (not the PAN — we never store that);
/// BankTransfer → BankRegistration + BankAccount.
/// </summary>
public class PaymentMethod : BaseEntity, ITenantEntity
{
    public Guid MunicipalityId { get; set; }
    public Municipality Municipality { get; set; } = null!;

    public PaymentMethodType Type { get; set; }

    // Invoice --------------------------------------------------------------
    public string? InvoiceEmail { get; set; }
    public string? InvoiceAddress { get; set; }
    /// <summary>Optional PO/EAN/CVR reference printed on the invoice.</summary>
    public string? InvoiceReference { get; set; }

    // Card (metadata only — never store the PAN) ---------------------------
    public string? CardHolderName { get; set; }
    public string? CardLast4 { get; set; }
    public int? CardExpiryMonth { get; set; }
    public int? CardExpiryYear { get; set; }

    // Bank transfer (Danish NemKonto style) --------------------------------
    public string? BankRegistration { get; set; }
    public string? BankAccount { get; set; }
}
