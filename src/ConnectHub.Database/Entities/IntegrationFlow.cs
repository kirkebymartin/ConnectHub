using ConnectHub.Database.Common;

namespace ConnectHub.Database.Entities;

/// <summary>
/// Per-route binding within a connection: which source path/event maps to which target endpoint,
/// including optional JSON transform rules.
/// </summary>
public class IntegrationFlow : BaseEntity
{
    public Guid ConnectionId { get; set; }
    public Connection Connection { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string SourcePath { get; set; } = string.Empty;
    public string SourceMethod { get; set; } = "POST";

    public Guid? TargetEndpointDefinitionId { get; set; }
    public EndpointDefinition? TargetEndpointDefinition { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public string TargetMethod { get; set; } = "POST";

    /// <summary>JSONata-style or simple field-map transform expression.</summary>
    public string? TransformJson { get; set; }
    public bool IsEnabled { get; set; } = true;
}
