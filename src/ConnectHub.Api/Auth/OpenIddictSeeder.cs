using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace ConnectHub.Api.Auth;

/// <summary>
/// Upserts the OAuth clients that the admin SPA and any built-in service accounts
/// rely on. Runs on every startup so that permission changes in code propagate to
/// the database without a manual reset.
/// </summary>
public class OpenIddictSeeder : IHostedService
{
    private readonly IServiceProvider _sp;
    public OpenIddictSeeder(IServiceProvider sp) => _sp = sp;

    public async Task StartAsync(CancellationToken ct)
    {
        using var scope = _sp.CreateScope();
        var apps = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

        await Upsert(apps, new OpenIddictApplicationDescriptor
        {
            ClientId = "connecthub-admin-spa",
            ClientType = ClientTypes.Public,
            ConsentType = ConsentTypes.Implicit,
            DisplayName = "ConnectHub Admin SPA",
            RedirectUris = { new Uri("http://localhost:5173/oauth/callback") },
            PostLogoutRedirectUris = { new Uri("http://localhost:5173/") },
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.Password,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Email,
                Permissions.Scopes.Profile,
                Permissions.Scopes.Roles,
                Permissions.Prefixes.Scope + "api"
            },
            Requirements = { Requirements.Features.ProofKeyForCodeExchange }
        }, ct);

        await Upsert(apps, new OpenIddictApplicationDescriptor
        {
            ClientId = "connecthub-demo-service",
            ClientSecret = "demo-secret-change-me",
            ClientType = ClientTypes.Confidential,
            DisplayName = "ConnectHub Demo Service (client credentials)",
            Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "api"
            }
        }, ct);

        var scopeManager = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();
        if (await scopeManager.FindByNameAsync("api", ct) is null)
        {
            await scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = "api",
                DisplayName = "ConnectHub API access",
                Resources = { "connecthub-api" }
            }, ct);
        }
    }

    private static async Task Upsert(
        IOpenIddictApplicationManager apps,
        OpenIddictApplicationDescriptor descriptor,
        CancellationToken ct)
    {
        var existing = await apps.FindByClientIdAsync(descriptor.ClientId!, ct);
        if (existing is null)
        {
            await apps.CreateAsync(descriptor, ct);
            return;
        }
        await apps.PopulateAsync(existing, descriptor, ct);
        await apps.UpdateAsync(existing, descriptor.ClientSecret, ct);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
