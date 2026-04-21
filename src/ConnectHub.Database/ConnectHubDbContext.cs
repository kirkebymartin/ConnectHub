using ConnectHub.Database.Common;
using ConnectHub.Database.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Database;

public class ConnectHubDbContext : IdentityDbContext<AppUser, AppRole, Guid>, IConnectHubContext
{
    private readonly ITenantContext? _tenant;

    public ConnectHubDbContext(DbContextOptions<ConnectHubDbContext> options, ITenantContext? tenant = null)
        : base(options)
    {
        _tenant = tenant;
    }

    public DbSet<Municipality> Municipalities => Set<Municipality>();
    public DbSet<ApplicationSystem> ApplicationSystems => Set<ApplicationSystem>();
    public DbSet<EndpointDefinition> EndpointDefinitions => Set<EndpointDefinition>();
    public DbSet<Connection> Connections => Set<Connection>();
    public DbSet<IntegrationFlow> IntegrationFlows => Set<IntegrationFlow>();
    public DbSet<TransferLog> TransferLogs => Set<TransferLog>();
    public DbSet<ApiClient> ApiClients => Set<ApiClient>();
    public DbSet<PricingPlan> PricingPlans => Set<PricingPlan>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ConnectHubDbContext).Assembly);
        modelBuilder.UseOpenIddict();

        // Tenant filter: non-admins only see their municipality's rows.
        modelBuilder.Entity<Connection>()
            .HasQueryFilter(c => _tenant == null || _tenant.IsSystemAdmin || c.MunicipalityId == _tenant.MunicipalityId);

        modelBuilder.Entity<TransferLog>()
            .HasQueryFilter(t => _tenant == null || _tenant.IsSystemAdmin || t.MunicipalityId == _tenant.MunicipalityId);

        modelBuilder.Entity<ApiClient>()
            .HasQueryFilter(a => _tenant == null || _tenant.IsSystemAdmin || a.MunicipalityId == _tenant.MunicipalityId);

        modelBuilder.Entity<PaymentMethod>()
            .HasQueryFilter(p => _tenant == null || _tenant.IsSystemAdmin || p.MunicipalityId == _tenant.MunicipalityId);

        modelBuilder.Entity<Invoice>()
            .HasQueryFilter(i => _tenant == null || _tenant.IsSystemAdmin || i.MunicipalityId == _tenant.MunicipalityId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTimeOffset.UtcNow;
        }
        return base.SaveChangesAsync(ct);
    }
}
