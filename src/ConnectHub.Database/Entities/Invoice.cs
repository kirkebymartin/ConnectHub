using ConnectHub.Database.Common;
using ConnectHub.Database.Enums;

namespace ConnectHub.Database.Entities;

public class Invoice : BaseEntity, ITenantEntity
{
    public Guid MunicipalityId { get; set; }
    public Municipality Municipality { get; set; } = null!;

    /// <summary>Human-readable sequence number, e.g. <c>INV-2026-00007</c>.</summary>
    public string InvoiceNumber { get; set; } = string.Empty;

    public DateTimeOffset IssuedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset DueAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? PaidAt { get; set; }

    public DateTimeOffset PeriodStart { get; set; }
    public DateTimeOffset PeriodEnd { get; set; }

    /// <summary>Which billing cycle this invoice covers (Monthly or Yearly).</summary>
    public BillingPeriod BillingPeriod { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    public decimal Subtotal { get; set; }
    public decimal VatRate { get; set; }
    public decimal VatAmount { get; set; }
    public decimal Total { get; set; }

    /// <summary>ISO 4217 code, e.g. <c>DKK</c>.</summary>
    public string Currency { get; set; } = "DKK";

    public PaymentMethodType PaymentMethodType { get; set; }
    /// <summary>Free-form delivery log — what we tried to do when "Send" was invoked.</summary>
    public string? DeliveryNote { get; set; }

    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
}
