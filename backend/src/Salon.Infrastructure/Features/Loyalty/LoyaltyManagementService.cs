using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Abstractions;
using Salon.Application.Features.Customers;
using Salon.Application.Features.Loyalty;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Loyalty;

public sealed class LoyaltyManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : ILoyaltyManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<LoyaltyOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var (scope, access) = await GetScopeAndAccessAsync(cancellationToken);
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .ThenBy(item => item.Code)
            .Select(item => new LoyaltyBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                item.IsActive,
                access.AdjustableBranchIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);

        return new LoyaltyOptionsResult(branches);
    }

    public async Task<IReadOnlyCollection<LoyaltyCustomerOptionResult>> SearchCustomersAsync(
        string search,
        int limit,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateCustomerSearchAndThrow(search, limit);
        var (scope, _) = await GetScopeAndAccessAsync(cancellationToken);
        var normalizedSearch = search.Trim();
        var phoneSearch = await NormalizePhoneSearchAsync(
            scope.SalonId,
            normalizedSearch,
            cancellationToken);

        var query =
            from customer in _dbContext.Customers.AsNoTracking()
            join account in _dbContext.LoyaltyAccounts.AsNoTracking()
                on new { CustomerId = customer.Id, customer.SalonId }
                equals new { account.CustomerId, account.SalonId }
                into accountRows
            from account in accountRows.DefaultIfEmpty()
            where customer.SalonId == scope.SalonId &&
                  customer.IsActive &&
                  customer.DeletedAtUtc == null &&
                  (customer.Code.Contains(normalizedSearch) ||
                   customer.FullName.Contains(normalizedSearch) ||
                   (phoneSearch != null && customer.MobileNormalized.Contains(phoneSearch)))
            orderby customer.FullName, customer.Code
            select new LoyaltyCustomerOptionResult(
                customer.Id,
                customer.Code,
                customer.FullName,
                customer.MobileNormalized,
                account == null ? 0 : account.CurrentPoints);

        return await query.Take(limit).ToListAsync(cancellationToken);
    }

    public async Task<LoyaltyAccountDetailResult> GetAccountAsync(
        long customerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateAccountRequestAndThrow(customerId, page, pageSize);
        var (scope, access) = await GetScopeAndAccessAsync(cancellationToken);
        var customer = await GetCustomerAsync(
            scope.SalonId,
            customerId,
            requireActive: false,
            cancellationToken);
        var account = await _dbContext.LoyaltyAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.SalonId == scope.SalonId && item.CustomerId == customerId,
                cancellationToken);

        var allCustomerTransactions = _dbContext.LoyaltyTransactions
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.CustomerId == customerId);

        var aggregates = await allCustomerTransactions
            .GroupBy(_ => 1)
            .Select(group => new LoyaltyAggregates(
                group.Sum(item =>
                    item.TransactionType == LoyaltyTransactionTypeCodes.Earn
                        ? item.PointsDelta
                        : 0),
                group.Sum(item =>
                    item.TransactionType == LoyaltyTransactionTypeCodes.Redeem
                        ? -item.PointsDelta
                        : 0),
                group.Sum(item =>
                    item.TransactionType == LoyaltyTransactionTypeCodes.Expire
                        ? -item.PointsDelta
                        : 0),
                group.Sum(item =>
                    item.TransactionType == LoyaltyTransactionTypeCodes.Adjustment
                        ? item.PointsDelta
                        : 0),
                group.Sum(item =>
                    item.TransactionType == LoyaltyTransactionTypeCodes.Reversal
                        ? item.PointsDelta
                        : 0)))
            .SingleOrDefaultAsync(cancellationToken)
            ?? new LoyaltyAggregates(0, 0, 0, 0, 0);

        var visibleTransactions = LoyaltyTransactionQuery(asTracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.CustomerId == customerId &&
                access.ReadableBranchIds.Contains(item.BranchId));
        var totalCount = await visibleTransactions.CountAsync(cancellationToken);
        var items = await visibleTransactions
            .OrderByDescending(item => item.OccurredAtUtc)
            .ThenByDescending(item => item.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var summary = new LoyaltyAccountSummaryResult(
            account?.Id,
            customer.Id,
            customer.Code,
            customer.FullName,
            customer.MobileNormalized,
            account?.CurrentPoints ?? 0,
            aggregates.Earned,
            aggregates.Redeemed,
            aggregates.Expired,
            aggregates.Adjusted,
            aggregates.Reversed,
            account?.LastTransactionAtUtc,
            account?.VersionNumber ?? 0);

        return new LoyaltyAccountDetailResult(
            summary,
            page,
            pageSize,
            totalCount,
            GetTotalPages(totalCount, pageSize),
            items.Select(MapTransaction).ToArray());
    }

    public async Task<LoyaltyTransactionListResult> GetTransactionsAsync(
        int page,
        int pageSize,
        long? customerId,
        long? branchId,
        string? transactionType,
        string? search,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateTransactionListAndThrow(
            page,
            pageSize,
            transactionType,
            search);
        var (scope, access) = await GetScopeAndAccessAsync(cancellationToken);
        ValidateReadableBranch(access, branchId);

        var normalizedSearch = NormalizeOptional(search);
        var phoneSearch = normalizedSearch is null
            ? null
            : await NormalizePhoneSearchAsync(
                scope.SalonId,
                normalizedSearch,
                cancellationToken);
        var normalizedType = NormalizeOptional(transactionType)?.ToUpperInvariant();

        var query = LoyaltyTransactionQuery(asTracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.ReadableBranchIds.Contains(item.BranchId));

        if (customerId is long selectedCustomerId)
        {
            query = query.Where(item => item.CustomerId == selectedCustomerId);
        }

        if (branchId is long selectedBranchId)
        {
            query = query.Where(item => item.BranchId == selectedBranchId);
        }

        if (normalizedType is not null)
        {
            query = query.Where(item => item.TransactionType == normalizedType);
        }

        if (normalizedSearch is not null)
        {
            query = query.Where(item =>
                item.Customer.Code.Contains(normalizedSearch) ||
                item.Customer.FullName.Contains(normalizedSearch) ||
                (phoneSearch != null && item.Customer.MobileNormalized.Contains(phoneSearch)) ||
                item.Reason.Contains(normalizedSearch) ||
                item.IdempotencyKey.Contains(normalizedSearch) ||
                (item.ReferenceId != null && item.ReferenceId.Contains(normalizedSearch)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(item => item.OccurredAtUtc)
            .ThenByDescending(item => item.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new LoyaltyTransactionListResult(
            page,
            pageSize,
            totalCount,
            GetTotalPages(totalCount, pageSize),
            items.Select(MapTransaction).ToArray());
    }

    public Task<LoyaltyTransactionResult> EarnAsync(
        EarnLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateAndThrow(command);
        return ExecuteMovementAsync(
            command.CustomerId,
            command.BranchId,
            LoyaltyTransactionTypeCodes.Earn,
            command.Points,
            command.Reason,
            command.IdempotencyKey,
            command.ReferenceType,
            command.ReferenceId,
            reversesTransactionId: null,
            cancellationToken);
    }

    public Task<LoyaltyTransactionResult> RedeemAsync(
        RedeemLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateAndThrow(command);
        return ExecuteMovementAsync(
            command.CustomerId,
            command.BranchId,
            LoyaltyTransactionTypeCodes.Redeem,
            -command.Points,
            command.Reason,
            command.IdempotencyKey,
            command.ReferenceType,
            command.ReferenceId,
            reversesTransactionId: null,
            cancellationToken);
    }

    public Task<LoyaltyTransactionResult> ExpireAsync(
        ExpireLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateAndThrow(command);
        return ExecuteMovementAsync(
            command.CustomerId,
            command.BranchId,
            LoyaltyTransactionTypeCodes.Expire,
            -command.Points,
            command.Reason,
            command.IdempotencyKey,
            command.ReferenceType,
            command.ReferenceId,
            reversesTransactionId: null,
            cancellationToken);
    }

    public Task<LoyaltyTransactionResult> AdjustAsync(
        AdjustLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateAndThrow(command);
        return ExecuteMovementAsync(
            command.CustomerId,
            command.BranchId,
            LoyaltyTransactionTypeCodes.Adjustment,
            command.PointsDelta,
            command.Reason,
            command.IdempotencyKey,
            command.ReferenceType,
            command.ReferenceId,
            reversesTransactionId: null,
            cancellationToken);
    }

    public async Task<LoyaltyTransactionResult> ReverseAsync(
        ReverseLoyaltyTransactionCommand command,
        CancellationToken cancellationToken = default)
    {
        LoyaltyValidators.ValidateAndThrow(command);
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            LoyaltyScope? scope = null;
            var requestHash = string.Empty;
            try
            {
                var scopeAndAccess = await GetScopeAndAccessAsync(cancellationToken);
                scope = scopeAndAccess.Scope;
                var access = scopeAndAccess.Access;
                ValidateAdjustableBranch(access, command.BranchId);
                requestHash = ComputeRequestHash(
                    LoyaltyTransactionTypeCodes.Reversal,
                    command.TransactionId,
                    command.BranchId,
                    pointsDelta: 0,
                    command.Reason,
                    command.IdempotencyKey,
                    referenceType: null,
                    referenceId: null);

                var existing = await GetByIdempotencyKeyAsync(
                    scope.SalonId,
                    command.IdempotencyKey,
                    cancellationToken);
                if (existing is not null)
                {
                    ValidateIdempotentRetry(existing, requestHash);
                    ValidateAdjustableBranch(access, existing.BranchId);
                    await transaction.CommitAsync(cancellationToken);
                    return MapTransaction(existing);
                }

                var original = await LoyaltyTransactionQuery(asTracking: false)
                    .SingleOrDefaultAsync(
                        item =>
                            item.Id == command.TransactionId &&
                            item.SalonId == scope.SalonId,
                        cancellationToken)
                    ?? throw new LoyaltyNotFoundException(
                        "Loyalty transaction was not found.");
                ValidateReadableBranch(access, original.BranchId);

                if (original.TransactionType == LoyaltyTransactionTypeCodes.Reversal)
                {
                    throw new LoyaltyConflictException(
                        "A reversal transaction cannot be reversed again.");
                }

                var alreadyReversed = await _dbContext.LoyaltyTransactions
                    .AsNoTracking()
                    .AnyAsync(
                        item =>
                            item.SalonId == scope.SalonId &&
                            item.ReversesTransactionId == original.Id,
                        cancellationToken);
                if (alreadyReversed)
                {
                    throw new LoyaltyConflictException(
                        "This loyalty transaction has already been reversed.");
                }

                var reversalDelta = checked(-original.PointsDelta);
                var account = await _dbContext.LoyaltyAccounts
                    .SingleAsync(
                        item =>
                            item.Id == original.LoyaltyAccountId &&
                            item.SalonId == scope.SalonId,
                        cancellationToken);
                var customer = await GetCustomerAsync(
                    scope.SalonId,
                    original.CustomerId,
                    requireActive: false,
                    cancellationToken);
                var balanceBefore = account.CurrentPoints;
                var balanceAfter = AddPointsOrThrow(balanceBefore, reversalDelta);
                var occurredAtUtc = DateTime.UtcNow;
                var branch = await GetActiveBranchAsync(
                    scope.SalonId,
                    command.BranchId,
                    cancellationToken);

                var reversal = new LoyaltyTransaction
                {
                    SalonId = scope.SalonId,
                    LoyaltyAccountId = account.Id,
                    CustomerId = original.CustomerId,
                    BranchId = branch.Id,
                    ReversesTransactionId = original.Id,
                    TransactionType = LoyaltyTransactionTypeCodes.Reversal,
                    PointsDelta = reversalDelta,
                    BalanceBefore = balanceBefore,
                    BalanceAfter = balanceAfter,
                    SourceType = LoyaltySourceTypeCodes.Manual,
                    ReferenceType = "LOYALTY_TRANSACTION",
                    ReferenceId = original.Id.ToString(),
                    Reason = command.Reason.Trim(),
                    IdempotencyKey = command.IdempotencyKey.Trim(),
                    RequestHash = requestHash,
                    OccurredAtUtc = occurredAtUtc,
                    CreatedByUserId = scope.UserId,
                    Customer = customer,
                    Branch = branch,
                    LoyaltyAccount = account
                };

                account.CurrentPoints = balanceAfter;
                account.LastTransactionAtUtc = occurredAtUtc;
                account.UpdatedByUserId = scope.UserId;
                _dbContext.LoyaltyTransactions.Add(reversal);
                await _dbContext.SaveChangesAsync(cancellationToken);

                AddAudit(scope, branch.Id, reversal);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return MapTransaction(reversal);
            }
            catch (DbUpdateConcurrencyException)
            {
                await RollbackAndClearAsync(transaction);
                throw new LoyaltyConcurrencyException();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                await RollbackAndClearAsync(transaction);
                if (scope is not null)
                {
                    var existing = await GetByIdempotencyKeyAsync(
                        scope.SalonId,
                        command.IdempotencyKey,
                        cancellationToken);
                    if (existing is not null)
                    {
                        ValidateIdempotentRetry(existing, requestHash);
                        return MapTransaction(existing);
                    }
                }

                throw new LoyaltyConflictException(
                    "This loyalty request or reversal has already been recorded.");
            }
            catch
            {
                await RollbackAndClearAsync(transaction);
                throw;
            }
        });
    }

    private async Task<LoyaltyTransactionResult> ExecuteMovementAsync(
        long customerId,
        long branchId,
        string transactionType,
        long pointsDelta,
        string reason,
        string idempotencyKey,
        string? referenceType,
        string? referenceId,
        long? reversesTransactionId,
        CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            LoyaltyScope? scope = null;
            var requestHash = string.Empty;
            try
            {
                var scopeAndAccess = await GetScopeAndAccessAsync(cancellationToken);
                scope = scopeAndAccess.Scope;
                var access = scopeAndAccess.Access;
                ValidateAdjustableBranch(access, branchId);
                requestHash = ComputeRequestHash(
                    transactionType,
                    customerId,
                    branchId,
                    pointsDelta,
                    reason,
                    idempotencyKey,
                    referenceType,
                    referenceId);

                var existing = await GetByIdempotencyKeyAsync(
                    scope.SalonId,
                    idempotencyKey,
                    cancellationToken);
                if (existing is not null)
                {
                    ValidateIdempotentRetry(existing, requestHash);
                    ValidateAdjustableBranch(access, existing.BranchId);
                    await transaction.CommitAsync(cancellationToken);
                    return MapTransaction(existing);
                }

                var customer = await GetCustomerAsync(
                    scope.SalonId,
                    customerId,
                    requireActive: true,
                    cancellationToken);
                var branch = await GetActiveBranchAsync(
                    scope.SalonId,
                    branchId,
                    cancellationToken);
                var account = await _dbContext.LoyaltyAccounts
                    .SingleOrDefaultAsync(
                        item =>
                            item.SalonId == scope.SalonId &&
                            item.CustomerId == customerId,
                        cancellationToken);

                if (account is null)
                {
                    account = new LoyaltyAccount
                    {
                        SalonId = scope.SalonId,
                        CustomerId = customer.Id,
                        CurrentPoints = 0,
                        CreatedByUserId = scope.UserId,
                        Customer = customer
                    };
                    _dbContext.LoyaltyAccounts.Add(account);
                }

                var balanceBefore = account.CurrentPoints;
                var balanceAfter = AddPointsOrThrow(balanceBefore, pointsDelta);
                var occurredAtUtc = DateTime.UtcNow;
                var loyaltyTransaction = new LoyaltyTransaction
                {
                    SalonId = scope.SalonId,
                    LoyaltyAccountId = account.Id,
                    CustomerId = customer.Id,
                    BranchId = branch.Id,
                    ReversesTransactionId = reversesTransactionId,
                    TransactionType = transactionType,
                    PointsDelta = pointsDelta,
                    BalanceBefore = balanceBefore,
                    BalanceAfter = balanceAfter,
                    SourceType = LoyaltySourceTypeCodes.Manual,
                    ReferenceType = NormalizeOptional(referenceType)?.ToUpperInvariant(),
                    ReferenceId = NormalizeOptional(referenceId),
                    Reason = reason.Trim(),
                    IdempotencyKey = idempotencyKey.Trim(),
                    RequestHash = requestHash,
                    OccurredAtUtc = occurredAtUtc,
                    CreatedByUserId = scope.UserId,
                    Customer = customer,
                    Branch = branch,
                    LoyaltyAccount = account
                };

                account.CurrentPoints = balanceAfter;
                account.LastTransactionAtUtc = occurredAtUtc;
                account.UpdatedByUserId = scope.UserId;
                _dbContext.LoyaltyTransactions.Add(loyaltyTransaction);
                await _dbContext.SaveChangesAsync(cancellationToken);

                AddAudit(scope, branch.Id, loyaltyTransaction);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return MapTransaction(loyaltyTransaction);
            }
            catch (DbUpdateConcurrencyException)
            {
                await RollbackAndClearAsync(transaction);
                throw new LoyaltyConcurrencyException();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                await RollbackAndClearAsync(transaction);
                if (scope is not null)
                {
                    var existing = await GetByIdempotencyKeyAsync(
                        scope.SalonId,
                        idempotencyKey,
                        cancellationToken);
                    if (existing is not null)
                    {
                        ValidateIdempotentRetry(existing, requestHash);
                        return MapTransaction(existing);
                    }
                }

                throw new LoyaltyConflictException(
                    "This loyalty request has already been recorded.");
            }
            catch
            {
                await RollbackAndClearAsync(transaction);
                throw;
            }
        });
    }

    private IQueryable<LoyaltyTransaction> LoyaltyTransactionQuery(bool asTracking)
    {
        IQueryable<LoyaltyTransaction> query = _dbContext.LoyaltyTransactions
            .Include(item => item.Customer)
            .Include(item => item.Branch)
            .Include(item => item.ReversalTransactions);
        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<LoyaltyTransaction?> GetByIdempotencyKeyAsync(
        long salonId,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        await LoyaltyTransactionQuery(asTracking: false)
            .SingleOrDefaultAsync(
                item =>
                    item.SalonId == salonId &&
                    item.IdempotencyKey == idempotencyKey.Trim(),
                cancellationToken);

    private async Task<Customer> GetCustomerAsync(
        long salonId,
        long customerId,
        bool requireActive,
        CancellationToken cancellationToken) =>
        await _dbContext.Customers
            .SingleOrDefaultAsync(
                item =>
                    item.Id == customerId &&
                    item.SalonId == salonId &&
                    item.DeletedAtUtc == null &&
                    (!requireActive || item.IsActive),
                cancellationToken)
        ?? throw new LoyaltyNotFoundException(
            requireActive
                ? "Active customer was not found."
                : "Customer was not found.");

    private async Task<Branch> GetActiveBranchAsync(
        long salonId,
        long branchId,
        CancellationToken cancellationToken) =>
        await _dbContext.Branches
            .SingleOrDefaultAsync(
                item =>
                    item.Id == branchId &&
                    item.SalonId == salonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null,
                cancellationToken)
        ?? throw new LoyaltyNotFoundException("Active branch was not found.");

    private async Task<(LoyaltyScope Scope, LoyaltyAccess Access)> GetScopeAndAccessAsync(
        CancellationToken cancellationToken)
    {
        var scope = GetScope();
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
                  (assignment.ScopeType == "SALON" || assignment.ScopeType == "BRANCH") &&
                  (permission.Code == LoyaltyPermissionCodes.View ||
                   permission.Code == LoyaltyPermissionCodes.Adjust ||
                   permission.Code == LoyaltyPermissionCodes.Manage)
            select new ScopedLoyaltyPermission(
                assignment.ScopeType,
                assignment.ScopeId,
                permission.Code))
            .ToListAsync(cancellationToken);

        var hasSalonView = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == LoyaltyPermissionCodes.View);
        var hasSalonAdjust = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == LoyaltyPermissionCodes.Adjust);
        var branchViewIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == LoyaltyPermissionCodes.View)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var branchAdjustIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == LoyaltyPermissionCodes.Adjust)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var userBranchSet = userBranchIds.ToHashSet();
        var readableBranchIds = salonBranchIds
            .Where(id =>
                userBranchSet.Contains(id) &&
                (hasSalonView || branchViewIds.Contains(id)))
            .ToHashSet();
        var adjustableBranchIds = salonBranchIds
            .Where(id =>
                readableBranchIds.Contains(id) &&
                (hasSalonAdjust || branchAdjustIds.Contains(id)))
            .ToHashSet();

        if (readableBranchIds.Count == 0)
        {
            throw new LoyaltyConflictException(
                "The authenticated user has no readable branch access for loyalty.");
        }

        return (scope, new LoyaltyAccess(readableBranchIds, adjustableBranchIds));
    }

    private LoyaltyScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new LoyaltyAuthenticationException();
        }

        return new LoyaltyScope(userId, salonId);
    }

    private async Task<string?> NormalizePhoneSearchAsync(
        long salonId,
        string search,
        CancellationToken cancellationToken)
    {
        if (!CustomerPhoneText.IsPhoneLikeSearch(search))
        {
            return null;
        }

        var rules = await _dbContext.Salons
            .AsNoTracking()
            .Where(item =>
                item.Id == salonId &&
                item.DeletedAtUtc == null &&
                item.CountryProfile.IsActive &&
                item.CountryProfile.DeletedAtUtc == null)
            .Select(item => new PhoneSearchRules(
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMaxLength ?? 0))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new LoyaltyConflictException(
                "Salon country and phone rules are not configured.");

        if (CustomerPhoneText.ExtractAsciiDigits(rules.PhoneCountryCode).Length == 0 ||
            rules.MaximumLocalLength is < 1 or > 30)
        {
            throw new LoyaltyConflictException(
                "Salon phone rules are invalid. Configure a country prefix and valid phone length.");
        }

        var digits = CustomerPhoneText.NormalizeSearchDigits(
            search,
            rules.PhoneCountryCode,
            rules.MaximumLocalLength);
        return digits.Length == 0 ? null : digits;
    }

    private static LoyaltyTransactionResult MapTransaction(LoyaltyTransaction item) =>
        new(
            item.Id,
            item.LoyaltyAccountId,
            item.CustomerId,
            item.Customer.Code,
            item.Customer.FullName,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.TransactionType,
            item.PointsDelta,
            item.BalanceBefore,
            item.BalanceAfter,
            item.SourceType,
            item.ReferenceType,
            item.ReferenceId,
            item.Reason,
            item.IdempotencyKey,
            item.ReversesTransactionId,
            item.ReversalTransactions.Select(reversal => (long?)reversal.Id).SingleOrDefault(),
            item.OccurredAtUtc,
            item.VersionNumber);

    private void AddAudit(
        LoyaltyScope scope,
        long branchId,
        LoyaltyTransaction transaction)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId,
            UserId = scope.UserId,
            Action = $"LOYALTY_{transaction.TransactionType}",
            EntityName = nameof(LoyaltyTransaction),
            EntityId = transaction.Id.ToString(),
            MetadataJson = JsonSerializer.Serialize(new
            {
                transaction.CustomerId,
                transaction.BranchId,
                transaction.PointsDelta,
                transaction.BalanceBefore,
                transaction.BalanceAfter,
                transaction.ReferenceType,
                transaction.ReferenceId,
                transaction.ReversesTransactionId
            })
        });
    }

    private static long AddPointsOrThrow(long currentPoints, long pointsDelta)
    {
        long nextPoints;
        try
        {
            nextPoints = checked(currentPoints + pointsDelta);
        }
        catch (OverflowException)
        {
            throw new LoyaltyConflictException(
                "The loyalty points balance exceeds the supported range.");
        }

        if (nextPoints < 0)
        {
            throw new LoyaltyConflictException(
                "The customer does not have enough loyalty points for this transaction.");
        }

        return nextPoints;
    }

    private static string ComputeRequestHash(
        string transactionType,
        long subjectId,
        long branchId,
        long pointsDelta,
        string reason,
        string idempotencyKey,
        string? referenceType,
        string? referenceId)
    {
        var canonical = string.Join(
            '|',
            transactionType.Trim().ToUpperInvariant(),
            subjectId.ToString(global::System.Globalization.CultureInfo.InvariantCulture),
            branchId.ToString(global::System.Globalization.CultureInfo.InvariantCulture),
            pointsDelta.ToString(global::System.Globalization.CultureInfo.InvariantCulture),
            reason.Trim(),
            idempotencyKey.Trim(),
            NormalizeOptional(referenceType)?.ToUpperInvariant() ?? string.Empty,
            NormalizeOptional(referenceId) ?? string.Empty);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static void ValidateIdempotentRetry(
        LoyaltyTransaction existing,
        string requestHash)
    {
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
        {
            throw new LoyaltyConflictException(
                "The idempotency key was already used for a different loyalty request.");
        }
    }

    private static void ValidateReadableBranch(LoyaltyAccess access, long? branchId)
    {
        if (branchId is long selectedBranchId &&
            !access.ReadableBranchIds.Contains(selectedBranchId))
        {
            throw new LoyaltyNotFoundException("Branch was not found.");
        }
    }

    private static void ValidateAdjustableBranch(LoyaltyAccess access, long branchId)
    {
        if (!access.AdjustableBranchIds.Contains(branchId))
        {
            throw new LoyaltyNotFoundException(
                "Branch was not found or loyalty adjustments are not allowed.");
        }
    }

    private async Task RollbackAndClearAsync(
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch
        {
            // Preserve the original failure; disposal is the final cleanup path.
        }

        _dbContext.ChangeTracker.Clear();
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private static int GetTotalPages(int totalCount, int pageSize) =>
        totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record LoyaltyScope(long UserId, long SalonId);

    private sealed record LoyaltyAccess(
        IReadOnlySet<long> ReadableBranchIds,
        IReadOnlySet<long> AdjustableBranchIds);

    private sealed record ScopedLoyaltyPermission(
        string ScopeType,
        long ScopeId,
        string PermissionCode);

    private sealed record PhoneSearchRules(
        string PhoneCountryCode,
        int MaximumLocalLength);

    private sealed record LoyaltyAggregates(
        long Earned,
        long Redeemed,
        long Expired,
        long Adjusted,
        long Reversed);
}
