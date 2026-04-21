using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Commands;

public sealed record CreateApplicationSystemCommand(CreateApplicationSystemDto Dto)
    : IRequest<ApplicationSystemDto>;

public sealed class CreateApplicationSystemHandler(IConnectHubContext db)
    : IRequestHandler<CreateApplicationSystemCommand, ApplicationSystemDto>
{
    public async Task<ApplicationSystemDto> Handle(CreateApplicationSystemCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var a = new ApplicationSystem
        {
            Name = dto.Name,
            Description = dto.Description,
            Vendor = dto.Vendor,
            DefaultTransport = dto.DefaultTransport,
            DefaultAuthMethod = dto.DefaultAuthMethod,
            DefaultBaseUrl = dto.DefaultBaseUrl,
            IsSystemDefined = false
        };
        db.ApplicationSystems.Add(a);
        await db.SaveChangesAsync(ct);
        return ApplicationSystemMapper.Map(a);
    }
}

public sealed record UpdateApplicationSystemCommand(Guid Id, UpdateApplicationSystemDto Dto)
    : IRequest<ApplicationSystemDto?>;

public sealed class UpdateApplicationSystemHandler(IConnectHubContext db)
    : IRequestHandler<UpdateApplicationSystemCommand, ApplicationSystemDto?>
{
    public async Task<ApplicationSystemDto?> Handle(UpdateApplicationSystemCommand request, CancellationToken ct)
    {
        var a = await db.ApplicationSystems.FindAsync(new object[] { request.Id }, ct);
        if (a is null) return null;

        var dto = request.Dto;
        a.Name = dto.Name;
        a.Description = dto.Description;
        a.Vendor = dto.Vendor;
        a.DefaultTransport = dto.DefaultTransport;
        a.DefaultAuthMethod = dto.DefaultAuthMethod;
        a.DefaultBaseUrl = dto.DefaultBaseUrl;
        await db.SaveChangesAsync(ct);
        return ApplicationSystemMapper.Map(a);
    }
}

/// <summary>Result shape used to distinguish "not found" from business-rule refusal.</summary>
public enum DeleteApplicationSystemResult { Deleted, NotFound, BuiltIn, InUse }

public sealed record DeleteApplicationSystemCommand(Guid Id) : IRequest<DeleteApplicationSystemResult>;

public sealed class DeleteApplicationSystemHandler(IConnectHubContext db)
    : IRequestHandler<DeleteApplicationSystemCommand, DeleteApplicationSystemResult>
{
    public async Task<DeleteApplicationSystemResult> Handle(DeleteApplicationSystemCommand request, CancellationToken ct)
    {
        var a = await db.ApplicationSystems.FindAsync(new object[] { request.Id }, ct);
        if (a is null) return DeleteApplicationSystemResult.NotFound;
        if (a.IsSystemDefined) return DeleteApplicationSystemResult.BuiltIn;

        var inUse = await db.Connections.IgnoreQueryFilters().AnyAsync(
            c => c.SourceApplicationSystemId == request.Id || c.TargetApplicationSystemId == request.Id, ct);
        if (inUse) return DeleteApplicationSystemResult.InUse;

        db.ApplicationSystems.Remove(a);
        await db.SaveChangesAsync(ct);
        return DeleteApplicationSystemResult.Deleted;
    }
}
