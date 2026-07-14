using System.Data;
using KaifacSalon.Application.Features.ServicePackages;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.ServicePackages;

public sealed class TransactionalServicePackageManagementService(
    KaifacSalonDbContext dbContext,
    ScopedServicePackageManagementService scopedService)
    : IServicePackageManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ScopedServicePackageManagementService _scopedService = scopedService;

    public Task<ServicePackageOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default) =>
        _scopedService.GetOptionsAsync(cancellationToken);

    public Task<ServicePackageListResult> GetPackagesAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default) =>
        _scopedService.GetPackagesAsync(
            branchId,
            includeInactive,
            search,
            cancellationToken);

    public Task<ServicePackageResult> GetPackageAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _scopedService.GetPackageAsync(id, cancellationToken);

    public Task<ServicePackageResult> CreatePackageAsync(
        CreateServicePackageCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            transactionToken => _scopedService.CreatePackageAsync(
                command,
                transactionToken),
            cancellationToken);

    public Task<ServicePackageResult> UpdatePackageAsync(
        UpdateServicePackageCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            transactionToken => _scopedService.UpdatePackageAsync(
                command,
                transactionToken),
            cancellationToken);

    public Task<ServicePackageResult> ChangePackageStatusAsync(
        ChangeServicePackageStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            transactionToken => _scopedService.ChangePackageStatusAsync(
                command,
                transactionToken),
            cancellationToken);

    public Task<BranchServicePriceOverrideListResult> GetBranchPriceOverridesAsync(
        Guid? branchId,
        Guid? serviceId,
        bool includeInactive,
        CancellationToken cancellationToken = default) =>
        _scopedService.GetBranchPriceOverridesAsync(
            branchId,
            serviceId,
            includeInactive,
            cancellationToken);

    public Task<BranchServicePriceOverrideResult> CreateBranchPriceOverrideAsync(
        CreateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default) =>
        _scopedService.CreateBranchPriceOverrideAsync(command, cancellationToken);

    public Task<BranchServicePriceOverrideResult> UpdateBranchPriceOverrideAsync(
        UpdateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default) =>
        _scopedService.UpdateBranchPriceOverrideAsync(command, cancellationToken);

    public Task<BranchServicePriceOverrideResult> ChangeBranchPriceOverrideStatusAsync(
        ChangeBranchServicePriceOverrideStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _scopedService.ChangeBranchPriceOverrideStatusAsync(command, cancellationToken);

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
                    // Preserve the original module failure. Disposing the transaction
                    // immediately after this block provides the final cleanup path.
                }

                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }
}
