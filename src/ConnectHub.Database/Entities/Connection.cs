using ConnectHub.Database.Common;
using ConnectHub.Database.Enums;

namespace ConnectHub.Database.Entities;

/// <summary>
/// A configured link that a municipality owns: a source system calls ConnectHub,
/// ConnectHub forwards to the target system. Auth on both sides is handled via a
/// registered <see cref="ApiClient"/> — PASETO on the wire, no free-form creds.
/// </summary>
public class Connection : BaseEntity, ITenantEntity
{
    public Guid MunicipalityId { get; set; }
    public Municipality Municipality { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ConnectionStatus Status { get; set; } = ConnectionStatus.Draft;

    // Source (the system calling ConnectHub)
    public Guid SourceApplicationSystemId { get; set; }
    public ApplicationSystem SourceApplicationSystem { get; set; } = null!;
    public TransportType SourceTransport { get; set; }
    /// <summary>
    /// The registered client credential the source system must present when calling
    /// the broker. The broker verifies that the PASETO's <c>sub</c> matches this
    /// client's <c>ClientId</c>.
    /// </summary>
    public Guid? SourceApiClientId { get; set; }
    public ApiClient? SourceApiClient { get; set; }

    // Target (where ConnectHub forwards to)
    public Guid TargetApplicationSystemId { get; set; }
    public ApplicationSystem TargetApplicationSystem { get; set; } = null!;
    public TransportType TargetTransport { get; set; }
    public string? TargetBaseUrl { get; set; }
    /// <summary>
    /// The registered client credential ConnectHub will use when calling the target.
    /// On every outbound call a fresh PASETO is minted with this client's
    /// <c>ClientId</c> as the subject — unless <see cref="TargetTokenUrl"/> is set,
    /// in which case the client's credentials are exchanged at that URL for a JWT.
    /// </summary>
    public Guid? TargetApiClientId { get; set; }
    public ApiClient? TargetApiClient { get; set; }
    /// <summary>
    /// Optional OAuth2 token endpoint. When set, ConnectHub POSTs a
    /// <c>client_credentials</c> grant to this URL using the target API client's
    /// credentials, caches the resulting access_token until it expires, and
    /// attaches it as a Bearer header on outbound calls — instead of minting
    /// a PASETO.
    /// </summary>
    public string? TargetTokenUrl { get; set; }

    // --- SFTP target (only used when TargetTransport == Sftp) --------------
    public string? TargetSftpHost { get; set; }
    public int? TargetSftpPort { get; set; }
    /// <summary>Remote directory where the broker drops files.</summary>
    public string? TargetSftpPath { get; set; }
    public string? TargetSftpUsername { get; set; }
    /// <summary>Password, encrypted via Data Protection. Decrypted only at send time.</summary>
    public string? TargetSftpPasswordEncrypted { get; set; }
    /// <summary>PEM-encoded private key, encrypted via Data Protection.</summary>
    public string? TargetSftpPrivateKeyEncrypted { get; set; }

    // --- Billing -----------------------------------------------------------
    /// <summary>
    /// Optional pricing tier. When null the connection has no billable amount
    /// (typical for new/draft connections before a plan is selected).
    /// </summary>
    public Guid? PricingPlanId { get; set; }
    public PricingPlan? PricingPlan { get; set; }
    public BillingPeriod BillingPeriod { get; set; } = BillingPeriod.Monthly;

    public ICollection<IntegrationFlow> Flows { get; set; } = new List<IntegrationFlow>();
    public ICollection<TransferLog> Transfers { get; set; } = new List<TransferLog>();
}
