using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Loyalty;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Loyalty;

public sealed class ScopedLoyaltyManagementService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    LoyaltyManagementService innerService)
    : ILoyaltyManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly LoyaltyManagementService _innerService = innerService;

    public Task<LoyaltyOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default) =>
        _innerService.GetOptionsAsync(cancellationToken);

    public Task<IReadOnlyCollection<LoyaltyCustomerOptionResult>> SearchCustomersAsync(
        string search,
        int limit,
        CancellationToken cancellationToken = default) =>
        _innerService.SearchCustomersAsync(search, limit, cancellationToken);

    public Task<LoyaltyAccountDetailResult> GetAccountAsync(
        Guid customerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _innerService.GetAccountAsync(customerId, page, pageSize, cancellationToken);

    public Task<LoyaltyTransactionListResult> GetTransactionsAsync(
        int page,
        int pageSize,
        Guid? customerId,
        Guid? branchId,
        string? transactionType,
        string? search,
        CancellationToken cancellationToken = default) =>
        _innerService.GetTransactionsAsync(
            page,
            pageSize,
            customerId,
            branchId,
            transactionType,
            search,
            cancellationToken);

    public Task<LoyaltyTransactionResult> EarnAsync(
        EarnLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.EarnAsync(command, cancellationToken);

    public Task<LoyaltyTransactionResult> RedeemAsync(
        RedeemLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.RedeemAsync(command, cancellationToken);

    public Task<LoyaltyTransactionResult> ExpireAsync(
        ExpireLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ExpireAsync(command, cancellationToken);

    public Task<LoyaltyTransactionResult> AdjustAsync(
        AdjustLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.AdjustAsync(command, cancellationToken);

    public async Task<LoyaltyTransactionResult> ReverseAsync(
        ReverseLoyaltyTransactionCommand command,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateAndThrow(command);
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new LoyaltyAuthenticationException();
        }

        var originalBranchId = await _dbContext.LoyaltyTransactions
            .AsNoTracking()
            .Where(item => item.Id == command.TransactionId && item.SalonId == salonId)
            .Select(item => (Guid?)item.BranchId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new LoyaltyNotFoundException("Loyalty transaction was not found.");

        if (command.BranchId != originalBranchId)
        {
            throw new LoyaltyConflictException(
                "A loyalty reversal must be recorded in the original transaction branch.");
        }

        return await _innerService.ReverseAsync(command, cancellationToken);
    }
}
