using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.CustomerBenefits;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerBenefits;

public sealed class MembershipPlanAccessService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public MembershipPlanScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new MembershipPlanAuthenticationException();
        }

        return new MembershipPlanScope(userId, salonId, _currentUserContext.BranchId);
    }

    public async Task<MembershipPlanAccess> GetAccessAsync(
        MembershipPlanScope scope,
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
                  (assignment.ScopeType == "SALON" ||
                   assignment.ScopeType == "BRANCH") &&
                  (permission.Code == MembershipPermissionCodes.View ||
                   permission.Code == MembershipPermissionCodes.Manage)
            select new ScopedMembershipPermission(
                assignment.ScopeType,
                assignment.ScopeId,
                permission.Code))
            .ToListAsync(cancellationToken);

        var hasSalonView = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == MembershipPermissionCodes.View);
        var hasSalonManage = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == MembershipPermissionCodes.Manage);

        var branchViewIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == MembershipPermissionCodes.View)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var branchManageIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == MembershipPermissionCodes.Manage)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var userBranchSet = userBranchIds.ToHashSet();

        var readableBranchIds = salonBranchIds
            .Where(id =>
                userBranchSet.Contains(id) &&
                (hasSalonView || branchViewIds.Contains(id)))
            .ToHashSet();
        var manageableBranchIds = salonBranchIds
            .Where(id =>
                readableBranchIds.Contains(id) &&
                (hasSalonManage || branchManageIds.Contains(id)))
            .ToHashSet();

        if (scope.BranchId is Guid currentBranchId)
        {
            readableBranchIds.IntersectWith([currentBranchId]);
            manageableBranchIds.IntersectWith([currentBranchId]);
        }

        if (readableBranchIds.Count == 0)
        {
            throw new MembershipPlanConflictException(
                "The authenticated user has no readable branch access for memberships.");
        }

        var canManagePlanMaster =
            scope.BranchId is null &&
            hasSalonView &&
            hasSalonManage &&
            salonBranchIds.Length > 0 &&
            salonBranchIds.All(readableBranchIds.Contains);

        return new MembershipPlanAccess(
            readableBranchIds,
            manageableBranchIds,
            canManagePlanMaster);
    }

    private sealed record ScopedMembershipPermission(
        string ScopeType,
        Guid ScopeId,
        string PermissionCode);
}

public sealed record MembershipPlanScope(
    Guid UserId,
    Guid SalonId,
    Guid? BranchId);

public sealed record MembershipPlanAccess(
    IReadOnlySet<Guid> ReadableBranchIds,
    IReadOnlySet<Guid> ManageableBranchIds,
    bool CanManagePlanMaster);
