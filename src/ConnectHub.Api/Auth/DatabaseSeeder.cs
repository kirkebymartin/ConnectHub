using ConnectHub.Database;
using ConnectHub.Database.Common;
using ConnectHub.Database.Entities;
using ConnectHub.Database.Enums;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Api.Auth;

/// <summary>
/// Ensures the database exists, applies migrations, and seeds a minimal set of
/// demo data for development (catalog systems, admin user, one fully-wired
/// "Aalborg SBSYS Connector" connection with simulated transfer history).
/// Every step is idempotent — safe to run every startup.
/// </summary>
public class DatabaseSeeder : IHostedService
{
    private readonly IServiceProvider _sp;
    public DatabaseSeeder(IServiceProvider sp) => _sp = sp;

    public async Task StartAsync(CancellationToken ct)
    {
        using var scope = _sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConnectHubDbContext>();

        await SeedApplicationSystemsAsync(db, ct);
        await SeedPricingPlansAsync(db, ct);
        await SeedRolesAndAdminAsync(scope, ct);

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApiClient>>();
        var protection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();

        // Two demo connections so the dashboard's per-municipality ranking has something to rank.
        await SeedSbsysDemoAsync(db, hasher, protection,
            municipalityCode: "0851",
            municipalitySlug: "aalborg",
            connectionName: "Prepare Aalborg SBSYS Connector",
            transferCount: 180,
            ct);

        await SeedSbsysDemoAsync(db, hasher, protection,
            municipalityCode: "0461",
            municipalitySlug: "odense",
            connectionName: "Odense Prepare SBSYS Connector",
            transferCount: 110,
            ct);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    // --- Application systems (idempotent per row) ---------------------------

    private static async Task SeedApplicationSystemsAsync(ConnectHubDbContext db, CancellationToken ct)
    {
        async Task Ensure(string name, Action<ApplicationSystem> cfg)
        {
            if (await db.ApplicationSystems.AnyAsync(a => a.Name == name, ct)) return;
            var sys = new ApplicationSystem { Name = name, IsSystemDefined = true };
            cfg(sys);
            db.ApplicationSystems.Add(sys);
        }

        await Ensure("SBSYS", s =>
        {
            s.Vendor = "SBSYS Foreningen";
            s.Description = "ESDH-system";
            s.DefaultTransport = TransportType.RestJson;
            s.DefaultAuthMethod = AuthMethod.Bearer;
        });
        await Ensure("Acadre", s =>
        {
            s.Vendor = "Formpipe";
            s.Description = "ESDH-system";
            s.DefaultTransport = TransportType.RestJson;
            s.DefaultAuthMethod = AuthMethod.OAuth2ClientCredentials;
        });
        await Ensure("Generic Webhook Target", s =>
        {
            s.Description = "Any HTTP endpoint that accepts a webhook";
            s.DefaultTransport = TransportType.WebhookSend;
            s.DefaultAuthMethod = AuthMethod.None;
        });

        await db.SaveChangesAsync(ct);
    }

    // --- Default pricing plans ----------------------------------------------

    /// <summary>
    /// Upserts the default plans by name: creates them on first run and keeps
    /// the ranges / prices in sync on subsequent startups. Any admin-owned
    /// plans with different names are untouched.
    /// </summary>
    private static async Task SeedPricingPlansAsync(ConnectHubDbContext db, CancellationToken ct)
    {
        async Task Upsert(string name, string? description,
            long min, long? max, decimal monthly, decimal yearly)
        {
            var existing = await db.PricingPlans.FirstOrDefaultAsync(p => p.Name == name, ct);
            if (existing is null)
            {
                db.PricingPlans.Add(new PricingPlan
                {
                    Name = name,
                    Description = description,
                    MinTransfers = min,
                    MaxTransfers = max,
                    MonthlyPrice = monthly,
                    YearlyPrice = yearly,
                    Currency = "DKK",
                    IsActive = true
                });
                return;
            }
            existing.Description = description;
            existing.MinTransfers = min;
            existing.MaxTransfers = max;
            existing.MonthlyPrice = monthly;
            existing.YearlyPrice = yearly;
            // Currency is preserved — an admin may have switched a seeded plan to EUR.
            if (string.IsNullOrWhiteSpace(existing.Currency)) existing.Currency = "DKK";
        }

        await Upsert("Free", "Up to 100 transfers/month. Good for evaluation.", 0, 100, 0, 0);
        await Upsert("Basic", "Up to 1 000 transfers/month.", 100, 1_000, 500, 5_000);
        await Upsert("Standard", "Up to 10 000 transfers/month.", 1_000, 10_000, 2_000, 20_000);
        await Upsert("Premium", "Up to 100 000 transfers/month.", 10_000, 100_000, 8_000, 80_000);
        await Upsert("Enterprise", "Unlimited transfers.", 100_000, null, 20_000, 200_000);

        await db.SaveChangesAsync(ct);
    }

    // --- Roles + seed admin -------------------------------------------------

    private static async Task SeedRolesAndAdminAsync(IServiceScope scope, CancellationToken ct)
    {
        var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();

        foreach (var role in new[] { "SystemAdmin", "MunicipalityAdmin", "Operator" })
            if (!await roleMgr.RoleExistsAsync(role))
                await roleMgr.CreateAsync(new AppRole(role));

        if (await userMgr.FindByNameAsync("admin@connecthub.local") is null)
        {
            var admin = new AppUser
            {
                UserName = "admin@connecthub.local",
                Email = "admin@connecthub.local",
                EmailConfirmed = true,
                DisplayName = "ConnectHub Admin"
            };
            var result = await userMgr.CreateAsync(admin, "ChangeMe!123");
            if (result.Succeeded)
                await userMgr.AddToRoleAsync(admin, "SystemAdmin");
        }
    }

    // --- SBSYS demo connection + synthetic transfer history ----------------

    private const string DemoFlowName = "MeetingMinutes";

    /// <summary>
    /// Seeds a "Prepare {Municipality} SBSYS Connector" connection + MeetingMinutes
    /// flow + synthetic transfer history. Idempotent: if the connection already
    /// exists the structure is left alone, and transfers are only generated once.
    /// </summary>
    private static async Task SeedSbsysDemoAsync(
        ConnectHubDbContext db,
        IPasswordHasher<ApiClient> hasher,
        IDataProtectionProvider protection,
        string municipalityCode,
        string municipalitySlug,
        string connectionName,
        int transferCount,
        CancellationToken ct)
    {
        var muni = await db.Municipalities.FirstOrDefaultAsync(m => m.Code == municipalityCode, ct);
        var sbsys = await db.ApplicationSystems.FirstOrDefaultAsync(a => a.Name == "SBSYS", ct);
        var webhookSrc = await db.ApplicationSystems.FirstOrDefaultAsync(a => a.Name == "Generic Webhook Target", ct);
        if (muni is null || sbsys is null || webhookSrc is null) return;

        // IgnoreQueryFilters: the scoped ITenantContext resolves to "no tenant"
        // in this hosted-service scope, which would otherwise hide every row.
        var connection = await db.Connections
            .IgnoreQueryFilters()
            .Include(c => c.Flows)
            .FirstOrDefaultAsync(c => c.MunicipalityId == muni.Id && c.Name == connectionName, ct);

        if (connection is null)
        {
            var protector = protection.CreateProtector(DataProtectionPurposes.ApiClientSecret);

            var sourceClient = await EnsureApiClient(db, hasher, protector, muni.Id, webhookSrc.Id,
                $"chub_{municipalitySlug}_minutes_source", $"{muni.Name} Minutes Source", ct);
            var targetClient = await EnsureApiClient(db, hasher, protector, muni.Id, sbsys.Id,
                $"chub_{municipalitySlug}_sbsys_target", $"{muni.Name} SBSYS Target", ct);

            connection = new Connection
            {
                MunicipalityId = muni.Id,
                Name = connectionName,
                Description = "Normalises meeting minutes from the meeting-room system and forwards to SBSYS.",
                Status = ConnectionStatus.Active,
                SourceApplicationSystemId = webhookSrc.Id,
                SourceTransport = TransportType.WebhookReceive,
                SourceApiClientId = sourceClient.Id,
                TargetApplicationSystemId = sbsys.Id,
                TargetTransport = TransportType.RestJson,
                TargetBaseUrl = $"https://sbsys.{municipalitySlug}.dk/api",
                TargetApiClientId = targetClient.Id,
                Flows = new List<IntegrationFlow>
                {
                    new()
                    {
                        Name = DemoFlowName,
                        SourcePath = "/meetings/minutes",
                        SourceMethod = "POST",
                        TargetPath = "/cases/meeting-minutes",
                        TargetMethod = "POST",
                        IsEnabled = true
                    }
                }
            };
            db.Connections.Add(connection);
            await db.SaveChangesAsync(ct);
        }

        var flow = connection.Flows.FirstOrDefault(f => f.Name == DemoFlowName)
                   ?? await db.IntegrationFlows
                       .FirstAsync(f => f.ConnectionId == connection.Id && f.Name == DemoFlowName, ct);

        // Only populate synthetic transfers once. TransferLog also has a tenant filter.
        var hasTransfers = await db.TransferLogs
            .IgnoreQueryFilters()
            .AnyAsync(t => t.ConnectionId == connection.Id, ct);
        if (hasTransfers) return;

        db.TransferLogs.AddRange(GenerateTransferLogs(muni.Id, connection.Id, flow.Id, transferCount));
        await db.SaveChangesAsync(ct);
    }

    private static async Task<ApiClient> EnsureApiClient(
        ConnectHubDbContext db,
        IPasswordHasher<ApiClient> hasher,
        IDataProtector protector,
        Guid municipalityId, Guid applicationSystemId,
        string clientId, string displayName,
        CancellationToken ct)
    {
        var existing = await db.ApiClients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ClientId == clientId, ct);
        if (existing is not null) return existing;

        const string demoSecret = "demo-secret-do-not-use-in-prod";
        var client = new ApiClient
        {
            MunicipalityId = municipalityId,
            ApplicationSystemId = applicationSystemId,
            ClientId = clientId,
            DisplayName = displayName,
            AllowedScopes = "api",
            IsActive = true
        };
        client.ClientSecretHash = hasher.HashPassword(client, demoSecret);
        client.EncryptedClientSecret = protector.Protect(demoSecret);
        db.ApiClients.Add(client);
        await db.SaveChangesAsync(ct);
        return client;
    }

    /// <summary>
    /// Builds a realistic-looking transfer log: mostly successes with a sprinkling
    /// of failures, spread across the past 30 days, denser in the most recent
    /// week and with a weekday bias.
    /// </summary>
    private static IEnumerable<TransferLog> GenerateTransferLogs(
        Guid municipalityId, Guid connectionId, Guid flowId, int count)
    {
        var rng = new Random(connectionId.GetHashCode());
        var now = DateTimeOffset.UtcNow;

        for (var i = 0; i < count; i++)
        {
            // Skew toward recent days: quadratic distribution over [0, 30).
            var r = rng.NextDouble();
            var daysBack = 30 * (1 - r * r);
            var ts = now.AddDays(-daysBack).AddSeconds(-rng.Next(0, 86_400));

            // Weekday bias: drop roughly 70% of weekend samples.
            if ((ts.DayOfWeek == DayOfWeek.Saturday || ts.DayOfWeek == DayOfWeek.Sunday) && rng.NextDouble() < 0.7)
                continue;

            var roll = rng.NextDouble();
            var status = roll switch
            {
                < 0.85 => TransferStatus.Success,
                < 0.95 => TransferStatus.Failed,
                _ => TransferStatus.Pending
            };

            var httpCode = status switch
            {
                TransferStatus.Success => rng.Next(0, 10) == 0 ? 201 : 200,
                TransferStatus.Failed => rng.Next(0, 3) switch { 0 => 500, 1 => 502, _ => 504 },
                _ => (int?)null
            };

            yield return new TransferLog
            {
                Id = Guid.NewGuid(),
                CreatedAt = ts,
                MunicipalityId = municipalityId,
                ConnectionId = connectionId,
                IntegrationFlowId = flowId,
                Direction = TransferDirection.Outbound,
                Status = status,
                HttpStatusCode = httpCode,
                SourcePath = "/meetings/minutes",
                TargetPath = "/cases/meeting-minutes",
                DurationMs = status == TransferStatus.Failed ? rng.Next(800, 3000) : rng.Next(45, 400),
                CorrelationId = Guid.NewGuid().ToString("N"),
                RequestPreview = "{\"meetingId\":\"M-" + rng.Next(10_000, 99_999) + "\",\"subject\":\"Byrådsmøde referat\"}",
                ResponsePreview = status == TransferStatus.Success
                    ? "{\"caseId\":\"SAG-" + rng.Next(100_000, 999_999) + "\",\"status\":\"Created\"}"
                    : null,
                ErrorMessage = status == TransferStatus.Failed
                    ? "SBSYS returned HTTP " + httpCode + ": upstream timeout"
                    : null
            };
        }
    }
}
