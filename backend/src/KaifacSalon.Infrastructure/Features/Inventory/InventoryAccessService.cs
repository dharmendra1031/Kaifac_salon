using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed class InventoryAccessService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
{
    private static readonly string[] PermissionCodes =
    [
        InventoryPurchasePermissionCodes.ProductsView,
        InventoryPurchasePermissionCodes.InventoryView,
        InventoryPurchasePermissionCodes.InventoryAdjust,
        InventoryPurchasePermissionCodes.InventoryTransfer,
        InventoryPurchasePermissionCodes.PurchaseView,
        InventoryPurchasePermissionCodes.PurchaseManage,
        InventoryPurchasePermissionCodes.PurchaseApprove,
        InventoryPurchasePermissionCodes.PurchaseReceive
    ];

    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public InventoryScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new InventoryPurchaseAuthenticationException();
        }
        return new InventoryScope(userId, salonId, _currentUserContext.BranchId);
    }

    public async Task<InventoryAccessSnapshot> GetAccessAsync(
        InventoryScope scope,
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
            select new ScopedPermission(assignment.ScopeType, assignment.ScopeId, permission.Code))
            .ToListAsync(cancellationToken);

        var salonBranches = salonBranchIds.ToHashSet();
        var userBranches = userBranchIds.ToHashSet();
        var available = salonBranches.Where(userBranches.Contains).ToHashSet();

        HashSet<Guid> Resolve(string permissionCode)
        {
            var hasSalonScope = permissionRows.Any(item =>
                item.ScopeType == "SALON" &&
                item.ScopeId == scope.SalonId &&
                item.PermissionCode == permissionCode);
            var branchScopes = permissionRows
                .Where(item => item.ScopeType == "BRANCH" && item.PermissionCode == permissionCode)
                .Select(item => item.ScopeId)
                .ToHashSet();
            return available.Where(id => hasSalonScope || branchScopes.Contains(id)).ToHashSet();
        }

        return new InventoryAccessSnapshot(
            salonBranches,
            available,
            Resolve(InventoryPurchasePermissionCodes.ProductsView),
            Resolve(InventoryPurchasePermissionCodes.InventoryView),
            Resolve(InventoryPurchasePermissionCodes.InventoryAdjust),
            Resolve(InventoryPurchasePermissionCodes.InventoryTransfer),
            Resolve(InventoryPurchasePermissionCodes.PurchaseView),
            Resolve(InventoryPurchasePermissionCodes.PurchaseManage),
            Resolve(InventoryPurchasePermissionCodes.PurchaseApprove),
            Resolve(InventoryPurchasePermissionCodes.PurchaseReceive));
    }

    public static void EnsureWorkspaceReadable(InventoryAccessSnapshot access, Guid branchId)
    {
        if (!access.ProductsReadableBranchIds.Contains(branchId) &&
            !access.InventoryReadableBranchIds.Contains(branchId) &&
            !access.PurchaseReadableBranchIds.Contains(branchId))
        {
            throw new InventoryPurchaseNotFoundException("Inventory, purchase workspace or branch was not found.");
        }
    }

    public static void EnsureProductsReadable(InventoryAccessSnapshot access, Guid branchId) =>
        Ensure(access.ProductsReadableBranchIds, branchId, "Product or branch was not found.");

    public static void EnsureInventoryReadable(InventoryAccessSnapshot access, Guid branchId) =>
        Ensure(access.InventoryReadableBranchIds, branchId, "Inventory or branch was not found.");

    public static void EnsureAdjustable(InventoryAccessSnapshot access, Guid branchId)
    {
        EnsureInventoryReadable(access, branchId);
        Ensure(access.AdjustableBranchIds, branchId, "Inventory or branch was not found or cannot be adjusted.");
    }

    public static void EnsureTransferable(InventoryAccessSnapshot access, Guid sourceBranchId, Guid destinationBranchId)
    {
        EnsureInventoryReadable(access, sourceBranchId);
        EnsureInventoryReadable(access, destinationBranchId);
        Ensure(access.TransferableBranchIds, sourceBranchId, "Inventory transfer branches were not found or cannot be managed.");
        Ensure(access.TransferableBranchIds, destinationBranchId, "Inventory transfer branches were not found or cannot be managed.");
    }

    public static void EnsurePurchaseReadable(InventoryAccessSnapshot access, Guid branchId) =>
        Ensure(access.PurchaseReadableBranchIds, branchId, "Purchase document or branch was not found.");

    public static void EnsurePurchaseManageable(InventoryAccessSnapshot access, Guid branchId)
    {
        EnsurePurchaseReadable(access, branchId);
        Ensure(access.PurchaseManageableBranchIds, branchId, "Purchase document or branch was not found or cannot be managed.");
    }

    public static void EnsurePurchaseApprovable(InventoryAccessSnapshot access, Guid branchId)
    {
        EnsurePurchaseReadable(access, branchId);
        Ensure(access.PurchaseApprovableBranchIds, branchId, "Purchase document or branch was not found or cannot be approved.");
    }

    public static void EnsurePurchaseReceivable(InventoryAccessSnapshot access, Guid branchId)
    {
        EnsurePurchaseReadable(access, branchId);
        Ensure(access.PurchaseReceivableBranchIds, branchId, "Purchase document or branch was not found or cannot be received.");
    }

    public static void EnsureSupplierMasterManageable(InventoryAccessSnapshot access)
    {
        if (!access.CanManageSupplierMaster)
        {
            throw new InventoryPurchaseNotFoundException(
                "Supplier master was not found or cannot be managed without active access and purchase management permission across every active salon branch.");
        }
    }

    public static void EnsureAnyPurchaseReadable(InventoryAccessSnapshot access)
    {
        if (access.PurchaseReadableBranchIds.Count == 0)
            throw new InventoryPurchaseNotFoundException("No readable purchase branch access is available.");
    }

    private static void Ensure(IReadOnlySet<Guid> allowed, Guid branchId, string message)
    {
        if (branchId == Guid.Empty || !allowed.Contains(branchId))
            throw new InventoryPurchaseNotFoundException(message);
    }

    private sealed record ScopedPermission(string ScopeType, Guid ScopeId, string PermissionCode);
}

public sealed record InventoryScope(Guid UserId, Guid SalonId, Guid? CurrentBranchId);

public sealed record InventoryAccessSnapshot(
    IReadOnlySet<Guid> SalonBranchIds,
    IReadOnlySet<Guid> AvailableBranchIds,
    IReadOnlySet<Guid> ProductsReadableBranchIds,
    IReadOnlySet<Guid> InventoryReadableBranchIds,
    IReadOnlySet<Guid> AdjustableBranchIds,
    IReadOnlySet<Guid> TransferableBranchIds,
    IReadOnlySet<Guid> PurchaseReadableBranchIds,
    IReadOnlySet<Guid> PurchaseManageableBranchIds,
    IReadOnlySet<Guid> PurchaseApprovableBranchIds,
    IReadOnlySet<Guid> PurchaseReceivableBranchIds)
{
    public bool CanManageSupplierMaster =>
        SalonBranchIds.Count > 0 &&
        AvailableBranchIds.SetEquals(SalonBranchIds) &&
        PurchaseManageableBranchIds.SetEquals(SalonBranchIds);
}
