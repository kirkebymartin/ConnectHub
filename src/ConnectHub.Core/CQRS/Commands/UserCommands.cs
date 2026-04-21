using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Common;
using ConnectHub.Database.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ConnectHub.Core.CQRS.Commands;

public enum UserCommandOutcome
{
    Ok,
    NotFound,
    InvalidMunicipality,
    ValidationFailed,
    /// <summary>
    /// Caller lacks permission for the request. Typical cases:
    /// MunicipalityAdmin targeting a user outside their tenant, or
    /// attempting to grant/modify the SystemAdmin role.
    /// </summary>
    Forbidden
}

public sealed record UserCommandResult(UserCommandOutcome Outcome, UserDto? User = null, string[]? Errors = null);

internal static class UserAuthorization
{
    public const string SystemAdminRole = "SystemAdmin";

    public static bool IsGrantingSystemAdmin(IEnumerable<string> roles) =>
        roles.Any(r => string.Equals(r, SystemAdminRole, StringComparison.Ordinal));
}

public sealed record CreateUserCommand(CreateUserDto Dto) : IRequest<UserCommandResult>;

public sealed class CreateUserHandler(
    UserManager<AppUser> users,
    RoleManager<AppRole> roles,
    IConnectHubContext db,
    ITenantContext tenant)
    : IRequestHandler<CreateUserCommand, UserCommandResult>
{
    public async Task<UserCommandResult> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var wantsSystemAdmin = UserAuthorization.IsGrantingSystemAdmin(dto.Roles);

        // MunicipalityAdmin may only provision users in their own tenant and
        // may never grant SystemAdmin.
        if (!tenant.IsSystemAdmin)
        {
            if (wantsSystemAdmin) return new UserCommandResult(UserCommandOutcome.Forbidden);
            if (tenant.MunicipalityId is not { } own) return new UserCommandResult(UserCommandOutcome.Forbidden);
            if (dto.MunicipalityId != own) return new UserCommandResult(UserCommandOutcome.Forbidden);
        }

        if (dto.MunicipalityId is { } mid &&
            !await db.Municipalities.IgnoreQueryFilters().AnyAsync(m => m.Id == mid, ct))
            return new UserCommandResult(UserCommandOutcome.InvalidMunicipality);

        var user = new AppUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            EmailConfirmed = true,
            DisplayName = dto.DisplayName,
            MunicipalityId = dto.MunicipalityId
        };
        var create = await users.CreateAsync(user, dto.Password);
        if (!create.Succeeded)
            return new UserCommandResult(UserCommandOutcome.ValidationFailed,
                Errors: create.Errors.Select(e => e.Description).ToArray());

        foreach (var role in dto.Roles.Distinct())
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new AppRole(role));
            await users.AddToRoleAsync(user, role);
        }

        var userRoles = await users.GetRolesAsync(user);
        string? muniName = null;
        if (user.MunicipalityId is { } mun)
            muniName = await db.Municipalities.IgnoreQueryFilters()
                .Where(m => m.Id == mun).Select(m => m.Name).FirstOrDefaultAsync(ct);

        return new UserCommandResult(UserCommandOutcome.Ok, new UserDto(
            user.Id, user.UserName ?? "", user.Email ?? "", user.DisplayName,
            user.MunicipalityId, muniName, userRoles.ToArray(),
            user.LockoutEnd is { } le && le > DateTimeOffset.UtcNow));
    }
}

public sealed record SetUserRolesCommand(Guid Id, string[] Roles) : IRequest<UserCommandResult>;

public sealed class SetUserRolesHandler(
    UserManager<AppUser> users,
    RoleManager<AppRole> roles,
    ITenantContext tenant)
    : IRequestHandler<SetUserRolesCommand, UserCommandResult>
{
    public async Task<UserCommandResult> Handle(SetUserRolesCommand request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(request.Id.ToString());
        if (user is null) return new UserCommandResult(UserCommandOutcome.NotFound);

        // MunicipalityAdmin may only touch users in their tenant, may not grant
        // SystemAdmin, and may not modify an existing SystemAdmin user.
        if (!tenant.IsSystemAdmin)
        {
            if (UserAuthorization.IsGrantingSystemAdmin(request.Roles))
                return new UserCommandResult(UserCommandOutcome.Forbidden);
            if (user.MunicipalityId != tenant.MunicipalityId)
                return new UserCommandResult(UserCommandOutcome.Forbidden);
            var current = await users.GetRolesAsync(user);
            if (UserAuthorization.IsGrantingSystemAdmin(current))
                return new UserCommandResult(UserCommandOutcome.Forbidden);
        }

        var existing = await users.GetRolesAsync(user);
        await users.RemoveFromRolesAsync(user, existing);

        foreach (var role in request.Roles.Distinct())
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new AppRole(role));
            await users.AddToRoleAsync(user, role);
        }
        return new UserCommandResult(UserCommandOutcome.Ok);
    }
}

public sealed record ResetUserPasswordCommand(Guid Id, string NewPassword) : IRequest<UserCommandResult>;

public sealed class ResetUserPasswordHandler(UserManager<AppUser> users, ITenantContext tenant)
    : IRequestHandler<ResetUserPasswordCommand, UserCommandResult>
{
    public async Task<UserCommandResult> Handle(ResetUserPasswordCommand request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(request.Id.ToString());
        if (user is null) return new UserCommandResult(UserCommandOutcome.NotFound);

        if (!await CanTargetAsync(user, users, tenant))
            return new UserCommandResult(UserCommandOutcome.Forbidden);

        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, request.NewPassword);
        return result.Succeeded
            ? new UserCommandResult(UserCommandOutcome.Ok)
            : new UserCommandResult(UserCommandOutcome.ValidationFailed,
                Errors: result.Errors.Select(e => e.Description).ToArray());
    }

    internal static async Task<bool> CanTargetAsync(AppUser user, UserManager<AppUser> users, ITenantContext tenant)
    {
        if (tenant.IsSystemAdmin) return true;
        if (user.MunicipalityId != tenant.MunicipalityId) return false;
        var existing = await users.GetRolesAsync(user);
        return !UserAuthorization.IsGrantingSystemAdmin(existing);
    }
}

public sealed record SetUserLockoutCommand(Guid Id, bool Disable) : IRequest<UserCommandResult>;

public sealed class SetUserLockoutHandler(UserManager<AppUser> users, ITenantContext tenant)
    : IRequestHandler<SetUserLockoutCommand, UserCommandResult>
{
    public async Task<UserCommandResult> Handle(SetUserLockoutCommand request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(request.Id.ToString());
        if (user is null) return new UserCommandResult(UserCommandOutcome.NotFound);

        if (!await ResetUserPasswordHandler.CanTargetAsync(user, users, tenant))
            return new UserCommandResult(UserCommandOutcome.Forbidden);

        if (request.Disable)
        {
            await users.SetLockoutEnabledAsync(user, true);
            await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        }
        else
        {
            await users.SetLockoutEndDateAsync(user, null);
        }
        return new UserCommandResult(UserCommandOutcome.Ok);
    }
}
