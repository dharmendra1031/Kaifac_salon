using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Persistence.Seeding;

public static class StarterRoleSynchronizer
{
    private const string StarterDescription = "Safe starter role for branch POS billing. Refund, void and manual discount permissions are not included by default.";
    private static readonly string[] CashierPermissionCodes = ["pos.view", "pos.create_sale", "pos.day_closing_report"];

    public static async Task<int> SynchronizeAsync(
        SalonDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var permissionsByCode = await dbContext.Permissions
            .AsNoTracking()
            .Where(permission =>
                CashierPermissionCodes.Contains(permission.Code) &&
                permission.IsActive &&
                permission.DeletedAtUtc == null)
            .ToDictionaryAsync(permission => permission.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var missingPermissions = CashierPermissionCodes
            .Where(code => !permissionsByCode.ContainsKey(code))
            .ToArray();
        if (missingPermissions.Length > 0)
        {
            throw new InvalidOperationException(
                $"Cannot synchronize starter roles because permission(s) are missing: {string.Join(", ", missingPermissions)}.");
        }

        var salons = await dbContext.Salons
            .AsNoTracking()
            .Where(salon => salon.IsActive && salon.DeletedAtUtc == null)
            .Select(salon => new { salon.Id, salon.CreatedByUserId })
            .ToArrayAsync(cancellationToken);
        if (salons.Length == 0) return 0;

        var existingSalonIds = await dbContext.Roles
            .AsNoTracking()
            .Where(role =>
                role.Code == "CASHIER" &&
                role.DeletedAtUtc == null)
            .Select(role => role.SalonId)
            .ToArrayAsync(cancellationToken);
        var existing = existingSalonIds.ToHashSet();

        var added = 0;
        foreach (var salon in salons)
        {
            // Existing salon-managed CASHIER role ko seed command overwrite/reactivate nahi karta.
            if (existing.Contains(salon.Id)) continue;

            var role = new Role
            {
                SalonId = salon.Id,
                Code = "CASHIER",
                Name = "Cashier",
                Description = StarterDescription,
                CreatedByUserId = salon.CreatedByUserId
            };
            dbContext.Roles.Add(role);
            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.RolePermissions.AddRange(
                CashierPermissionCodes.Select(code => new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permissionsByCode[code].Id
                }));
            await dbContext.SaveChangesAsync(cancellationToken);
            added++;
        }

        // Upgrade only Cashier roles that still carry the starter description.
        var starterRoleIds = await dbContext.Roles.AsNoTracking()
            .Where(role => role.Code == "CASHIER" && role.IsActive &&
                           role.DeletedAtUtc == null && role.Description == StarterDescription)
            .Select(role => role.Id)
            .ToArrayAsync(cancellationToken);
        var grantedRoleIds = await dbContext.RolePermissions.AsNoTracking()
            .Where(item => item.PermissionId == permissionsByCode["pos.day_closing_report"].Id &&
                           starterRoleIds.Contains(item.RoleId))
            .Select(item => item.RoleId)
            .ToArrayAsync(cancellationToken);
        var missingGrantIds = starterRoleIds.Except(grantedRoleIds).ToArray();
        if (missingGrantIds.Length > 0)
        {
            dbContext.RolePermissions.AddRange(missingGrantIds.Select(roleId => new RolePermission
            {
                RoleId = roleId,
                PermissionId = permissionsByCode["pos.day_closing_report"].Id
            }));
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return added;
    }
}
