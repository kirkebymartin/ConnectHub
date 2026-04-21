using ConnectHub.Database.Common;

namespace ConnectHub.Database.Entities;

/// <summary>
/// A named endpoint exposed by an <see cref="ApplicationSystem"/> (e.g. "POST /cases", "GET /documents/{id}").
/// Serves as a schema reference the broker uses when mapping requests.
/// </summary>
public class EndpointDefinition : BaseEntity
{
    public Guid ApplicationSystemId { get; set; }
    public ApplicationSystem ApplicationSystem { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = "POST";
    public string PathTemplate { get; set; } = string.Empty;
    public string? RequestSchemaJson { get; set; }
    public string? ResponseSchemaJson { get; set; }
    public string? Description { get; set; }
}
