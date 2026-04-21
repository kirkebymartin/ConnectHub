using System.Security.Cryptography;
using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Common;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Commands;

public sealed record CreateApiClientCommand(CreateApiClientDto Dto) : IRequest<ApiClientSecretResponseDto>;

public sealed class CreateApiClientHandler(
    IConnectHubContext db,
    IPasswordHasher<ApiClient> hasher,
    IDataProtectionProvider protection)
    : IRequestHandler<CreateApiClientCommand, ApiClientSecretResponseDto>
{
    private readonly IDataProtector _protector = protection.CreateProtector(DataProtectionPurposes.ApiClientSecret);

    public async Task<ApiClientSecretResponseDto> Handle(CreateApiClientCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var clientId = string.IsNullOrWhiteSpace(dto.ClientId) ? GenerateId("chub_") : dto.ClientId!;
        var secret = GenerateSecret();

        var client = new ApiClient
        {
            MunicipalityId = dto.MunicipalityId,
            ApplicationSystemId = dto.ApplicationSystemId,
            ClientId = clientId,
            DisplayName = dto.DisplayName,
            AllowedScopes = dto.AllowedScopes,
            IsActive = true
        };
        client.ClientSecretHash = hasher.HashPassword(client, secret);
        client.EncryptedClientSecret = _protector.Protect(secret);

        db.ApiClients.Add(client);
        await db.SaveChangesAsync(ct);
        return new ApiClientSecretResponseDto(ApiClientMapper.Map(client), secret);
    }

    internal static string GenerateId(string prefix)
    {
        Span<byte> buf = stackalloc byte[12];
        RandomNumberGenerator.Fill(buf);
        return prefix + Convert.ToHexString(buf).ToLowerInvariant();
    }

    internal static string GenerateSecret()
    {
        Span<byte> buf = stackalloc byte[32];
        RandomNumberGenerator.Fill(buf);
        return Convert.ToBase64String(buf).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}

public sealed record RotateApiClientSecretCommand(Guid Id) : IRequest<ApiClientSecretResponseDto?>;

public sealed class RotateApiClientSecretHandler(
    IConnectHubContext db,
    IPasswordHasher<ApiClient> hasher,
    IDataProtectionProvider protection)
    : IRequestHandler<RotateApiClientSecretCommand, ApiClientSecretResponseDto?>
{
    private readonly IDataProtector _protector = protection.CreateProtector(DataProtectionPurposes.ApiClientSecret);

    public async Task<ApiClientSecretResponseDto?> Handle(RotateApiClientSecretCommand request, CancellationToken ct)
    {
        var client = await db.ApiClients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (client is null) return null;

        var secret = CreateApiClientHandler.GenerateSecret();
        client.ClientSecretHash = hasher.HashPassword(client, secret);
        client.EncryptedClientSecret = _protector.Protect(secret);
        await db.SaveChangesAsync(ct);
        return new ApiClientSecretResponseDto(ApiClientMapper.Map(client), secret);
    }
}

public sealed record UpdateApiClientCommand(Guid Id, UpdateApiClientDto Dto) : IRequest<ApiClientDto?>;

public sealed class UpdateApiClientHandler(IConnectHubContext db)
    : IRequestHandler<UpdateApiClientCommand, ApiClientDto?>
{
    public async Task<ApiClientDto?> Handle(UpdateApiClientCommand request, CancellationToken ct)
    {
        var client = await db.ApiClients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (client is null) return null;
        var dto = request.Dto;
        client.DisplayName = dto.DisplayName;
        client.ApplicationSystemId = dto.ApplicationSystemId;
        client.AllowedScopes = dto.AllowedScopes;
        client.IsActive = dto.IsActive;
        await db.SaveChangesAsync(ct);
        return ApiClientMapper.Map(client);
    }
}

public sealed record SetApiClientActiveCommand(Guid Id, bool IsActive) : IRequest<bool>;

public sealed class SetApiClientActiveHandler(IConnectHubContext db)
    : IRequestHandler<SetApiClientActiveCommand, bool>
{
    public async Task<bool> Handle(SetApiClientActiveCommand request, CancellationToken ct)
    {
        var client = await db.ApiClients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (client is null) return false;
        client.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public sealed record DeleteApiClientCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteApiClientHandler(IConnectHubContext db)
    : IRequestHandler<DeleteApiClientCommand, bool>
{
    public async Task<bool> Handle(DeleteApiClientCommand request, CancellationToken ct)
    {
        var client = await db.ApiClients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (client is null) return false;
        db.ApiClients.Remove(client);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
