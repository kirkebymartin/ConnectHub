using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Common;
using ConnectHub.Database.Entities;
using ConnectHub.Database.Enums;
using MediatR;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Commands;

public enum ConnectionCommandOutcome { Ok, NotFound, Forbidden, InvalidApiClient }

public sealed record ConnectionCommandResult(ConnectionCommandOutcome Outcome, ConnectionDto? Connection);

public sealed record CreateConnectionCommand(CreateConnectionDto Dto) : IRequest<ConnectionCommandResult>;

public sealed class CreateConnectionHandler(
    IConnectHubContext db,
    ITenantContext tenant,
    IDataProtectionProvider protection,
    IMediator mediator)
    : IRequestHandler<CreateConnectionCommand, ConnectionCommandResult>
{
    private readonly IDataProtector _protector = protection.CreateProtector(DataProtectionPurposes.ApiClientSecret);

    public async Task<ConnectionCommandResult> Handle(CreateConnectionCommand request, CancellationToken ct)
    {
        var dto = request.Dto;

        if (!tenant.IsSystemAdmin && tenant.MunicipalityId != dto.MunicipalityId)
            return new ConnectionCommandResult(ConnectionCommandOutcome.Forbidden, null);

        if (!await ApiClientValidator.BelongToMunicipality(db, dto.MunicipalityId,
                dto.SourceApiClientId, dto.TargetApiClientId, ct))
            return new ConnectionCommandResult(ConnectionCommandOutcome.InvalidApiClient, null);

        var c = new Connection
        {
            MunicipalityId = dto.MunicipalityId,
            Name = dto.Name,
            Description = dto.Description,
            Status = ConnectionStatus.Draft,
            SourceApplicationSystemId = dto.SourceApplicationSystemId,
            SourceTransport = dto.SourceTransport,
            SourceApiClientId = dto.SourceApiClientId,
            TargetApplicationSystemId = dto.TargetApplicationSystemId,
            TargetTransport = dto.TargetTransport,
            TargetBaseUrl = dto.TargetBaseUrl,
            TargetApiClientId = dto.TargetApiClientId,
            TargetTokenUrl = dto.TargetTokenUrl,
            PricingPlanId = dto.PricingPlanId,
            BillingPeriod = dto.BillingPeriod
        };
        SftpApplier.Apply(c, dto.TargetSftp, _protector, isCreate: true);

        db.Connections.Add(c);
        await db.SaveChangesAsync(ct);

        // Reload with navigations for the DTO projection.
        var loaded = await mediator.Send(new GetConnectionQuery(c.Id), ct);
        return new ConnectionCommandResult(ConnectionCommandOutcome.Ok, loaded);
    }
}

public sealed record UpdateConnectionCommand(Guid Id, UpdateConnectionDto Dto) : IRequest<ConnectionCommandResult>;

public sealed class UpdateConnectionHandler(
    IConnectHubContext db,
    IDataProtectionProvider protection,
    IMediator mediator)
    : IRequestHandler<UpdateConnectionCommand, ConnectionCommandResult>
{
    private readonly IDataProtector _protector = protection.CreateProtector(DataProtectionPurposes.ApiClientSecret);

    public async Task<ConnectionCommandResult> Handle(UpdateConnectionCommand request, CancellationToken ct)
    {
        var c = await db.Connections.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (c is null) return new ConnectionCommandResult(ConnectionCommandOutcome.NotFound, null);

        var dto = request.Dto;
        if (!await ApiClientValidator.BelongToMunicipality(db, c.MunicipalityId,
                dto.SourceApiClientId, dto.TargetApiClientId, ct))
            return new ConnectionCommandResult(ConnectionCommandOutcome.InvalidApiClient, null);

        c.Name = dto.Name;
        c.Description = dto.Description;
        c.SourceApplicationSystemId = dto.SourceApplicationSystemId;
        c.SourceTransport = dto.SourceTransport;
        c.SourceApiClientId = dto.SourceApiClientId;
        c.TargetApplicationSystemId = dto.TargetApplicationSystemId;
        c.TargetTransport = dto.TargetTransport;
        c.TargetBaseUrl = dto.TargetBaseUrl;
        c.TargetApiClientId = dto.TargetApiClientId;
        c.TargetTokenUrl = dto.TargetTokenUrl;
        c.PricingPlanId = dto.PricingPlanId;
        c.BillingPeriod = dto.BillingPeriod;
        SftpApplier.Apply(c, dto.TargetSftp, _protector, isCreate: false);
        await db.SaveChangesAsync(ct);

        var loaded = await mediator.Send(new GetConnectionQuery(c.Id), ct);
        return new ConnectionCommandResult(ConnectionCommandOutcome.Ok, loaded);
    }
}

public sealed record DeleteConnectionCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteConnectionHandler(IConnectHubContext db)
    : IRequestHandler<DeleteConnectionCommand, bool>
{
    public async Task<bool> Handle(DeleteConnectionCommand request, CancellationToken ct)
    {
        var c = await db.Connections.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (c is null) return false;
        db.Connections.Remove(c);
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public sealed record ActivateConnectionCommand(Guid Id) : IRequest<bool>;

public sealed class ActivateConnectionHandler(IConnectHubContext db)
    : IRequestHandler<ActivateConnectionCommand, bool>
{
    public async Task<bool> Handle(ActivateConnectionCommand request, CancellationToken ct)
    {
        var c = await db.Connections.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (c is null) return false;
        c.Status = ConnectionStatus.Active;
        await db.SaveChangesAsync(ct);
        return true;
    }
}

// --- Flow commands --------------------------------------------------------

public sealed record AddIntegrationFlowCommand(Guid ConnectionId, CreateIntegrationFlowDto Dto)
    : IRequest<IntegrationFlowDto?>;

public sealed class AddIntegrationFlowHandler(IConnectHubContext db)
    : IRequestHandler<AddIntegrationFlowCommand, IntegrationFlowDto?>
{
    public async Task<IntegrationFlowDto?> Handle(AddIntegrationFlowCommand request, CancellationToken ct)
    {
        if (request.Dto.ConnectionId != request.ConnectionId) return null;
        var exists = await db.Connections.AnyAsync(c => c.Id == request.ConnectionId, ct);
        if (!exists) return null;

        var dto = request.Dto;
        var f = new IntegrationFlow
        {
            ConnectionId = request.ConnectionId,
            Name = dto.Name,
            SourcePath = dto.SourcePath,
            SourceMethod = dto.SourceMethod,
            TargetPath = dto.TargetPath,
            TargetMethod = dto.TargetMethod,
            TransformJson = dto.TransformJson,
            IsEnabled = dto.IsEnabled
        };
        db.IntegrationFlows.Add(f);
        await db.SaveChangesAsync(ct);
        return FlowMapper.Map(f);
    }
}

public sealed record UpdateIntegrationFlowCommand(Guid ConnectionId, Guid FlowId, UpdateIntegrationFlowDto Dto)
    : IRequest<IntegrationFlowDto?>;

public sealed class UpdateIntegrationFlowHandler(IConnectHubContext db)
    : IRequestHandler<UpdateIntegrationFlowCommand, IntegrationFlowDto?>
{
    public async Task<IntegrationFlowDto?> Handle(UpdateIntegrationFlowCommand request, CancellationToken ct)
    {
        var f = await db.IntegrationFlows.FirstOrDefaultAsync(
            x => x.Id == request.FlowId && x.ConnectionId == request.ConnectionId, ct);
        if (f is null) return null;

        var dto = request.Dto;
        f.Name = dto.Name;
        f.SourcePath = dto.SourcePath;
        f.SourceMethod = dto.SourceMethod;
        f.TargetPath = dto.TargetPath;
        f.TargetMethod = dto.TargetMethod;
        f.TransformJson = dto.TransformJson;
        f.IsEnabled = dto.IsEnabled;
        await db.SaveChangesAsync(ct);
        return FlowMapper.Map(f);
    }
}

public sealed record DeleteIntegrationFlowCommand(Guid ConnectionId, Guid FlowId) : IRequest<bool>;

public sealed class DeleteIntegrationFlowHandler(IConnectHubContext db)
    : IRequestHandler<DeleteIntegrationFlowCommand, bool>
{
    public async Task<bool> Handle(DeleteIntegrationFlowCommand request, CancellationToken ct)
    {
        var f = await db.IntegrationFlows.FirstOrDefaultAsync(
            x => x.Id == request.FlowId && x.ConnectionId == request.ConnectionId, ct);
        if (f is null) return false;
        db.IntegrationFlows.Remove(f);
        await db.SaveChangesAsync(ct);
        return true;
    }
}

// --- Helpers --------------------------------------------------------------

internal static class ApiClientValidator
{
    public static async Task<bool> BelongToMunicipality(IConnectHubContext db, Guid municipalityId,
        Guid? sourceId, Guid? targetId, CancellationToken ct)
    {
        foreach (var id in new[] { sourceId, targetId })
        {
            if (id is null) continue;
            var owned = await db.ApiClients.IgnoreQueryFilters()
                .AnyAsync(c => c.Id == id && c.MunicipalityId == municipalityId, ct);
            if (!owned) return false;
        }
        return true;
    }
}

internal static class SftpApplier
{
    public static void Apply(Connection c, SftpConfigInputDto? dto, IDataProtector protector, bool isCreate)
    {
        if (dto is null) return;
        c.TargetSftpHost = dto.Host;
        c.TargetSftpPort = dto.Port;
        c.TargetSftpPath = dto.Path;
        c.TargetSftpUsername = dto.Username;
        if (!string.IsNullOrEmpty(dto.Password))
            c.TargetSftpPasswordEncrypted = protector.Protect(dto.Password);
        else if (isCreate)
            c.TargetSftpPasswordEncrypted = null;
        if (!string.IsNullOrEmpty(dto.PrivateKey))
            c.TargetSftpPrivateKeyEncrypted = protector.Protect(dto.PrivateKey);
        else if (isCreate)
            c.TargetSftpPrivateKeyEncrypted = null;
    }
}

internal static class FlowMapper
{
    public static IntegrationFlowDto Map(IntegrationFlow f) => new(
        f.Id, f.ConnectionId, f.Name, f.SourcePath, f.SourceMethod,
        f.TargetPath, f.TargetMethod, f.TransformJson, f.IsEnabled);
}
