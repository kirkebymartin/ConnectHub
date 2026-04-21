using ConnectHub.Database.Common;
using ConnectHub.Database.Enums;

namespace ConnectHub.Database.Entities;

public class TransferLog : BaseEntity, ITenantEntity
{
    public Guid MunicipalityId { get; set; }
    public Guid ConnectionId { get; set; }
    public Connection Connection { get; set; } = null!;

    public Guid? IntegrationFlowId { get; set; }
    public IntegrationFlow? IntegrationFlow { get; set; }

    public TransferDirection Direction { get; set; }
    public TransferStatus Status { get; set; }
    public string? SourcePath { get; set; }
    public string? TargetPath { get; set; }
    public int? HttpStatusCode { get; set; }
    public string? RequestPreview { get; set; }
    public string? ResponsePreview { get; set; }
    public string? ErrorMessage { get; set; }
    public long DurationMs { get; set; }
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
}
