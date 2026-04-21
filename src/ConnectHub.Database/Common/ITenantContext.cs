namespace ConnectHub.Database.Common;

public interface ITenantContext
{
    Guid? MunicipalityId { get; }
    bool IsSystemAdmin { get; }
}
