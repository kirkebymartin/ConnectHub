using ConnectHub.Database.Common;

namespace ConnectHub.Database.Entities;

public class InvoiceLine : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    /// <summary>Optional — the Connection the line bills for. Nullable so
    /// manual lines (adjustments, credit notes) are possible.</summary>
    public Guid? ConnectionId { get; set; }
    public Connection? Connection { get; set; }

    /// <summary>Copied at invoice-time so the line stays stable even if the
    /// connection or plan changes afterwards.</summary>
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public string Currency { get; set; } = "DKK";
}
