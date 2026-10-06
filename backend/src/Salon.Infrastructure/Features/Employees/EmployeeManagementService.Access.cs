using Salon.Application.Features.Employees;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Features.Configuration;

namespace Salon.Infrastructure.Features.Employees;

/// <summary>
/// Resolves branch-scoped employee permissions and the current salon/user scope.
/// </summary>
public sealed partial class EmployeeManagementService
{
    private async Task<BranchAccess> GetBranchAccessAsync(
        CurrentScope scope,
        CancellationToken cancellationToken)
    {
        var salonBranchIds = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null)
            .Select(item => item.Id)
            .ToArrayAsync(cancellationToken);

        var userBranchIds = await _dbContext.UserBranchAccess
            .AsNoTracking()
            .Where(item =>
                item.UserId == scope.UserId &&
                item.IsActive &&
                item.Branch.SalonId == scope.SalonId &&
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
                  (permission.Code == EmployeePermissionCodes.View ||
                   permission.Code == EmployeePermissionCodes.Manage)
            select new ScopedPermission(
                assignment.ScopeType,
                assignment.ScopeId,
                permission.Code))
            .ToListAsync(cancellationToken);

        var hasSalonView = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == EmployeePermissionCodes.View);
        var hasSalonManage = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == EmployeePermissionCodes.Manage);
        var branchViewIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == EmployeePermissionCodes.View)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var branchManageIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == EmployeePermissionCodes.Manage)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var userBranchSet = userBranchIds.ToHashSet();
        var readable = salonBranchIds
            .Where(id =>
                userBranchSet.Contains(id) &&
                (hasSalonView || branchViewIds.Contains(id)))
            .ToHashSet();
        var manageable = salonBranchIds
            .Where(id =>
                readable.Contains(id) &&
                (hasSalonManage || branchManageIds.Contains(id)))
            .ToHashSet();

        if (readable.Count == 0)
        {
            throw new EmployeeManagementNotFoundException(
                "No readable employee branch access is available.");
        }

        return new BranchAccess(
            readable,
            manageable,
            hasSalonView &&
            hasSalonManage &&
            salonBranchIds.All(manageable.Contains));
    }

    private static void ValidateReadableBranch(
        BranchAccess access,
        long? branchId)
    {
        if (branchId.HasValue && !access.ReadableBranchIds.Contains(branchId.Value))
        {
            throw new EmployeeManagementNotFoundException("Branch was not found.");
        }
    }

    private static void ValidateManageableBranch(
        BranchAccess access,
        long branchId)
    {
        if (!access.ManageableBranchIds.Contains(branchId))
        {
            throw new EmployeeManagementNotFoundException(
                "Branch was not found or cannot be managed.");
        }
    }

    private static void ValidateManageableOptionalBranch(
        BranchAccess access,
        long? branchId)
    {
        if (branchId.HasValue)
        {
            ValidateManageableBranch(access, branchId.Value);
        }
        else if (!access.CanManageMaster)
        {
            throw new EmployeeManagementConflictException(
                "Salon-wide availability rules require salon-level employee management access across every branch.");
        }
    }

    private static void ValidateManageableBranches(
        BranchAccess access,
        IEnumerable<long> branchIds)
    {
        if (branchIds.Any(id => !access.ManageableBranchIds.Contains(id)))
        {
            throw new EmployeeManagementNotFoundException(
                "One or more branches were not found or cannot be managed.");
        }
    }

    private static void EnsureReadableEmployee(
        EmployeeProfile employee,
        BranchAccess access)
    {
        if (!employee.BranchAssignments.Any(item =>
                item.IsActive &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.BranchId)))
        {
            throw new EmployeeManagementNotFoundException("Employee was not found.");
        }
    }

    private static void EnsureManageableEmployee(
        EmployeeProfile employee,
        BranchAccess access)
    {
        var activeBranchIds = employee.BranchAssignments
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .ToArray();

        if (activeBranchIds.Length == 0 ||
            activeBranchIds.Any(id => !access.ManageableBranchIds.Contains(id)))
        {
            throw new EmployeeManagementNotFoundException(
                "Employee was not found or cannot be managed.");
        }
    }

    private async Task EnsureAvailabilityEnabledAsync(
        long salonId,
        long branchId,
        CancellationToken cancellationToken)
    {
        var features = await BranchFeaturePolicyReader.ReadAsync(
            _dbContext,
            salonId,
            branchId,
            cancellationToken);
        if (!features.EmployeeAvailabilityEnabled)
        {
            throw new EmployeeManagementConflictException(
                "Employee availability is disabled for this branch.");
        }
    }

    private async Task EnsureShiftsEnabledAsync(
        long salonId,
        long branchId,
        CancellationToken cancellationToken)
    {
        var features = await BranchFeaturePolicyReader.ReadAsync(
            _dbContext,
            salonId,
            branchId,
            cancellationToken);
        if (!features.EmployeeShiftsEnabled)
        {
            throw new EmployeeManagementConflictException(
                "Employee shifts are disabled for this branch.");
        }
    }

    private async Task EnsureAnyAvailabilityEnabledAsync(
        long salonId,
        EmployeeProfile employee,
        CancellationToken cancellationToken)
    {
        var branchIds = employee.BranchAssignments
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .Distinct()
            .ToArray();

        foreach (var branchId in branchIds)
        {
            var features = await BranchFeaturePolicyReader.ReadAsync(
                _dbContext,
                salonId,
                branchId,
                cancellationToken);
            if (features.EmployeeAvailabilityEnabled)
                return;
        }

        throw new EmployeeManagementConflictException(
            "Employee availability is disabled for every active branch assigned to this employee.");
    }

    private async Task<DateOnly> GetTodayLocalDateAsync(
        long salonId,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await _dbContext.SalonSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => item.TimeZoneId)
            .SingleAsync(cancellationToken);

        try
        {
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));
            return DateOnly.FromDateTime(localNow);
        }
        catch (Exception exception)
            when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new EmployeeManagementConflictException(
                "Salon timezone is not configured correctly.");
        }
    }

    private CurrentScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new EmployeeManagementAuthenticationException();
        }

        return new CurrentScope(
            userId,
            salonId,
            _currentUserContext.BranchId);
    }

    private sealed record CurrentScope(
        long UserId,
        long SalonId,
        long? BranchId);

    private sealed record ScopedPermission(
        string ScopeType,
        long ScopeId,
        string PermissionCode);

    private sealed record BranchAccess(
        IReadOnlySet<long> ReadableBranchIds,
        IReadOnlySet<long> ManageableBranchIds,
        bool CanManageMaster);
}
