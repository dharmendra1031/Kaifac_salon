using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.EmployeeOperations;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.EmployeeOperations;

public sealed class AttendanceAccessService(
    KaifacSalonDbContext db,
    ICurrentUserContext currentUser
)
{
    private static readonly string[] PermissionCodes =
    [
        AttendancePermissionCodes.View,
        AttendancePermissionCodes.Manage,
    ];

    public AttendanceScope GetScope() =>
        currentUser.IsAuthenticated
        && currentUser.UserId is Guid userId
        && currentUser.SalonId is Guid salonId
            ? new(userId, salonId)
            : throw new AttendanceAuthenticationException();

    public async Task<AttendanceAccessSnapshot> GetAccessAsync(
        AttendanceScope scope,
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

        HashSet<Guid> Resolve(string code)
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

        var readable = Resolve(AttendancePermissionCodes.View);
        if (readable.Count == 0)
            throw new AttendanceNotFoundException(
                "No readable attendance branch access is available."
            );
        return new(readable, Resolve(AttendancePermissionCodes.Manage));
    }

    public static void EnsureReadable(AttendanceAccessSnapshot access, Guid branchId)
    {
        if (!access.ReadableBranchIds.Contains(branchId))
            throw new AttendanceNotFoundException("Attendance record or branch was not found.");
    }

    public static void EnsureManageable(AttendanceAccessSnapshot access, Guid branchId)
    {
        EnsureReadable(access, branchId);
        if (!access.ManageableBranchIds.Contains(branchId))
            throw new AttendanceNotFoundException(
                "Attendance record or branch was not found or cannot be managed."
            );
    }

    private sealed record ScopedPermission(string ScopeType, Guid ScopeId, string Code);
}

public sealed record AttendanceScope(Guid UserId, Guid SalonId);

public sealed record AttendanceAccessSnapshot(
    IReadOnlySet<Guid> ReadableBranchIds,
    IReadOnlySet<Guid> ManageableBranchIds
);
