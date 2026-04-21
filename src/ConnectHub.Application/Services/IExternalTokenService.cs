using ConnectHub.Database.Entities;

namespace ConnectHub.Application.Services;

/// <summary>
/// Fetches JWT access tokens from an external OAuth2 token endpoint using the
/// client_credentials grant, with per-(tokenUrl, clientId) in-memory caching
/// until the token expires.
/// </summary>
public interface IExternalTokenService
{
    Task<string> GetAccessTokenAsync(string tokenUrl, ApiClient client, CancellationToken ct);
}
