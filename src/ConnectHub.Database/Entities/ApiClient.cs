using ConnectHub.Database.Common;

namespace ConnectHub.Database.Entities;

/// <summary>
/// Credentials for an external system registered in ConnectHub. Whether the system
/// acts as a source (caller) or a target (recipient) in any given connection, it is
/// always authenticated the same way: POST /auth/token with ClientId + ClientSecret,
/// receive a PASETO, send that PASETO as a Bearer token.
/// </summary>
public class ApiClient : BaseEntity, ITenantEntity
{
    public Guid MunicipalityId { get; set; }
    public Municipality Municipality { get; set; } = null!;

    /// <summary>Optional link to the application system this client represents.</summary>
    public Guid? ApplicationSystemId { get; set; }
    public ApplicationSystem? ApplicationSystem { get; set; }

    public string ClientId { get; set; } = string.Empty;
    /// <summary>Hashed client secret (PBKDF2 via Identity PasswordHasher). Used to verify incoming auth.</summary>
    public string ClientSecretHash { get; set; } = string.Empty;
    /// <summary>
    /// Reversibly encrypted copy of the secret, used when ConnectHub needs to
    /// present the secret to an external party (e.g. fetching a JWT from an
    /// external IdP on behalf of the target). Protected via ASP.NET Data Protection.
    /// Null on rows seeded before this feature — rotate the secret to populate.
    /// </summary>
    public string? EncryptedClientSecret { get; set; }

    public string DisplayName { get; set; } = string.Empty;
    public string? AllowedScopes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastUsedAt { get; set; }
}
