using Salon.Application.Abstractions;
using Salon.Application.Features.EmployeeOperations;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.EmployeeOperations;

public sealed class CommissionAccessService(
    SalonDbContext db,
    ICurrentUserContext currentUser
)
{
    private static readonly string[] PermissionCodes =
    [
        CommissionPermissionCodes.View,
        CommissionPermissionCodes.Manage,
    ];

    public CommissionScope GetScope() =>
        currentUser.IsAuthenticated
        && currentUser.UserId is long userId
        && currentUser.SalonId is long salonId
            ? new(userId, salonId)
            : throw new CommissionNotFoundException("Commission workspace not found.");

    public async Task<CommissionAccessSnapshot> GetAccessAsync(
        CommissionScope scope,
        CancellationToken token
    )
    {
        var accessibleBranches = await db
            .UserBranchAccess.AsNoTracking()
            .Where(x =>
                x.UserId == scope.UserId
                && x.IsActive
                && x.Branch.SalonId == scope.SalonId
                && x.Branch.IsActive
                && x.Branch.DeletedAtUtc == null
            )
            .Select(x => x.BranchId)
            .Distinct()
            .ToArrayAsync(token);

        var permissionRows = await (
            from assignment in db.UserRoleAssignments.AsNoTracking()
            join role in db.Roles.AsNoTracking() on assignment.RoleId equals role.Id
            join rolePermission in db.RolePermissions.AsNoTracking()
                on role.Id equals rolePermission.RoleId
            join permission in db.Permissions.AsNoTracking()
                on rolePermission.PermissionId equals permission.Id
            where
                assignment.UserId == scope.UserId
                && assignment.SalonId == scope.SalonId
                && assignment.IsActive
                && role.SalonId == scope.SalonId
                && role.IsActive
                && role.DeletedAtUtc == null
                && permission.IsActive
                && permission.DeletedAtUtc == null
                && PermissionCodes.Contains(permission.Code)
            select new ScopedPermission(assignment.ScopeType, assignment.ScopeId, permission.Code)
        ).ToListAsync(token);

        HashSet<long> Resolve(string code)
        {
            var salonWide = permissionRows.Any(x =>
                x.ScopeType == "SALON" && x.ScopeId == scope.SalonId && x.Code == code
            );
            var scoped = permissionRows
                .Where(x => x.ScopeType == "BRANCH" && x.Code == code)
                .Select(x => x.ScopeId)
                .ToHashSet();
            return accessibleBranches.Where(id => salonWide || scoped.Contains(id)).ToHashSet();
        }

        var readable = Resolve(CommissionPermissionCodes.View);
        if (readable.Count == 0)
            throw new CommissionNotFoundException(
                "No readable commission branch access is available."
            );

        return new(readable, Resolve(CommissionPermissionCodes.Manage));
    }

    public static void EnsureReadable(CommissionAccessSnapshot access, long branchId)
    {
        if (!access.ReadableBranchIds.Contains(branchId))
            throw new CommissionNotFoundException("Commission record or branch was not found.");
    }

    public static void EnsureManageable(CommissionAccessSnapshot access, long branchId)
    {
        EnsureReadable(access, branchId);
        if (!access.ManageableBranchIds.Contains(branchId))
            throw new CommissionNotFoundException(
                "Commission record or branch was not found or cannot be managed."
            );
    }

    private sealed record ScopedPermission(string ScopeType, long ScopeId, string Code);
}

public sealed record CommissionScope(long UserId, long SalonId);

public sealed record CommissionAccessSnapshot(
    IReadOnlySet<long> ReadableBranchIds,
    IReadOnlySet<long> ManageableBranchIds
);
