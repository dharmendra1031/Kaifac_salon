using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Persistence.Seeding;

public static class OwnerPermissionSynchronizer
{
    public static async Task<int> SynchronizeAsync(
        KaifacSalonDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var ownerRoleIds = await dbContext.Roles
            .AsNoTracking()
            .Where(role =>
                role.Code == "OWNER" &&
                role.IsActive &&
                role.DeletedAtUtc == null)
            .Select(role => role.Id)
            .ToArrayAsync(cancellationToken);

        if (ownerRoleIds.Length == 0)
        {
            return 0;
        }

        var permissionIds = await dbContext.Permissions
            .AsNoTracking()
            .Where(permission =>
                permission.IsActive &&
                permission.DeletedAtUtc == null)
            .Select(permission => permission.Id)
            .ToArrayAsync(cancellationToken);

        if (permissionIds.Length == 0)
        {
            return 0;
        }

        var ownerRoleIdSet = ownerRoleIds.ToHashSet();
        var permissionIdSet = permissionIds.ToHashSet();
        var existingAssignments = await dbContext.RolePermissions
            .AsNoTracking()
            .Where(assignment =>
                ownerRoleIdSet.Contains(assignment.RoleId) &&
                permissionIdSet.Contains(assignment.PermissionId))
            .Select(assignment => new
            {
                assignment.RoleId,
                assignment.PermissionId
            })
            .ToListAsync(cancellationToken);

        var existingKeys = existingAssignments
            .Select(assignment => (assignment.RoleId, assignment.PermissionId))
            .ToHashSet();

        var added = 0;
        foreach (var roleId in ownerRoleIds)
        {
            foreach (var permissionId in permissionIds)
            {
                if (!existingKeys.Add((roleId, permissionId)))
                {
                    continue;
                }

                dbContext.RolePermissions.Add(new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = permissionId
                });
                added++;
            }
        }

        if (added > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return added;
    }
}
