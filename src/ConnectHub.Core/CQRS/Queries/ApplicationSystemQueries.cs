using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record ListApplicationSystemsQuery : IRequest<IReadOnlyList<ApplicationSystemDto>>;

public sealed class ListApplicationSystemsHandler(IConnectHubContext db)
    : IRequestHandler<ListApplicationSystemsQuery, IReadOnlyList<ApplicationSystemDto>>
{
    public async Task<IReadOnlyList<ApplicationSystemDto>> Handle(ListApplicationSystemsQuery request, CancellationToken ct) =>
        await db.ApplicationSystems
            .OrderBy(a => a.Name)
            .Select(a => new ApplicationSystemDto(a.Id, a.Name, a.Description, a.Vendor,
                a.DefaultTransport, a.DefaultAuthMethod, a.DefaultBaseUrl, a.IsSystemDefined))
            .ToListAsync(ct);
}

public sealed record GetApplicationSystemQuery(Guid Id) : IRequest<ApplicationSystemDto?>;

public sealed class GetApplicationSystemHandler(IConnectHubContext db)
    : IRequestHandler<GetApplicationSystemQuery, ApplicationSystemDto?>
{
    public async Task<ApplicationSystemDto?> Handle(GetApplicationSystemQuery request, CancellationToken ct)
    {
        var a = await db.ApplicationSystems.FindAsync([request.Id], ct);
        return a is null ? null
            : new ApplicationSystemDto(a.Id, a.Name, a.Description, a.Vendor,
                a.DefaultTransport, a.DefaultAuthMethod, a.DefaultBaseUrl, a.IsSystemDefined);
    }
}

internal static class ApplicationSystemMapper
{
    public static ApplicationSystemDto Map(ApplicationSystem a) => new(
        a.Id, a.Name, a.Description, a.Vendor, a.DefaultTransport, a.DefaultAuthMethod,
        a.DefaultBaseUrl, a.IsSystemDefined);
}
