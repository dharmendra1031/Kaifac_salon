using Salon.Application.Features.Loyalty;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosReturnService
{
    private async Task ReverseReturnedBenefitsAsync(
        PosScope scope,
        SalonInvoice invoice,
        SalesReturn postedReturn,
        CancellationToken cancellationToken)
    {
        var returnedByLine = invoice.Returns
            .Where(item => item.Status == SalesReturnStatuses.Posted)
            .SelectMany(item => item.Lines)
            .Concat(postedReturn.Lines)
            .GroupBy(item => item.InvoiceLineId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.ReturnedQuantity));
        var fullyReturnedLineIds = invoice.Lines
            .Where(line => returnedByLine.GetValueOrDefault(line.Id) == line.Quantity)
            .Select(line => line.Id)
            .ToHashSet();
        var fullyRefunded =
            invoice.RefundedAmount + postedReturn.ReturnTotalAmount == invoice.PaidAmount;

        await CancelPurchasedBenefitsAsync(
            scope,
            invoice,
            postedReturn,
            postedReturn.Reason,
            cancellationToken);
        await ReverseLoyaltyAsync(
            scope,
            invoice,
            postedReturn.Id,
            fullyRefunded,
            fullyReturnedLineIds,
            cancellationToken);
    }

    private async Task CancelPurchasedBenefitsAsync(
        PosScope scope,
        SalonInvoice invoice,
        SalesReturn? postedReturn,
        string reason,
        CancellationToken cancellationToken)
    {
        var lineIds = postedReturn is null
            ? invoice.Lines.Select(item => item.Id).ToHashSet()
            : postedReturn.Lines.Select(item => item.InvoiceLineId).ToHashSet();

        var subscriptions = await _dbContext.MembershipSubscriptions
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.PurchaseInvoiceId == invoice.Id &&
                item.PurchaseInvoiceLineId != null &&
                lineIds.Contains(item.PurchaseInvoiceLineId.Value))
            .ToListAsync(cancellationToken);
        foreach (var subscription in subscriptions)
        {
            if (subscription.CustomerId != invoice.CustomerId)
            {
                throw new PosConflictException(
                    "Membership purchase customer does not match the invoice customer.");
            }
            if (await _dbContext.MembershipSubscriptions.AsNoTracking().AnyAsync(
                    item => item.RenewedFromSubscriptionId == subscription.Id,
                    cancellationToken))
            {
                throw new PosConflictException(
                    "A renewed membership purchase cannot be returned or voided.");
            }
            if (await _dbContext.InvoiceAdjustments.AsNoTracking().AnyAsync(
                    item => item.MembershipSubscriptionId == subscription.Id,
                    cancellationToken))
            {
                throw new PosConflictException(
                    "A used membership purchase cannot be returned or voided.");
            }

            subscription.CancelledAtUtc = DateTime.UtcNow;
            subscription.CancellationReason = reason.Trim();
            subscription.UpdatedByUserId = scope.UserId;
        }

        var packages = await _dbContext.CustomerPackages
            .Include(item => item.Balances)
            .Include(item => item.UsageTransactions)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.PurchaseInvoiceId == invoice.Id &&
                lineIds.Contains(item.PurchaseInvoiceLineId))
            .ToListAsync(cancellationToken);
        foreach (var package in packages)
        {
            if (package.CustomerId != invoice.CustomerId)
            {
                throw new PosConflictException(
                    "Package purchase customer does not match the invoice customer.");
            }

            var reversedIds = package.UsageTransactions
                .Where(item =>
                    item.TransactionType == CustomerPackageUsageTypes.Reversal &&
                    item.ReversesTransactionId != null)
                .Select(item => item.ReversesTransactionId!.Value)
                .ToHashSet();
            if (package.UsageTransactions.Any(item =>
                    item.TransactionType == CustomerPackageUsageTypes.Consume &&
                    !reversedIds.Contains(item.Id)))
            {
                throw new PosConflictException(
                    "A consumed package purchase cannot be returned or voided.");
            }

            foreach (var balance in package.Balances.Where(item => item.RemainingQuantity > 0))
            {
                var before = balance.RemainingQuantity;
                balance.CancelledQuantity += before;
                balance.RemainingQuantity = 0;
                balance.LastTransactionAtUtc = DateTime.UtcNow;
                balance.UpdatedByUserId = scope.UserId;
                package.UsageTransactions.Add(new CustomerPackageUsageTransaction
                {
                    SalonId = scope.SalonId,
                    CustomerPackageId = package.Id,
                    CustomerPackageBalanceId = balance.Id,
                    BranchId = invoice.BranchId,
                    CustomerId = package.CustomerId,
                    ServiceId = balance.ServiceId,
                    InvoiceId = invoice.Id,
                    InvoiceLineId = package.PurchaseInvoiceLineId,
                    InvoiceLineType = InvoiceLineTypes.Package,
                    InvoiceLineItemReferenceId = package.ServicePackageId,
                    SalesReturnId = postedReturn?.Id,
                    TransactionType = CustomerPackageUsageTypes.Cancel,
                    QuantityDelta = -before,
                    BalanceBefore = before,
                    BalanceAfter = 0,
                    IdempotencyKey = Hash(
                        $"{invoice.Id}|PACKAGE_CANCEL|{balance.Id}|{postedReturn?.Id}"),
                    RequestHash = Hash($"{package.Id}|{balance.Id}|{before}|{reason}"),
                    OccurredAtUtc = DateTime.UtcNow,
                    Reason = reason.Trim(),
                    CreatedByUserId = scope.UserId
                });
            }

            package.Status = CustomerPackageStatuses.Cancelled;
            package.CancelledAtUtc = DateTime.UtcNow;
            package.CancellationReason = reason.Trim();
            package.UpdatedByUserId = scope.UserId;
        }
    }

    private async Task ReverseLoyaltyAsync(
        PosScope scope,
        SalonInvoice invoice,
        long? salesReturnId,
        bool fullyRefunded,
        IReadOnlySet<long> fullyReturnedLineIds,
        CancellationToken cancellationToken)
    {
        var transactions = await _dbContext.LoyaltyTransactions
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.InvoiceId == invoice.Id &&
                item.TransactionType != LoyaltyTransactionTypeCodes.Reversal)
            .OrderBy(item => item.OccurredAtUtc)
            .ToListAsync(cancellationToken);
        if (transactions.Count == 0)
            return;
        if (transactions.Any(item => item.CustomerId != invoice.CustomerId))
        {
            throw new PosConflictException(
                "Loyalty transaction customer does not match the invoice customer.");
        }

        var transactionIds = transactions.Select(item => item.Id).ToArray();
        var reversedIds = await _dbContext.LoyaltyTransactions.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.ReversesTransactionId != null &&
                transactionIds.Contains(item.ReversesTransactionId.Value))
            .Select(item => item.ReversesTransactionId!.Value)
            .ToArrayAsync(cancellationToken);
        var reversed = reversedIds.ToHashSet();
        var pending = transactions.Where(item => !reversed.Contains(item.Id)).ToArray();

        if (!fullyRefunded && pending.Any(item => item.InvoiceLineId == null))
        {
            throw new PosConflictException(
                "Invoice-level loyalty effects require a full refund.");
        }

        var eligible = pending
            .Where(item =>
                fullyRefunded ||
                item.InvoiceLineId is long lineId && fullyReturnedLineIds.Contains(lineId))
            .ToArray();
        if (eligible.Length == 0)
            return;

        var accountIds = eligible.Select(item => item.LoyaltyAccountId).Distinct().ToArray();
        var accounts = await _dbContext.LoyaltyAccounts
            .Where(item => item.SalonId == scope.SalonId && accountIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        foreach (var original in eligible)
        {
            var account = accounts[original.LoyaltyAccountId];
            if (account.CustomerId != original.CustomerId)
            {
                throw new PosConflictException(
                    "Loyalty account customer does not match the transaction customer.");
            }

            var delta = -original.PointsDelta;
            var after = account.CurrentPoints + delta;
            if (after < 0)
            {
                throw new PosConflictException(
                    "Loyalty points earned by this sale have already been spent.");
            }

            var before = account.CurrentPoints;
            account.CurrentPoints = after;
            account.LastTransactionAtUtc = DateTime.UtcNow;
            account.UpdatedByUserId = scope.UserId;
            _dbContext.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                SalonId = scope.SalonId,
                LoyaltyAccountId = account.Id,
                CustomerId = original.CustomerId,
                BranchId = invoice.BranchId,
                ReversesTransactionId = original.Id,
                InvoiceId = invoice.Id,
                InvoiceLineId = original.InvoiceLineId,
                SalesReturnId = salesReturnId,
                TransactionType = LoyaltyTransactionTypeCodes.Reversal,
                PointsDelta = delta,
                BalanceBefore = before,
                BalanceAfter = after,
                SourceType = LoyaltySourceTypeCodes.Pos,
                ReferenceType = salesReturnId.HasValue ? "SALES_RETURN" : "INVOICE_VOID",
                ReferenceId = (salesReturnId ?? invoice.Id).ToString(),
                Reason = salesReturnId.HasValue
                    ? "POS return loyalty reversal."
                    : "POS void loyalty reversal.",
                IdempotencyKey = Hash(
                    $"{invoice.Id}|LOYALTY_REVERSAL|{original.Id}|{salesReturnId}"),
                RequestHash = Hash($"{original.Id}|{delta}|{salesReturnId}"),
                OccurredAtUtc = DateTime.UtcNow,
                CreatedByUserId = scope.UserId
            });
        }
    }
}
