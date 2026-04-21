using ConnectHub.Api.Auth;
using ConnectHub.Application.Services;
using ConnectHub.Application.Transports;
using ConnectHub.Database.Common;
using ConnectHub.Database.Entities;
using ConnectHub.Database;
using ConnectHub.Infrastructure.Transports;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Quartz;
using static OpenIddict.Abstractions.OpenIddictConstants;

var builder = WebApplication.CreateBuilder(args);

// --- Reverse-proxy awareness + persistent Data Protection keys ----------
// In production the app sits behind Caddy. We trust X-Forwarded-* so
// OpenIddict mints tokens with the correct (HTTPS) issuer, and persist
// Data Protection keys to a volume so encrypted secrets survive restarts.
builder.Services.Configure<ForwardedHeadersOptions>(opt =>
{
    opt.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    opt.KnownNetworks.Clear();
    opt.KnownProxies.Clear();
});
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    Directory.CreateDirectory(keysPath);
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
        .SetApplicationName("ConnectHub");
}

// --- EF Core + Identity --------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("ConnectHub")
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=ConnectHub;Trusted_Connection=True;TrustServerCertificate=True;";

builder.Services.AddDbContext<ConnectHubDbContext>(opt =>
{
    opt.UseSqlServer(connectionString, sql => sql.MigrationsAssembly("ConnectHub.Database"));
    opt.UseOpenIddict();
});
builder.Services.AddScoped<IConnectHubContext>(sp => sp.GetRequiredService<ConnectHubDbContext>());

builder.Services.AddIdentity<AppUser, AppRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ConnectHubDbContext>()
    .AddDefaultTokenProviders();

builder.Services.Configure<IdentityOptions>(options =>
{
    options.ClaimsIdentity.UserNameClaimType = Claims.Name;
    options.ClaimsIdentity.UserIdClaimType = Claims.Subject;
    options.ClaimsIdentity.RoleClaimType = Claims.Role;
});

// --- Multi-tenancy context ----------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, CurrentTenantContext>();

// --- PASETO -------------------------------------------------------------
builder.Services.Configure<PasetoOptions>(builder.Configuration.GetSection("Paseto"));
builder.Services.AddSingleton<IPasetoTokenService, PasetoTokenService>();
builder.Services.AddScoped<IPasswordHasher<ApiClient>, PasswordHasher<ApiClient>>();

// --- MediatR (CQRS handlers live in ConnectHub.Core) --------------------
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(ConnectHub.Core.CQRS.Queries.ListMunicipalitiesQuery).Assembly));

// --- Broker engine + transports ----------------------------------------
builder.Services.AddHttpClient("broker");
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IBrokerEngine, BrokerEngine>();
builder.Services.AddScoped<IExternalTokenService, ExternalTokenService>();
builder.Services.AddScoped<ITransportHandler, RestJsonTransportHandler>();
builder.Services.AddScoped<ITransportHandler, WebhookSendTransportHandler>();
builder.Services.AddScoped<ITransportHandler, SftpTransportHandler>();
builder.Services.AddScoped<ITransportHandlerRegistry, TransportHandlerRegistry>();

// --- Quartz (required by OpenIddict background jobs) --------------------
builder.Services.AddQuartz(opt =>
{
    opt.UseSimpleTypeLoader();
    opt.UseInMemoryStore();
});
builder.Services.AddQuartzHostedService(opt => opt.WaitForJobsToComplete = true);

// --- OpenIddict ---------------------------------------------------------
builder.Services.AddOpenIddict()
    .AddCore(opt =>
    {
        opt.UseEntityFrameworkCore().UseDbContext<ConnectHubDbContext>();
        opt.UseQuartz();
    })
    .AddServer(opt =>
    {
        opt.SetAuthorizationEndpointUris("/connect/authorize")
           .SetTokenEndpointUris("/connect/token")
           .SetUserInfoEndpointUris("/connect/userinfo")
           .SetEndSessionEndpointUris("/connect/logout");

        opt.AllowAuthorizationCodeFlow()
           .AllowRefreshTokenFlow()
           .AllowClientCredentialsFlow()
           .AllowPasswordFlow();

        opt.RegisterScopes(Scopes.Email, Scopes.Profile, Scopes.Roles, "api");
        opt.RequireProofKeyForCodeExchange();

        // Dev-only: use ephemeral signing/encryption certs. Replace with X509 in production.
        opt.AddDevelopmentEncryptionCertificate()
           .AddDevelopmentSigningCertificate();

        opt.UseAspNetCore()
           .EnableAuthorizationEndpointPassthrough()
           .EnableTokenEndpointPassthrough()
           .EnableUserInfoEndpointPassthrough()
           .EnableEndSessionEndpointPassthrough()
           .DisableTransportSecurityRequirement();
    })
    .AddValidation(opt =>
    {
        opt.UseLocalServer();
        opt.UseAspNetCore();
    });

builder.Services.AddAuthentication()
    .AddScheme<PasetoAuthenticationOptions, PasetoAuthenticationHandler>(PasetoAuthDefaults.Scheme, _ => { });

builder.Services.AddAuthorization();

// --- MVC / Swagger / CORS ----------------------------------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

const string CorsPolicy = "SpaDev";
builder.Services.AddCors(o => o.AddPolicy(CorsPolicy, p => p
    .WithOrigins("http://localhost:5173", "http://localhost:4173")
    .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

// --- Seeders ------------------------------------------------------------
builder.Services.AddHostedService<OpenIddictSeeder>();
builder.Services.AddHostedService<DatabaseSeeder>();

var app = builder.Build();

// Apply migrations before any IHostedService runs — otherwise OpenIddictSeeder
// queries OpenIddict tables that don't exist yet.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ConnectHubDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Must run before any middleware that builds URLs (OpenIddict, auth).
app.UseForwardedHeaders();

app.UseCors(CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
