using ConnectHub.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConnectHub.Database.Configurations;

public class MunicipalityConfig : IEntityTypeConfiguration<Municipality>
{
    public void Configure(EntityTypeBuilder<Municipality> b)
    {
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Code).HasMaxLength(32).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public class ApplicationSystemConfig : IEntityTypeConfiguration<ApplicationSystem>
{
    public void Configure(EntityTypeBuilder<ApplicationSystem> b)
    {
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Vendor).HasMaxLength(200);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class EndpointDefinitionConfig : IEntityTypeConfiguration<EndpointDefinition>
{
    public void Configure(EntityTypeBuilder<EndpointDefinition> b)
    {
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.HttpMethod).HasMaxLength(10).IsRequired();
        b.Property(x => x.PathTemplate).HasMaxLength(500).IsRequired();
        b.HasOne(x => x.ApplicationSystem)
            .WithMany(a => a.Endpoints)
            .HasForeignKey(x => x.ApplicationSystemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ConnectionConfig : IEntityTypeConfiguration<Connection>
{
    public void Configure(EntityTypeBuilder<Connection> b)
    {
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.TargetTokenUrl).HasMaxLength(1000);
        b.Property(x => x.TargetSftpHost).HasMaxLength(500);
        b.Property(x => x.TargetSftpPath).HasMaxLength(1000);
        b.Property(x => x.TargetSftpUsername).HasMaxLength(200);
        b.Property(x => x.TargetSftpPasswordEncrypted).HasMaxLength(2000);
        b.Property(x => x.TargetSftpPrivateKeyEncrypted).HasMaxLength(8000);
        b.HasIndex(x => new { x.MunicipalityId, x.Name }).IsUnique();
        b.HasOne(x => x.Municipality).WithMany(m => m.Connections).HasForeignKey(x => x.MunicipalityId);
        b.HasOne(x => x.SourceApplicationSystem).WithMany().HasForeignKey(x => x.SourceApplicationSystemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.TargetApplicationSystem).WithMany().HasForeignKey(x => x.TargetApplicationSystemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.SourceApiClient).WithMany().HasForeignKey(x => x.SourceApiClientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.TargetApiClient).WithMany().HasForeignKey(x => x.TargetApiClientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PricingPlan).WithMany(p => p.Connections).HasForeignKey(x => x.PricingPlanId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PaymentMethodConfig : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> b)
    {
        b.Property(x => x.InvoiceEmail).HasMaxLength(200);
        b.Property(x => x.InvoiceAddress).HasMaxLength(1000);
        b.Property(x => x.InvoiceReference).HasMaxLength(200);
        b.Property(x => x.CardHolderName).HasMaxLength(200);
        b.Property(x => x.CardLast4).HasMaxLength(4);
        b.Property(x => x.BankRegistration).HasMaxLength(20);
        b.Property(x => x.BankAccount).HasMaxLength(40);
        b.HasOne(x => x.Municipality).WithMany().HasForeignKey(x => x.MunicipalityId).OnDelete(DeleteBehavior.Cascade);
        // One payment method per tenant.
        b.HasIndex(x => x.MunicipalityId).IsUnique();
    }
}

public class InvoiceConfig : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.Property(x => x.InvoiceNumber).HasMaxLength(32).IsRequired();
        b.HasIndex(x => x.InvoiceNumber).IsUnique();
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        b.Property(x => x.DeliveryNote).HasMaxLength(2000);
        b.Property(x => x.Subtotal).HasPrecision(18, 2);
        b.Property(x => x.VatRate).HasPrecision(5, 4);
        b.Property(x => x.VatAmount).HasPrecision(18, 2);
        b.Property(x => x.Total).HasPrecision(18, 2);
        b.HasOne(x => x.Municipality).WithMany().HasForeignKey(x => x.MunicipalityId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.MunicipalityId, x.IssuedAt });
    }
}

public class InvoiceLineConfig : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> b)
    {
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Property(x => x.LineTotal).HasPrecision(18, 2);
        b.HasOne(x => x.Invoice).WithMany(i => i.Lines).HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Connection).WithMany().HasForeignKey(x => x.ConnectionId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class PricingPlanConfig : IEntityTypeConfiguration<PricingPlan>
{
    public void Configure(EntityTypeBuilder<PricingPlan> b)
    {
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        b.Property(x => x.MonthlyPrice).HasPrecision(18, 2);
        b.Property(x => x.YearlyPrice).HasPrecision(18, 2);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class IntegrationFlowConfig : IEntityTypeConfiguration<IntegrationFlow>
{
    public void Configure(EntityTypeBuilder<IntegrationFlow> b)
    {
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.SourcePath).HasMaxLength(500).IsRequired();
        b.Property(x => x.TargetPath).HasMaxLength(500).IsRequired();
        b.HasOne(x => x.Connection).WithMany(c => c.Flows).HasForeignKey(x => x.ConnectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.TargetEndpointDefinition).WithMany().HasForeignKey(x => x.TargetEndpointDefinitionId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class TransferLogConfig : IEntityTypeConfiguration<TransferLog>
{
    public void Configure(EntityTypeBuilder<TransferLog> b)
    {
        b.HasIndex(x => x.MunicipalityId);
        b.HasIndex(x => x.CorrelationId);
        b.HasOne(x => x.Connection).WithMany(c => c.Transfers).HasForeignKey(x => x.ConnectionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ApiClientConfig : IEntityTypeConfiguration<ApiClient>
{
    public void Configure(EntityTypeBuilder<ApiClient> b)
    {
        b.Property(x => x.ClientId).HasMaxLength(100).IsRequired();
        b.Property(x => x.ClientSecretHash).HasMaxLength(500).IsRequired();
        b.Property(x => x.EncryptedClientSecret).HasMaxLength(2000);
        b.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        b.Property(x => x.AllowedScopes).HasMaxLength(500);
        b.HasIndex(x => x.ClientId).IsUnique();
        b.HasOne(x => x.Municipality).WithMany(m => m.ApiClients).HasForeignKey(x => x.MunicipalityId);
        b.HasOne(x => x.ApplicationSystem).WithMany().HasForeignKey(x => x.ApplicationSystemId).OnDelete(DeleteBehavior.SetNull);
    }
}
