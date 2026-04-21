using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace ConnectHub.Database;

/// <summary>
/// Design-time factory consulted by <c>dotnet ef</c> when it can't successfully
/// spin up the Api host (e.g. when <c>--startup-project</c> isn't passed, or the
/// host fails to build). Resolves the connection string from
/// <list type="number">
///   <item><c>CONNECTHUB_DB</c> environment variable</item>
///   <item><c>ConnectionStrings:ConnectHub</c> in <c>src/ConnectHub.Api/appsettings.Development.json</c></item>
///   <item>A local-dev fallback pointing at the Dockered SQL Server</item>
/// </list>
/// </summary>
public class ConnectHubDbContextFactory : IDesignTimeDbContextFactory<ConnectHubDbContext>
{
    public ConnectHubDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("CONNECTHUB_DB")
            ?? TryReadFromApiAppsettings()
            ?? "Server=localhost;Database=ConnectHub;User Id=sa;Password=S0me_Passw0rd;TrustServerCertificate=True;Encrypt=False;";

        var options = new DbContextOptionsBuilder<ConnectHubDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(ConnectHubDbContext).Assembly.GetName().Name))
            .UseOpenIddict()
            .Options;

        return new ConnectHubDbContext(options);
    }

    private static string? TryReadFromApiAppsettings()
    {
        // Walk upward from the tool's working directory until we find ConnectHub.sln,
        // then load settings from src/ConnectHub.Api. Works whether `dotnet ef` is
        // invoked from the repo root, src/, or the Database project directory.
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ConnectHub.sln"))
                               && !Directory.Exists(Path.Combine(dir.FullName, "src", "ConnectHub.Api")))
        {
            dir = dir.Parent;
        }
        if (dir is null) return null;

        var apiDir = Directory.Exists(Path.Combine(dir.FullName, "src", "ConnectHub.Api"))
            ? Path.Combine(dir.FullName, "src", "ConnectHub.Api")
            : Path.Combine(dir.FullName, "ConnectHub.Api");
        if (!Directory.Exists(apiDir)) return null;

        var config = new ConfigurationBuilder()
            .SetBasePath(apiDir)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        return config.GetConnectionString("ConnectHub");
    }
}
