using System.Security.Claims;
using ConnectHub.Database.Common;

namespace ConnectHub.Api.Auth;

public static class ConnectHubClaims
{
    public const string MunicipalityId = "chub:municipality_id";
    public const string IsSystemAdmin = "chub:is_admin";
}

public class CurrentTenantContext : ITenantContext
{
    public Guid? MunicipalityId { get; }
    public bool IsSystemAdmin { get; }

    public CurrentTenantContext(IHttpContextAccessor accessor)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true) return;

        IsSystemAdmin = user.IsInRole("SystemAdmin")
                        || user.HasClaim(ConnectHubClaims.IsSystemAdmin, "true");

        var m = user.FindFirstValue(ConnectHubClaims.MunicipalityId);
        if (Guid.TryParse(m, out var guid)) MunicipalityId = guid;
    }
}
