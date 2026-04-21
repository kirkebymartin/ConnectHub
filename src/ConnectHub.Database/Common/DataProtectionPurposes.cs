namespace ConnectHub.Database.Common;

public static class DataProtectionPurposes
{
    /// <summary>
    /// Purpose string used for encrypting reversible secrets (ApiClient secrets,
    /// SFTP passwords / private keys). Must match across all
    /// <see cref="Microsoft.AspNetCore.DataProtection.IDataProtectionProvider"/> users.
    /// </summary>
    public const string ApiClientSecret = "ConnectHub.ApiClientSecret";
}
