using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Common;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Queries;

public sealed record GetCurrentUserQuery(Guid UserId) : IRequest<CurrentUserDto?>;

public sealed class GetCurrentUserHandler(UserManager<AppUser> users, IConnectHubContext db)
    : IRequestHandler<GetCurrentUserQuery, CurrentUserDto?>
{
    public async Task<CurrentUserDto?> Handle(GetCurrentUserQuery request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(request.UserId.ToString());
        if (user is null) return null;

        var roles = await users.GetRolesAsync(user);
        string? muniName = null;
        if (user.MunicipalityId is { } mid)
            muniName = await db.Municipalities.IgnoreQueryFilters()
                .Where(m => m.Id == mid)
                .Select(m => m.Name)
                .FirstOrDefaultAsync(ct);

        return new CurrentUserDto(
            user.Id, user.UserName ?? "", user.Email ?? "", user.DisplayName,
            user.MunicipalityId, muniName, roles.ToArray());
    }
}

public sealed record ListUsersQuery : IRequest<IReadOnlyList<UserDto>>;

public sealed class ListUsersHandler(
    UserManager<AppUser> users,
    IConnectHubContext db,
    ITenantContext tenant)
    : IRequestHandler<ListUsersQuery, IReadOnlyList<UserDto>>
{
    public async Task<IReadOnlyList<UserDto>> Handle(ListUsersQuery request, CancellationToken ct)
    {
        var q = users.Users.AsQueryable();
        if (!tenant.IsSystemAdmin && tenant.MunicipalityId is { } mid)
            q = q.Where(u => u.MunicipalityId == mid);

        var list = await q.OrderBy(u => u.UserName).ToListAsync(ct);
        var munLookup = await db.Municipalities
            .Where(m => list.Select(u => u.MunicipalityId).Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name, ct);

        var result = new List<UserDto>(list.Count);
        foreach (var u in list)
        {
            var roles = await users.GetRolesAsync(u);
            result.Add(new UserDto(
                u.Id,
                u.UserName ?? "",
                u.Email ?? "",
                u.DisplayName,
                u.MunicipalityId,
                u.MunicipalityId is { } m && munLookup.TryGetValue(m, out var name) ? name : null,
                roles.ToArray(),
                u.LockoutEnd is { } le && le > DateTimeOffset.UtcNow));
        }
        return result;
    }
}
