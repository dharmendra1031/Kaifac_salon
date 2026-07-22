using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Pos;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Pos;

public sealed class PosAccessService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
{
    private static readonly string[] PermissionCodes =
    [
        PosPermissionCodes.View,
        PosPermissionCodes.CreateSale,
        PosPermissionCodes.ApplyDiscount,
        PosPermissionCodes.Refund,
        PosPermissionCodes.Void
    ];

    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public PosScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new PosAuthenticationException();
        }

        return new PosScope(userId, salonId, _currentUserContext.BranchId);
    }

    public async Task<PosAccessSnapshot> GetAccessAsync(
        PosScope scope,
        CancellationToken cancellationToken)
    {
        var salonBranchIds = await _dbContext.Branches
            .AsNoTracking()
            .Where(branch =>
                branch.SalonId == scope.SalonId &&
                branch.IsActive &&
                branch.DeletedAtUtc == null &&
                branch.Salon.IsActive &&
                branch.Salon.DeletedAtUtc == null)
            .Select(branch => branch.Id)
            .ToArrayAsync(cancellationToken);

        var userBranchIds = await _dbContext.UserBranchAccess
            .AsNoTracking()
            .Where(access =>
                access.UserId == scope.UserId &&
                access.IsActive &&
                access.Branch.SalonId == scope.SalonId &&
                access.Branch.IsActive &&
                access.Branch.DeletedAtUtc == null)
            .Select(access => access.BranchId)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        var permissionRows = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking() on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking() on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId &&
                  assignment.SalonId == scope.SalonId &&
                  assignment.IsActive &&
                  role.SalonId == scope.SalonId &&
                  role.IsActive &&
                  role.DeletedAtUtc == null &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null &&
                  PermissionCodes.Contains(permission.Code)
            select new ScopedPermission(
                assignment.ScopeType,
                assignment.ScopeId,
                permission.Code))
            .ToListAsync(cancellationToken);

        var activeSalonBranches = salonBranchIds.ToHashSet();
        var assignedUserBranches = userBranchIds.ToHashSet();
        var availableBranches = activeSalonBranches
            .Where(assignedUserBranches.Contains)
            .ToHashSet();

        HashSet<Guid> Resolve(string permissionCode)
        {
            var hasSalonScope = permissionRows.Any(row =>
                row.ScopeType == "SALON" &&
                row.ScopeId == scope.SalonId &&
                row.PermissionCode == permissionCode);
            var branchScopes = permissionRows
                .Where(row =>
                    row.ScopeType == "BRANCH" &&
                    row.PermissionCode == permissionCode)
                .Select(row => row.ScopeId)
                .ToHashSet();

            return availableBranches
                .Where(branchId => hasSalonScope || branchScopes.Contains(branchId))
                .ToHashSet();
        }

        return new PosAccessSnapshot(
            availableBranches,
            Resolve(PosPermissionCodes.View),
            Resolve(PosPermissionCodes.CreateSale),
            Resolve(PosPermissionCodes.ApplyDiscount),
            Resolve(PosPermissionCodes.Refund),
            Resolve(PosPermissionCodes.Void));
    }

    public static Guid RequireCurrentBranch(PosScope scope, PosAccessSnapshot access)
    {
        if (scope.CurrentBranchId is not Guid branchId ||
            branchId == Guid.Empty ||
            !access.AvailableBranchIds.Contains(branchId))
        {
            throw new PosNotFoundException("POS branch was not found.");
        }

        return branchId;
    }

    public static void EnsureReadable(PosAccessSnapshot access, Guid branchId) =>
        Ensure(access.ReadableBranchIds, branchId, "POS workspace or branch was not found.");

    public static void EnsureSaleCreatable(PosAccessSnapshot access, Guid branchId)
    {
        EnsureReadable(access, branchId);
        Ensure(access.SaleCreatableBranchIds, branchId, "POS branch was not found or cannot create sales.");
    }

    public static void EnsureDiscountApplicable(PosAccessSnapshot access, Guid branchId)
    {
        EnsureSaleCreatable(access, branchId);
        Ensure(access.DiscountApplicableBranchIds, branchId, "POS branch was not found or cannot apply discounts.");
    }

    public static void EnsureRefundable(PosAccessSnapshot access, Guid branchId)
    {
        EnsureReadable(access, branchId);
        Ensure(access.RefundableBranchIds, branchId, "POS invoice or branch was not found or cannot be refunded.");
    }

    public static void EnsureVoidable(PosAccessSnapshot access, Guid branchId)
    {
        EnsureReadable(access, branchId);
        Ensure(access.VoidableBranchIds, branchId, "POS invoice or branch was not found or cannot be voided.");
    }

    private static void Ensure(IReadOnlySet<Guid> allowed, Guid branchId, string message)
    {
        if (branchId == Guid.Empty || !allowed.Contains(branchId))
        {
            throw new PosNotFoundException(message);
        }
    }

    private sealed record ScopedPermission(
        string ScopeType,
        Guid ScopeId,
        string PermissionCode);
}

public sealed record PosScope(
    Guid UserId,
    Guid SalonId,
    Guid? CurrentBranchId);

public sealed record PosAccessSnapshot(
    IReadOnlySet<Guid> AvailableBranchIds,
    IReadOnlySet<Guid> ReadableBranchIds,
    IReadOnlySet<Guid> SaleCreatableBranchIds,
    IReadOnlySet<Guid> DiscountApplicableBranchIds,
    IReadOnlySet<Guid> RefundableBranchIds,
    IReadOnlySet<Guid> VoidableBranchIds);
