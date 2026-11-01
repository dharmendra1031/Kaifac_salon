using System.Data;
using Salon.Application.Abstractions;
using Salon.Application.Features.ServicePackages;
using Salon.Application.Features.Services;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.ServicePackages;

public sealed class ScopedServicePackageManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IServicePackageManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<ServicePackageOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var result = await CreateInner(scope, branchId: null).GetOptionsAsync(cancellationToken);

        return result with
        {
            CanManagePackageMaster = access.CanManagePackageMaster,
            Services = result.Services
                .Select(item => item with
                {
                    BranchIds = item.BranchIds
                        .Where(access.ReadableBranchIds.Contains)
                        .ToArray()
                })
                .ToArray(),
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
        long? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateReadableBranch(access, branchId);

        var inner = CreateInner(scope, branchId: null);
        var result = await inner.GetPackagesAsync(
            branchId,
            includeInactive,
            search,
            cancellationToken);
        var options = await inner.GetOptionsAsync(cancellationToken);

        return result with
        {
            Items = result.Items
                .Select(item => FilterPackage(
                    item,
                    access.ReadableBranchIds,
                    options.TodayLocalDate))
                .Where(item => item.Branches.Count > 0)
                .ToArray()
        };
    }

    public async Task<ServicePackageResult> GetPackageAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var inner = CreateInner(scope, branchId: null);
        var result = await inner.GetPackageAsync(id, cancellationToken);
        var options = await inner.GetOptionsAsync(cancellationToken);
        var filtered = FilterPackage(
            result,
            access.ReadableBranchIds,
            options.TodayLocalDate);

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
        ValidateAllCommandBranches(
            access.ReadableBranchIds,
            command.Branches.Select(item => item.BranchId));

        return await CreateInner(scope, branchId: null)
            .CreatePackageAsync(command, cancellationToken);
    }

    public async Task<ServicePackageResult> UpdatePackageAsync(
        UpdateServicePackageCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        RequirePackageMasterAccess(access);
        ValidateAllCommandBranches(
            access.ReadableBranchIds,
            command.Branches.Select(item => item.BranchId));

        return await CreateInner(scope, branchId: null)
            .UpdatePackageAsync(command, cancellationToken);
    }

    public async Task<ServicePackageResult> ChangePackageStatusAsync(
        ChangeServicePackageStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        RequirePackageMasterAccess(access);

        return await CreateInner(scope, branchId: null)
            .ChangePackageStatusAsync(command, cancellationToken);
    }

    public async Task<BranchServicePriceOverrideListResult> GetBranchPriceOverridesAsync(
        long? branchId,
        long? serviceId,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateReadableBranch(access, branchId);

        var result = await CreateInner(scope, branchId: null)
            .GetBranchPriceOverridesAsync(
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

    public Task<BranchServicePriceOverrideResult> CreateBranchPriceOverrideAsync(
        CreateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            async transactionToken =>
            {
                var scope = GetScope();
                var access = await GetBranchAccessAsync(scope, transactionToken);
                ValidateManageableBranch(access, command.BranchId);

                return await CreateInner(scope, command.BranchId)
                    .CreateBranchPriceOverrideAsync(command, transactionToken);
            },
            cancellationToken);

    public Task<BranchServicePriceOverrideResult> UpdateBranchPriceOverrideAsync(
        UpdateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            async transactionToken =>
            {
                var scope = GetScope();
                var access = await GetBranchAccessAsync(scope, transactionToken);
                var existing = await GetPriceIdentityAsync(
                    scope.SalonId,
                    command.Id,
                    transactionToken);

                ValidateManageableBranch(access, existing.BranchId);
                ValidateManageableBranch(access, command.BranchId);

                if (existing.BranchId != command.BranchId ||
                    existing.ServiceId != command.ServiceId)
                {
                    throw new ServicePackageConflictException(
                        "The branch and service of an existing price rule cannot be changed. Deactivate it and create a new rule instead.");
                }

                return await CreateInner(scope, existing.BranchId)
                    .UpdateBranchPriceOverrideAsync(command, transactionToken);
            },
            cancellationToken);

    public Task<BranchServicePriceOverrideResult> ChangeBranchPriceOverrideStatusAsync(
        ChangeBranchServicePriceOverrideStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            async transactionToken =>
            {
                var scope = GetScope();
                var access = await GetBranchAccessAsync(scope, transactionToken);
                var existing = await GetPriceIdentityAsync(
                    scope.SalonId,
                    command.Id,
                    transactionToken);
                ValidateManageableBranch(access, existing.BranchId);

                return await CreateInner(scope, existing.BranchId)
                    .ChangeBranchPriceOverrideStatusAsync(command, transactionToken);
            },
            cancellationToken);

    private ServicePackageManagementService CreateInner(
        CurrentScope scope,
        long? branchId) =>
        new(
            _dbContext,
            new ScopedCurrentUserContext(scope.UserId, scope.SalonId, branchId));

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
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
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // Preserve the original write failure. The transaction will also be
                    // disposed immediately after this block.
                }

                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private async Task<PriceIdentity> GetPriceIdentityAsync(
        long salonId,
        long id,
        CancellationToken cancellationToken) =>
        await _dbContext.BranchServicePriceOverrides
            .AsNoTracking()
            .Where(item =>
                item.Id == id &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null)
            .Select(item => new PriceIdentity(item.BranchId, item.ServiceId))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new ServicePackageNotFoundException(
            "Branch service price was not found.");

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
                  (assignment.ScopeType == "SALON" ||
                   assignment.ScopeType == "BRANCH") &&
                  (permission.Code == ServicePermissionCodes.View ||
                   permission.Code == ServicePermissionCodes.Manage)
            select new ScopedPermission(
                assignment.ScopeType,
                assignment.ScopeId,
                permission.Code))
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
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new ServicePackageAuthenticationException();
        }

        return new CurrentScope(userId, salonId);
    }

    private static void ValidateReadableBranch(
        BranchAccess access,
        long? branchId)
    {
        if (branchId is long requestedBranchId &&
            !access.ReadableBranchIds.Contains(requestedBranchId))
        {
            throw new ServicePackageNotFoundException("Branch was not found.");
        }
    }

    private static void ValidateManageableBranch(
        BranchAccess access,
        long branchId)
    {
        if (!access.ManageableBranchIds.Contains(branchId))
        {
            throw new ServicePackageNotFoundException(
                "Branch was not found or cannot be managed.");
        }
    }

    private static void ValidateAllCommandBranches(
        IReadOnlySet<long> readableBranchIds,
        IEnumerable<long> branchIds)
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
        IReadOnlySet<long> readableBranchIds,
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

    private sealed record CurrentScope(long UserId, long SalonId);

    private sealed record PriceIdentity(long BranchId, long ServiceId);

    private sealed record ScopedPermission(
        string ScopeType,
        long ScopeId,
        string PermissionCode);

    private sealed record BranchAccess(
        IReadOnlySet<long> ReadableBranchIds,
        IReadOnlySet<long> ManageableBranchIds,
        bool CanManagePackageMaster);

    private sealed class ScopedCurrentUserContext(
        long userId,
        long salonId,
        long? branchId)
        : ICurrentUserContext
    {
        public long? UserId { get; } = userId;
        public long? SalonId { get; } = salonId;
        public long? BranchId { get; } = branchId;
        public bool IsAuthenticated => true;
    }
}
