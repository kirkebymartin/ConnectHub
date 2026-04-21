using ConnectHub.Database.Common;

namespace ConnectHub.Database.Entities;

public class Municipality : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty; // e.g. Danish KLE code, CVR
    public string? ContactEmail { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Connection> Connections { get; set; } = new List<Connection>();
    public ICollection<ApiClient> ApiClients { get; set; } = new List<ApiClient>();
}
