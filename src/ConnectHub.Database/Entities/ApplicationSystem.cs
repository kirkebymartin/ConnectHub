using ConnectHub.Database.Common;
using ConnectHub.Database.Enums;

namespace ConnectHub.Database.Entities;

/// <summary>
/// Catalog of known external systems (SBSYS, Acadre, custom municipality apps, etc.).
/// A system is reusable across municipalities; instance-specific settings live on <see cref="Connection"/>.
/// </summary>
public class ApplicationSystem : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Vendor { get; set; }
    public TransportType DefaultTransport { get; set; }
    public AuthMethod DefaultAuthMethod { get; set; }
    public string? DefaultBaseUrl { get; set; }
    public bool IsSystemDefined { get; set; }

    public ICollection<EndpointDefinition> Endpoints { get; set; } = new List<EndpointDefinition>();
}
