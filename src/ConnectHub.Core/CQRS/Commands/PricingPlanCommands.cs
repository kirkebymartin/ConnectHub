using ConnectHub.Core.CQRS.Queries;
using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Commands;

public enum DeletePricingPlanResult { Deleted, NotFound, InUse }

public sealed record CreatePricingPlanCommand(CreatePricingPlanDto Dto) : IRequest<PricingPlanDto>;

public sealed class CreatePricingPlanHandler(IConnectHubContext db)
    : IRequestHandler<CreatePricingPlanCommand, PricingPlanDto>
{
    public async Task<PricingPlanDto> Handle(CreatePricingPlanCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var p = new PricingPlan
        {
            Name = dto.Name,
            Description = dto.Description,
            MinTransfers = dto.MinTransfers,
            MaxTransfers = dto.MaxTransfers,
            MonthlyPrice = dto.MonthlyPrice,
            YearlyPrice = dto.YearlyPrice,
            Currency = string.IsNullOrWhiteSpace(dto.Currency) ? "DKK" : dto.Currency.ToUpperInvariant(),
            IsActive = true
        };
        db.PricingPlans.Add(p);
        await db.SaveChangesAsync(ct);
        return PricingPlanMapper.Map(p, 0);
    }
}

public sealed record UpdatePricingPlanCommand(Guid Id, UpdatePricingPlanDto Dto) : IRequest<PricingPlanDto?>;

public sealed class UpdatePricingPlanHandler(IConnectHubContext db)
    : IRequestHandler<UpdatePricingPlanCommand, PricingPlanDto?>
{
    public async Task<PricingPlanDto?> Handle(UpdatePricingPlanCommand request, CancellationToken ct)
    {
        var p = await db.PricingPlans.FindAsync([request.Id], ct);
        if (p is null) return null;
        var dto = request.Dto;
        p.Name = dto.Name;
        p.Description = dto.Description;
        p.MinTransfers = dto.MinTransfers;
        p.MaxTransfers = dto.MaxTransfers;
        p.MonthlyPrice = dto.MonthlyPrice;
        p.YearlyPrice = dto.YearlyPrice;
        p.Currency = string.IsNullOrWhiteSpace(dto.Currency) ? p.Currency : dto.Currency.ToUpperInvariant();
        p.IsActive = dto.IsActive;
        await db.SaveChangesAsync(ct);

        var count = await db.Connections.IgnoreQueryFilters()
            .CountAsync(c => c.PricingPlanId == p.Id, ct);
        return PricingPlanMapper.Map(p, count);
    }
}

public sealed record DeletePricingPlanCommand(Guid Id) : IRequest<DeletePricingPlanResult>;

public sealed class DeletePricingPlanHandler(IConnectHubContext db)
    : IRequestHandler<DeletePricingPlanCommand, DeletePricingPlanResult>
{
    public async Task<DeletePricingPlanResult> Handle(DeletePricingPlanCommand request, CancellationToken ct)
    {
        var p = await db.PricingPlans.FindAsync([request.Id], ct);
        if (p is null) return DeletePricingPlanResult.NotFound;

        var inUse = await db.Connections.IgnoreQueryFilters()
            .AnyAsync(c => c.PricingPlanId == request.Id, ct);
        if (inUse) return DeletePricingPlanResult.InUse;

        db.PricingPlans.Remove(p);
        await db.SaveChangesAsync(ct);
        return DeletePricingPlanResult.Deleted;
    }
}
