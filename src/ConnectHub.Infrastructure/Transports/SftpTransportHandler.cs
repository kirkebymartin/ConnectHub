using System.Text;
using ConnectHub.Application.Transports;
using ConnectHub.Database.Entities;
using ConnectHub.Database.Enums;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using Renci.SshNet;

namespace ConnectHub.Infrastructure.Transports;

/// <summary>
/// Uploads the (possibly transformed) request body as a file on a remote SFTP
/// server. Each forward becomes a new file at <c>{TargetSftpPath}/{yyyyMMdd-HHmmss}-{shortId}.dat</c>.
/// Auth: private key takes precedence over password. Credentials are stored
/// encrypted on the connection and decrypted only at send time.
/// </summary>
public class SftpTransportHandler : ITransportHandler
{
    private readonly IDataProtector _protector;
    private readonly ILogger<SftpTransportHandler> _log;

    public SftpTransportHandler(IDataProtectionProvider protection, ILogger<SftpTransportHandler> log)
    {
        _protector = protection.CreateProtector(ExternalTokenService.DataProtectionPurpose);
        _log = log;
    }

    public TransportType Transport => TransportType.Sftp;

    public Task<TransportResponse> SendAsync(Connection connection, IntegrationFlow? flow, TransportRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(connection.TargetSftpHost))
            throw new InvalidOperationException($"Connection '{connection.Name}' is missing SFTP host.");
        if (string.IsNullOrWhiteSpace(connection.TargetSftpUsername))
            throw new InvalidOperationException($"Connection '{connection.Name}' is missing SFTP username.");

        var authMethods = BuildAuthMethods(connection);
        if (authMethods.Count == 0)
            throw new InvalidOperationException(
                $"Connection '{connection.Name}' needs either an SFTP password or a private key.");

        var port = connection.TargetSftpPort ?? 22;
        var info = new ConnectionInfo(
            connection.TargetSftpHost,
            port,
            connection.TargetSftpUsername,
            authMethods.ToArray());

        var remoteDir = string.IsNullOrWhiteSpace(connection.TargetSftpPath) ? "." : connection.TargetSftpPath!.TrimEnd('/');
        var filename = $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}".Substring(0, 32) + ".dat";
        var remotePath = $"{remoteDir}/{filename}";

        using var sftp = new SftpClient(info);
        sftp.Connect();
        try
        {
            EnsureRemoteDirectory(sftp, remoteDir);

            var bytes = Encoding.UTF8.GetBytes(request.Body ?? string.Empty);
            using var stream = new MemoryStream(bytes);
            sftp.UploadFile(stream, remotePath, canOverride: true);
            _log.LogInformation("SFTP upload → {Host}:{Port}{Path} ({Size} bytes)", info.Host, port, remotePath, bytes.Length);

            var body = System.Text.Json.JsonSerializer.Serialize(new { path = remotePath, size = bytes.Length });
            return Task.FromResult(new TransportResponse(200, body, "application/json"));
        }
        finally
        {
            sftp.Disconnect();
        }
    }

    private List<AuthenticationMethod> BuildAuthMethods(Connection conn)
    {
        var methods = new List<AuthenticationMethod>();
        var user = conn.TargetSftpUsername!;

        if (!string.IsNullOrWhiteSpace(conn.TargetSftpPrivateKeyEncrypted))
        {
            var keyPem = _protector.Unprotect(conn.TargetSftpPrivateKeyEncrypted);
            using var keyStream = new MemoryStream(Encoding.UTF8.GetBytes(keyPem));
            var keyFile = new PrivateKeyFile(keyStream);
            methods.Add(new PrivateKeyAuthenticationMethod(user, keyFile));
        }
        if (!string.IsNullOrWhiteSpace(conn.TargetSftpPasswordEncrypted))
        {
            var pwd = _protector.Unprotect(conn.TargetSftpPasswordEncrypted);
            methods.Add(new PasswordAuthenticationMethod(user, pwd));
        }
        return methods;
    }

    /// <summary>Creates <paramref name="path"/> and its parents if they don't exist.</summary>
    private static void EnsureRemoteDirectory(SftpClient sftp, string path)
    {
        if (path is "." or "/" or "") return;
        var segments = path.TrimStart('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        var current = path.StartsWith('/') ? "" : ".";
        foreach (var seg in segments)
        {
            current = current is "." ? seg : $"{current}/{seg}";
            var probe = current.StartsWith('/') || current.StartsWith('.') ? current : "/" + current;
            if (!sftp.Exists(probe))
                sftp.CreateDirectory(probe);
        }
    }
}
