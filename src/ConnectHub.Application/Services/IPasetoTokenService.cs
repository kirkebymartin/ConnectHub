using ConnectHub.Database.Entities;

namespace ConnectHub.Application.Services;

public record PasetoClaims(
    string ClientId,
    Guid MunicipalityId,
    Guid? ApplicationSystemId,
    string[] Scopes,
    DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt);

public interface IPasetoTokenService
{
    /// <summary>Mints a PASETO v4.local token carrying the client's identity claims.</summary>
    string Issue(ApiClient client, TimeSpan? lifetime = null);

    /// <summary>Mints a PASETO with a specific subject — used when ConnectHub forwards to a target.</summary>
    string IssueForClientId(string clientId, Guid municipalityId, Guid? applicationSystemId, TimeSpan? lifetime = null);

    /// <summary>Validates a token and returns its claims, or null if invalid/expired.</summary>
    PasetoClaims? Validate(string token);
}
