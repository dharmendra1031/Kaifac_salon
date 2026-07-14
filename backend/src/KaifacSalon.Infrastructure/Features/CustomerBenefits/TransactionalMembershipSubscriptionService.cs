using System.Data;
using KaifacSalon.Application.Features.CustomerBenefits;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerBenefits;

public sealed class TransactionalMembershipSubscriptionService(
    KaifacSalonDbContext dbContext,
    ScopedMembershipSubscriptionManagementService innerService)
    : IMembershipSubscriptionManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ScopedMembershipSubscriptionManagementService _innerService = innerService;

    public Task<MembershipSubscriptionOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default) =>
        _innerService.GetOptionsAsync(cancellationToken);

    public Task<IReadOnlyCollection<MembershipSubscriptionCustomerOptionResult>> SearchCustomersAsync(
        string search,
        int limit,
        CancellationToken cancellationToken = default) =>
        _innerService.SearchCustomersAsync(search, limit, cancellationToken);

    public Task<MembershipSubscriptionListResult> GetSubscriptionsAsync(
        int page,
        int pageSize,
        Guid? branchId,
        Guid? customerId,
        Guid? membershipPlanId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default) =>
        _innerService.GetSubscriptionsAsync(
            page,
            pageSize,
            branchId,
            customerId,
            membershipPlanId,
            status,
            search,
            cancellationToken);

    public Task<MembershipSubscriptionResult> GetSubscriptionAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _innerService.GetSubscriptionAsync(id, cancellationToken);

    public Task<MembershipSubscriptionResult> CreateSubscriptionAsync(
        CreateMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            token => _innerService.CreateSubscriptionAsync(command, token),
            cancellationToken);

    public Task<MembershipSubscriptionResult> RenewSubscriptionAsync(
        RenewMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            token => _innerService.RenewSubscriptionAsync(command, token),
            cancellationToken);

    public Task<MembershipSubscriptionResult> CancelSubscriptionAsync(
        CancelMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(
            token => _innerService.CancelSubscriptionAsync(command, token),
            cancellationToken);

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
                    // Preserve the original module failure. Transaction disposal is the
                    // final cleanup path when rollback itself cannot be completed.
                }

                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }
}
