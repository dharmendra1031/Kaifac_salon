using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    public async Task<AdministrationRoleResult> CreateRoleAsync(
        CreateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.RolesManage, cancellationToken);
        var permissionIds = await ValidatePermissionIdsAsync(command.PermissionIds, cancellationToken);
        var role = new Role
        {
            SalonId = scope.SalonId,
            Code = NormalizeCode(command.Code),
            Name = NormalizeRequired(command.Name),
            Description = NormalizeOptional(command.Description),
            CreatedByUserId = scope.UserId
        };
        _dbContext.Roles.Add(role);
        _dbContext.RolePermissions.AddRange(permissionIds.Select(id => new RolePermission
        {
            RoleId = role.Id,
            PermissionId = id
        }));
        AddAudit(scope, scope.BranchId, "ROLE_CREATED", nameof(Role), role.Id,
            new { role.Code, PermissionCount = permissionIds.Count });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetRoleResultAsync(scope.SalonId, role.Id, cancellationToken);
    }

    public async Task<AdministrationRoleResult> UpdateRoleAsync(
        UpdateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.RolesManage, cancellationToken);
        await EnsureRoleUpdateKeepsCurrentAdminAccessAsync(scope, command, cancellationToken);

        var role = await _dbContext.Roles
            .Include(item => item.Permissions)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new AdministrationNotFoundException("Role was not found.");
        if (string.Equals(role.Code, "OWNER", StringComparison.OrdinalIgnoreCase))
            throw new AdministrationConflictException("The system OWNER role cannot be edited.");

        EnsureVersion(role.VersionNumber, command.VersionNumber);
        var desired = await ValidatePermissionIdsAsync(command.PermissionIds, cancellationToken);
        SetOriginalVersion(role, command.VersionNumber);
        role.Name = NormalizeRequired(command.Name);
        role.Description = NormalizeOptional(command.Description);
        role.UpdatedByUserId = scope.UserId;

        var existing = role.Permissions.Select(item => item.PermissionId).ToHashSet();
        _dbContext.RolePermissions.RemoveRange(
            role.Permissions.Where(item => !desired.Contains(item.PermissionId)));
        _dbContext.RolePermissions.AddRange(
            desired.Where(id => !existing.Contains(id)).Select(id => new RolePermission
            {
                RoleId = role.Id,
                PermissionId = id
            }));

        AddAudit(scope, scope.BranchId, "ROLE_UPDATED", nameof(Role), role.Id,
            new { role.Code, PermissionCount = desired.Count });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetRoleResultAsync(scope.SalonId, role.Id, cancellationToken);
    }

    public async Task<AdministrationRoleResult> ChangeRoleStatusAsync(
        ChangeAdministrationRoleStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.RolesManage, cancellationToken);
        if (command.IsActive)
            await EnsureRoleCanBeActivatedAsync(scope, command.Id, cancellationToken);

        var role = await _dbContext.Roles.SingleOrDefaultAsync(
            item => item.Id == command.Id &&
                    item.SalonId == scope.SalonId &&
                    item.DeletedAtUtc == null,
            cancellationToken)
            ?? throw new AdministrationNotFoundException("Role was not found.");
        if (string.Equals(role.Code, "OWNER", StringComparison.OrdinalIgnoreCase))
            throw new AdministrationConflictException("The system OWNER role cannot be deactivated.");

        EnsureVersion(role.VersionNumber, command.VersionNumber);
        if (!command.IsActive && await _dbContext.UserRoleAssignments.AsNoTracking().AnyAsync(
                item => item.RoleId == role.Id && item.IsActive,
                cancellationToken))
        {
            throw new AdministrationConflictException(
                "Remove active user assignments before deactivating this role.");
        }

        SetOriginalVersion(role, command.VersionNumber);
        role.IsActive = command.IsActive;
        role.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId,
            command.IsActive ? "ROLE_ACTIVATED" : "ROLE_DEACTIVATED",
            nameof(Role), role.Id, new { role.Code });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetRoleResultAsync(scope.SalonId, role.Id, cancellationToken);
    }
}
