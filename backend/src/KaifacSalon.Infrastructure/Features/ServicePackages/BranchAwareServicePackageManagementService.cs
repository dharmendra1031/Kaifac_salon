using System.Data;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.ServicePackages;
using KaifacSalon.Application.Features.Services;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.ServicePackages;

public sealed class BranchAwareServicePackageManagementService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IServicePackageManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<ServicePackageOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var result = await CreateSalonWideInner(scope).GetOptionsAsync(cancellationToken);

        return result with
        {
            CanManagePackageMaster = access.CanManagePackageMaster,
            Branches = result.Branches
                .Where(item => access.ReadableBranchIds.Contains(item.Id))
                .Select(item => item with
                {
                    CanManage = access.ManageableBranchIds.Contains(item.Id)
                })
                .ToArray()
        };
    }

    public async Task<ServicePackageListResult> GetPackagesAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateReadableBranch(access, branchId);

        var inner = CreateSalonWideInner(scope);
        var result = await inner.GetPackagesAsync(
            branchId,
            includeInactive,
            search,
            cancellationToken);
        var options = await inner.GetOptionsAsync(cancellationToken);

        var items = result.Items
            .Select(item => FilterPackage(item, access.ReadableBranchIds, options.TodayLocalDate))
            .Where(item => item.Branches.Count > 0)
            .ToArray();

        return result with { Items = items };
    }

    public async Task<ServicePackageResult> GetPackageAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var inner = CreateSalonWideInner(scope);
        var result = await inner.GetPackageAsync(id, cancellationToken);
        var options = await inner.GetOptionsAsync(cancellationToken);
        var filtered = FilterPackage(result, access.ReadableBranchIds, options.TodayLocalDate);

        if (filtered.Branches.Count == 0)
        {
            throw new ServicePackageNotFoundException("Service package was not found.");
        }

        return filtered;
    }

    public async Task<ServicePackageResult> CreatePackageAsync(
        CreateServicePackageCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        RequirePackageMasterAccess(access);
        ValidateAllCommandBranches(access.ReadableBranchIds, command.Branches.Select(item => item.BranchId));

        return await CreateSalonWideInner(scope).CreatePackageAsync(command, cancellationToken);
    }

    public async Task<ServicePackageResult> UpdatePackageAsync(
        UpdateServicePackageCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        RequirePackageMasterAccess(access);
        ValidateAllCommandBranches(access.ReadableBranchIds, command.Branches.Select(item => item.BranchId));

        return await CreateSalonWideInner(scope).UpdatePackageAsync(command, cancellationToken);
    }

    public async Task<ServicePackageResult> ChangePackageStatusAsync(
        ChangeServicePackageStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        RequirePackageMasterAccess(access);

        return await CreateSalonWideInner(scope).ChangePackageStatusAsync(
            command,
            cancellationToken);
    }

    public async Task<BranchServicePriceOverrideListResult> GetBranchPriceOverridesAsync(
        Guid? branchId,
        Guid? serviceId,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateReadableBranch(access, branchId);

        var result = await CreateSalonWideInner(scope).GetBranchPriceOverridesAsync(
            branchId,
            serviceId,
            includeInactive,
            cancellationToken);

        return result with
        {
            Items = result.Items
                .Where(item => access.ReadableBranchIds.Contains(item.BranchId))
                .ToArray()
        };
    }

    public async Task<BranchServicePriceOverrideResult> CreateBranchPriceOverrideAsync(
        CreateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateManageableBranch(access, command.BranchId);

        return await ExecuteSerializableAsync(
            () => CreateSalonWideInner(scope).CreateBranchPriceOverrideAsync(
                command,
                cancellationToken),
            cancellationToken);
    }

    public async Task<BranchServicePriceOverrideResult> UpdateBranchPriceOverrideAsync(
        UpdateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateManageableBranch(access, command.BranchId);

        var existingBranchId = await _dbContext.BranchServicePriceOverrides
            .AsNoTracking()
            .Where(item =>
                item.Id == command.Id &&
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null)
            .Select(item => (Guid?)item.BranchId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ServicePackageNotFoundException(
                "Branch service price was not found.");
        ValidateManageableBranch(access, existingBranchId);

        return await ExecuteSerializableAsync(
            () => CreateSalonWideInner(scope).UpdateBranchPriceOverrideAsync(
                command,
                cancellationToken),
            cancellationToken);
    }

    public async Task<BranchServicePriceOverrideResult> ChangeBranchPriceOverrideStatusAsync(
        ChangeBranchServicePriceOverrideStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var branchId = await _dbContext.BranchServicePriceOverrides
            .AsNoTracking()
            .Where(item =>
                item.Id == command.Id &&
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null)
            .Select(item => (Guid?)item.BranchId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ServicePackageNotFoundException(
                "Branch service price was not found.");
        ValidateManageableBranch(access, branchId);

        return await ExecuteSerializableAsync(
            () => CreateSalonWideInner(scope).ChangeBranchPriceOverrideStatusAsync(
                command,
                cancellationToken),
            cancellationToken);
    }

    private ServicePackageManagementService CreateSalonWideInner(CurrentScope scope) =>
        new(
            _dbContext,
            new SalonWideCurrentUserContext(scope.UserId, scope.SalonId));

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                var result = await operation();
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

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

        var permissionRows = await _dbContext.UserRoleAssignments
            .AsNoTracking()
            .Where(item =>
                item.UserId == scope.UserId &&
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.Role.IsActive &&
                item.Role.DeletedAtUtc == null &&
                (item.ScopeType == "SALON" || item.ScopeType == "BRANCH"))
            .SelectMany(item => item.Role.Permissions
                .Where(rolePermission =>
                    rolePermission.Permission.IsActive &&
                    rolePermission.Permission.DeletedAtUtc == null &&
                    (rolePermission.Permission.Code == ServicePermissionCodes.View ||
                     rolePermission.Permission.Code == ServicePermissionCodes.Manage))
                .Select(rolePermission => new
                {
                    item.ScopeType,
                    item.ScopeId,
                    PermissionCode = rolePermission.Permission.Code
                }))
            .ToListAsync(cancellationToken);

        var hasSalonView = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == ServicePermissionCodes.View);
        var hasSalonManage = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == ServicePermissionCodes.Manage);
        var branchViewIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == ServicePermissionCodes.View)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var branchManageIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == ServicePermissionCodes.Manage)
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

        if (readableBranchIds.Count == 0)
        {
            throw new ServicePackageConflictException(
                "The authenticated user has no readable branch access for services.");
        }

        var canManagePackageMaster =
            hasSalonView &&
            hasSalonManage &&
            salonBranchIds.Length > 0 &&
            salonBranchIds.All(readableBranchIds.Contains);

        return new BranchAccess(
            readableBranchIds,
            manageableBranchIds,
            canManagePackageMaster);
    }

    private CurrentScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new ServicePackageAuthenticationException();
        }

        return new CurrentScope(userId, salonId);
    }

    private static void ValidateReadableBranch(
        BranchAccess access,
        Guid? branchId)
    {
        if (branchId is Guid requestedBranchId &&
            !access.ReadableBranchIds.Contains(requestedBranchId))
        {
            throw new ServicePackageNotFoundException("Branch was not found.");
        }
    }

    private static void ValidateManageableBranch(
        BranchAccess access,
        Guid? branchId)
    {
        if (branchId is not Guid requestedBranchId ||
            !access.ManageableBranchIds.Contains(requestedBranchId))
        {
            throw new ServicePackageNotFoundException("Branch was not found or cannot be managed.");
        }
    }

    private static void ValidateAllCommandBranches(
        IReadOnlySet<Guid> readableBranchIds,
        IEnumerable<Guid> branchIds)
    {
        if (branchIds.Any(id => !readableBranchIds.Contains(id)))
        {
            throw new ServicePackageNotFoundException("Branch was not found.");
        }
    }

    private static void RequirePackageMasterAccess(BranchAccess access)
    {
        if (!access.CanManagePackageMaster)
        {
            throw new ServicePackageConflictException(
                "Service package master changes require a salon-scoped services role and access to every salon branch. Branch-scoped users can manage authorized branch service prices only.");
        }
    }

    private static ServicePackageResult FilterPackage(
        ServicePackageResult value,
        IReadOnlySet<Guid> readableBranchIds,
        DateOnly today)
    {
        var branches = value.Branches
            .Where(item => readableBranchIds.Contains(item.BranchId))
            .ToArray();
        var blockReason = GetOperationalBlockReason(value, branches, today);

        return value with
        {
            Branches = branches,
            IsOperational = blockReason is null,
            OperationalBlockReason = blockReason
        };
    }

    private static string? GetOperationalBlockReason(
        ServicePackageResult value,
        IReadOnlyCollection<ServicePackageBranchResult> branches,
        DateOnly today)
    {
        if (!value.IsActive)
        {
            return "Package is inactive.";
        }

        var activeItems = value.Items.Where(item => item.IsActive).ToArray();
        if (activeItems.Length == 0)
        {
            return "Package has no active services.";
        }

        if (activeItems.Any(item => !item.IsServiceActive))
        {
            return "One or more package services are inactive.";
        }

        var availableBranchExists = branches.Any(item =>
            item.IsActive &&
            item.IsBranchActive &&
            (!item.AvailableFrom.HasValue || item.AvailableFrom.Value <= today) &&
            (!item.AvailableTo.HasValue || item.AvailableTo.Value >= today));

        return availableBranchExists
            ? null
            : "Package is not currently available in an authorized active branch.";
    }

    private sealed record CurrentScope(Guid UserId, Guid SalonId);

    private sealed record BranchAccess(
        IReadOnlySet<Guid> ReadableBranchIds,
        IReadOnlySet<Guid> ManageableBranchIds,
        bool CanManagePackageMaster);

    private sealed class SalonWideCurrentUserContext(
        Guid userId,
        Guid salonId)
        : ICurrentUserContext
    {
        public Guid? UserId { get; } = userId;
        public Guid? SalonId { get; } = salonId;
        public Guid? BranchId => null;
        public bool IsAuthenticated => true;
    }
}
