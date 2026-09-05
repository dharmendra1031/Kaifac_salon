using Salon.Application.Features.Administration;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    private static readonly string[] RequiredConsolePermissions =
    [
        AdministrationPermissionCodes.UsersView,
        AdministrationPermissionCodes.UsersManage,
        AdministrationPermissionCodes.RolesManage,
        AdministrationPermissionCodes.BranchesView,
        AdministrationPermissionCodes.BranchesManage,
        AdministrationPermissionCodes.CurrencyManage,
        AdministrationPermissionCodes.TaxManage,
        AdministrationPermissionCodes.PaymentsManage,
        AdministrationPermissionCodes.LanguagesManage,
        AdministrationPermissionCodes.BranchSettingsManage,
        FoundationSettingsPermissionCodes.NotificationTemplatesManage
    ];

    private async Task EnsureRoleCanBeActivatedAsync(
        AdministrationScope scope,
        long roleId,
        CancellationToken cancellationToken)
    {
        var roleState = await _dbContext.Roles.AsNoTracking()
            .Where(role => role.Id == roleId &&
                           role.SalonId == scope.SalonId &&
                           role.DeletedAtUtc == null)
            .Select(role => new { HasPermissions = role.Permissions.Any() })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AdministrationNotFoundException("Role was not found.");

        if (!roleState.HasPermissions)
        {
            throw new AdministrationConflictException(
                "Assign at least one permission before activating this role.");
        }
    }

    private async Task EnsureRoleUpdateKeepsCurrentAdminAccessAsync(
        AdministrationScope scope,
        UpdateAdministrationRoleCommand command,
        CancellationToken cancellationToken)
    {
        var assignedToCurrentUser = await _dbContext.UserRoleAssignments.AsNoTracking().AnyAsync(
            assignment => assignment.UserId == scope.UserId &&
                          assignment.SalonId == scope.SalonId &&
                          assignment.RoleId == command.Id &&
                          assignment.IsActive &&
                          assignment.ScopeType == AdministrationScopeTypes.Salon &&
                          assignment.ScopeId == scope.SalonId,
            cancellationToken);
        if (!assignedToCurrentUser)
            return;

        var desiredPermissionCodes = await _dbContext.Permissions.AsNoTracking()
            .Where(permission => command.PermissionIds.Contains(permission.Id) &&
                                 permission.IsActive &&
                                 permission.DeletedAtUtc == null)
            .Select(permission => permission.Code)
            .ToListAsync(cancellationToken);

        var otherRolePermissionCodes = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking()
                on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId &&
                  assignment.SalonId == scope.SalonId &&
                  assignment.RoleId != command.Id &&
                  assignment.IsActive &&
                  assignment.ScopeType == AdministrationScopeTypes.Salon &&
                  assignment.ScopeId == scope.SalonId &&
                  role.SalonId == scope.SalonId &&
                  role.IsActive &&
                  role.DeletedAtUtc == null &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select permission.Code)
            .Distinct()
            .ToListAsync(cancellationToken);

        var effectivePermissions = desiredPermissionCodes
            .Concat(otherRolePermissionCodes)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingPermissions = RequiredConsolePermissions
            .Where(permission => !effectivePermissions.Contains(permission))
            .ToArray();
        if (missingPermissions.Length > 0)
        {
            throw new AdministrationConflictException(
                $"This role update would remove your own Administration Console access. Missing permissions: {string.Join(", ", missingPermissions)}.");
        }
    }
}
