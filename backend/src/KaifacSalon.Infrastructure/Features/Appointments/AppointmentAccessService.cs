using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Appointments;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Appointments;

public sealed class AppointmentAccessService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
{
    private static readonly string[] AppointmentPermissions =
    [
        AppointmentPermissionCodes.View,
        AppointmentPermissionCodes.Manage,
        AppointmentPermissionCodes.AssignEmployee,
        AppointmentPermissionCodes.Complete,
        AppointmentPermissionCodes.Cancel
    ];

    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public AppointmentScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new AppointmentAuthenticationException();
        }

        return new AppointmentScope(userId, salonId, _currentUserContext.BranchId);
    }

    public async Task<AppointmentAccessSnapshot> GetAccessAsync(
        AppointmentScope scope,
        CancellationToken cancellationToken)
    {
        var salonBranchIds = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .Select(item => item.Id)
            .ToArrayAsync(cancellationToken);

        // Customer self-service enters the scheduling engine through dedicated
        // /api/customer-app endpoints. Those endpoints enforce customer ownership
        // and never expose the staff appointment routes, which remain protected by
        // appointment permission claims. Granting the scheduling engine branch
        // scope here lets both surfaces reuse the same availability, conflict,
        // pricing, idempotency and lifecycle implementation.
        var isActiveCustomer = await _dbContext.AppUsers.AsNoTracking().AnyAsync(item =>
            item.Id == scope.UserId &&
            item.SalonId == scope.SalonId &&
            item.UserType == "CUSTOMER" &&
            item.CustomerId != null &&
            item.IsActive &&
            item.DeletedAtUtc == null,
            cancellationToken);
        if (isActiveCustomer)
        {
            var customerBranches = salonBranchIds.ToHashSet();
            return new AppointmentAccessSnapshot(
                customerBranches,
                customerBranches,
                customerBranches,
                new HashSet<Guid>(),
                customerBranches);
        }

        var userBranchIds = await _dbContext.UserBranchAccess
            .AsNoTracking()
            .Where(item =>
                item.UserId == scope.UserId &&
                item.IsActive &&
                item.Branch.SalonId == scope.SalonId &&
                item.Branch.IsActive &&
                item.Branch.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        var permissionRows = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking()
                on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId &&
                  assignment.SalonId == scope.SalonId &&
                  assignment.IsActive &&
                  role.SalonId == scope.SalonId &&
                  role.IsActive &&
                  role.DeletedAtUtc == null &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null &&
                  AppointmentPermissions.Contains(permission.Code)
            select new ScopedPermission(
                assignment.ScopeType,
                assignment.ScopeId,
                permission.Code))
            .ToListAsync(cancellationToken);

        var activeUserBranches = userBranchIds.ToHashSet();
        var availableBranches = salonBranchIds
            .Where(activeUserBranches.Contains)
            .ToHashSet();

        HashSet<Guid> Resolve(string permissionCode)
        {
            var hasSalonPermission = permissionRows.Any(item =>
                item.ScopeType == "SALON" &&
                item.ScopeId == scope.SalonId &&
                item.PermissionCode == permissionCode);
            var branchPermissions = permissionRows
                .Where(item =>
                    item.ScopeType == "BRANCH" &&
                    item.PermissionCode == permissionCode)
                .Select(item => item.ScopeId)
                .ToHashSet();

            return availableBranches
                .Where(id => hasSalonPermission || branchPermissions.Contains(id))
                .ToHashSet();
        }

        var readable = Resolve(AppointmentPermissionCodes.View);
        if (readable.Count == 0)
        {
            throw new AppointmentNotFoundException(
                "No readable appointment branch access is available.");
        }

        return new AppointmentAccessSnapshot(
            readable,
            Resolve(AppointmentPermissionCodes.Manage),
            Resolve(AppointmentPermissionCodes.AssignEmployee),
            Resolve(AppointmentPermissionCodes.Complete),
            Resolve(AppointmentPermissionCodes.Cancel));
    }

    public static void EnsureReadable(
        AppointmentAccessSnapshot access,
        Guid branchId)
    {
        if (!access.ReadableBranchIds.Contains(branchId))
        {
            throw new AppointmentNotFoundException("Appointment or branch was not found.");
        }
    }

    public static void EnsureManageable(
        AppointmentAccessSnapshot access,
        Guid branchId,
        bool employeeAssignmentsChange)
    {
        EnsureReadable(access, branchId);
        if (!access.ManageableBranchIds.Contains(branchId) ||
            (employeeAssignmentsChange && !access.AssignableBranchIds.Contains(branchId)))
        {
            throw new AppointmentNotFoundException(
                "Appointment or branch was not found or cannot be managed.");
        }
    }

    public static void EnsureCompletable(
        AppointmentAccessSnapshot access,
        Guid branchId)
    {
        EnsureReadable(access, branchId);
        if (!access.CompletableBranchIds.Contains(branchId))
        {
            throw new AppointmentNotFoundException(
                "Appointment was not found or cannot be completed.");
        }
    }

    public static void EnsureCancellable(
        AppointmentAccessSnapshot access,
        Guid branchId)
    {
        EnsureReadable(access, branchId);
        if (!access.CancellableBranchIds.Contains(branchId))
        {
            throw new AppointmentNotFoundException(
                "Appointment was not found or cannot be cancelled.");
        }
    }

    private sealed record ScopedPermission(
        string ScopeType,
        Guid ScopeId,
        string PermissionCode);
}

public sealed record AppointmentScope(
    Guid UserId,
    Guid SalonId,
    Guid? CurrentBranchId);

public sealed record AppointmentAccessSnapshot(
    IReadOnlySet<Guid> ReadableBranchIds,
    IReadOnlySet<Guid> ManageableBranchIds,
    IReadOnlySet<Guid> AssignableBranchIds,
    IReadOnlySet<Guid> CompletableBranchIds,
    IReadOnlySet<Guid> CancellableBranchIds)
{
    public bool CanManage(Guid branchId) =>
        ManageableBranchIds.Contains(branchId) &&
        AssignableBranchIds.Contains(branchId);
}
