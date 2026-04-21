using ConnectHub.Database.Common;

namespace ConnectHub.Database.Entities;

/// <summary>
/// A named pricing tier that covers a transfer-count range. Connections link to
/// one plan; the monthly or yearly amount (chosen per connection via
/// <see cref="Connection.BillingPeriod"/>) is what the municipality is billed.
/// </summary>
public class PricingPlan : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Inclusive lower bound of transfers covered per billing period.</summary>
    public long MinTransfers { get; set; }

    /// <summary>
    /// Inclusive upper bound of transfers covered per billing period.
    /// <c>null</c> means the plan has no upper cap (enterprise tier).
    /// </summary>
    public long? MaxTransfers { get; set; }

    public decimal MonthlyPrice { get; set; }
    public decimal YearlyPrice { get; set; }

    /// <summary>ISO 4217 currency code, e.g. "DKK".</summary>
    public string Currency { get; set; } = "DKK";

    public bool IsActive { get; set; } = true;

    public ICollection<Connection> Connections { get; set; } = new List<Connection>();
}
