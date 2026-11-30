using Salon.Domain.Entities;
using Salon.Application.Common.Security;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Persistence.Seeding;

public static class OwnerPermissionSynchronizer
{
    public static async Task<int> SynchronizeAsync(
        SalonDbContext dbContext,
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

        var permissionRows = await dbContext.Permissions
            .AsNoTracking()
            .Where(permission =>
                permission.IsActive &&
                permission.DeletedAtUtc == null)
            .Select(permission => new { permission.Id, permission.Code })
            .ToArrayAsync(cancellationToken);
        var permissionIds = permissionRows
            .Where(permission => !DeveloperPermissionBoundary.IsReserved(permission.Code))
            .Select(permission => permission.Id)
            .ToArray();

        if (permissionIds.Length == 0)
        {
            return 0;
        }

        var existingAssignments = await dbContext.RolePermissions
            .AsNoTracking()
            .Where(assignment =>
                ownerRoleIds.Contains(assignment.RoleId) &&
                permissionIds.Contains(assignment.PermissionId))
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
