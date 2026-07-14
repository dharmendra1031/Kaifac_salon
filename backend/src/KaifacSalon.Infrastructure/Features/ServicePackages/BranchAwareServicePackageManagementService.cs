using System.Data;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.ServicePackages;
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
            CanManagePackageMaster = access.HasFullSalonAccess,
            Branches = result.Branches
                .Where(item => access.AccessibleBranchIds.Contains(item.Id))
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
        ValidateAccessibleBranch(access, branchId);

        var inner = CreateSalonWideInner(scope);
        var result = await inner.GetPackagesAsync(
            branchId,
            includeInactive,
            search,
            cancellationToken);
        var options = await inner.GetOptionsAsync(cancellationToken);

        var items = result.Items
            .Select(item => FilterPackage(item, access.AccessibleBranchIds, options.TodayLocalDate))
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
        var filtered = FilterPackage(result, access.AccessibleBranchIds, options.TodayLocalDate);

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
        RequireFullSalonAccess(access);
        ValidateAllCommandBranches(access, command.Branches.Select(item => item.BranchId));

        return await CreateSalonWideInner(scope).CreatePackageAsync(command, cancellationToken);
    }

    public async Task<ServicePackageResult> UpdatePackageAsync(
        UpdateServicePackageCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        RequireFullSalonAccess(access);
        ValidateAllCommandBranches(access, command.Branches.Select(item => item.BranchId));

        return await CreateSalonWideInner(scope).UpdatePackageAsync(command, cancellationToken);
    }

    public async Task<ServicePackageResult> ChangePackageStatusAsync(
        ChangeServicePackageStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        RequireFullSalonAccess(access);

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
        ValidateAccessibleBranch(access, branchId);

        var result = await CreateSalonWideInner(scope).GetBranchPriceOverridesAsync(
            branchId,
            serviceId,
            includeInactive,
            cancellationToken);

        return result with
        {
            Items = result.Items
                .Where(item => access.AccessibleBranchIds.Contains(item.BranchId))
                .ToArray()
        };
    }

    public async Task<BranchServicePriceOverrideResult> CreateBranchPriceOverrideAsync(
        CreateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateAccessibleBranch(access, command.BranchId);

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
        ValidateAccessibleBranch(access, command.BranchId);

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
        ValidateAccessibleBranch(access, existingBranchId);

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
        ValidateAccessibleBranch(access, branchId);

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

        var accessibleBranchIds = await _dbContext.UserBranchAccess
            .AsNoTracking()
            .Where(item =>
                item.UserId == scope.UserId &&
                item.IsActive &&
                item.Branch.SalonId == scope.SalonId &&
                item.Branch.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        if (accessibleBranchIds.Length == 0)
        {
            throw new ServicePackageConflictException(
                "The authenticated user has no active branch access.");
        }

        var accessibleSet = accessibleBranchIds.ToHashSet();
        var hasFullSalonAccess = salonBranchIds.Length > 0 &&
            salonBranchIds.All(accessibleSet.Contains);

        return new BranchAccess(accessibleSet, hasFullSalonAccess);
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

    private static void ValidateAccessibleBranch(
        BranchAccess access,
        Guid? branchId)
    {
        if (branchId is Guid requestedBranchId &&
            !access.AccessibleBranchIds.Contains(requestedBranchId))
        {
            throw new ServicePackageNotFoundException("Branch was not found.");
        }
    }

    private static void ValidateAllCommandBranches(
        BranchAccess access,
        IEnumerable<Guid> branchIds)
    {
        if (branchIds.Any(id => !access.AccessibleBranchIds.Contains(id)))
        {
            throw new ServicePackageNotFoundException("Branch was not found.");
        }
    }

    private static void RequireFullSalonAccess(BranchAccess access)
    {
        if (!access.HasFullSalonAccess)
        {
            throw new ServicePackageConflictException(
                "Service package master changes require access to every salon branch. Branch-scoped users can manage branch service prices only.");
        }
    }

    private static ServicePackageResult FilterPackage(
        ServicePackageResult value,
        IReadOnlySet<Guid> accessibleBranchIds,
        DateOnly today)
    {
        var branches = value.Branches
            .Where(item => accessibleBranchIds.Contains(item.BranchId))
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
            : "Package is not currently available in an accessible active branch.";
    }

    private sealed record CurrentScope(Guid UserId, Guid SalonId);

    private sealed record BranchAccess(
        IReadOnlySet<Guid> AccessibleBranchIds,
        bool HasFullSalonAccess);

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
