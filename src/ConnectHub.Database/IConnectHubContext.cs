using ConnectHub.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Database;

/// <summary>
/// Consumer-facing view of the DbContext. Implemented by
/// <see cref="ConnectHubDbContext"/>. Application-layer code depends on this
/// interface rather than the concrete DbContext.
/// </summary>
public interface IConnectHubContext
{
    DbSet<Municipality> Municipalities { get; }
    DbSet<ApplicationSystem> ApplicationSystems { get; }
    DbSet<EndpointDefinition> EndpointDefinitions { get; }
    DbSet<Connection> Connections { get; }
    DbSet<IntegrationFlow> IntegrationFlows { get; }
    DbSet<TransferLog> TransferLogs { get; }
    DbSet<ApiClient> ApiClients { get; }
    DbSet<PricingPlan> PricingPlans { get; }
    DbSet<PaymentMethod> PaymentMethods { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<InvoiceLine> InvoiceLines { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
