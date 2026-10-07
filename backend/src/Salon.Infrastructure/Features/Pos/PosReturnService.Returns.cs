using System.Data;
using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosReturnService
{
    public async Task<PosInvoiceResult> ReturnAsync(
        CreatePosReturnCommand command,
        CancellationToken cancellationToken)
    {
        PosValidators.ValidateAndThrow(command);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var key = command.IdempotencyKey.Trim();
        var requestHash = Hash(command);

        var existing = await _dbContext.SalesReturns.AsNoTracking().SingleOrDefaultAsync(item =>
            item.SalonId == scope.SalonId && item.IdempotencyKey == key,
            cancellationToken);
        if (existing is not null)
            return await ReturnIdempotentAsync(existing, requestHash, access, cancellationToken);

        try
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            var invoiceId = await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, cancellationToken);
                var invoice = await LoadInvoiceAsync(scope.SalonId, command.InvoiceId, cancellationToken);
                PosAccessService.EnsureRefundable(access, invoice.BranchId);
                EnsureReturnable(invoice);

                var retry = invoice.Returns.SingleOrDefault(item => item.IdempotencyKey == key);
                if (retry is not null)
                {
                    if (!string.Equals(retry.RequestHash, requestHash, StringComparison.Ordinal))
                        throw new PosConflictException("The idempotency key was used for a different POS return.");
                    await transaction.CommitAsync(cancellationToken);
                    return invoice.Id;
                }

                var runtime = await _runtimeResolver.ResolveAsync(
                    scope.SalonId, invoice.BranchId, cancellationToken);
                var postedReturn = await CreateReturnAsync(
                    scope, runtime, invoice, command, key, requestHash, cancellationToken);

                // Return/refund/stock/benefit records scalar SalesReturnId aur SalesReturnLineId
                // copy karte hain. Pehle return graph persist karke SQL identities materialize karo.
                _dbContext.SalesReturns.Add(postedReturn);
                await _dbContext.SaveChangesAsync(cancellationToken);

                await AddRefundsAsync(
                    scope, runtime, invoice, postedReturn, command.Refunds, key, cancellationToken);
                await PostReturnStockAsync(
                    scope, runtime, invoice, postedReturn, key, cancellationToken);
                await ReverseReturnedBenefitsAsync(scope, invoice, postedReturn, cancellationToken);
                UpdateInvoiceForRefund(invoice, postedReturn, scope);
                await RecalculateLastVisitAsync(invoice, scope, cancellationToken);
                AddAuditAndOutbox("POS_RETURN_POSTED", invoice, postedReturn.Id, scope);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return invoice.Id;
            });
            return await _invoiceReader.GetAsync(scope.SalonId, invoiceId, cancellationToken);
        }
        catch (InventoryPurchaseConflictException exception)
        {
            throw new PosConflictException(exception.Message);
        }
        catch (InventoryPurchaseNotFoundException exception)
        {
            throw new PosNotFoundException(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PosConcurrencyException();
        }
        catch (DbUpdateException)
        {
            _dbContext.ChangeTracker.Clear();
            existing = await _dbContext.SalesReturns.AsNoTracking().SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId && item.IdempotencyKey == key,
                cancellationToken);
            if (existing is not null)
                return await ReturnIdempotentAsync(existing, requestHash, access, cancellationToken);
            throw new PosConflictException("The POS return could not be posted because related data changed.");
        }
    }

    private async Task<SalesReturn> CreateReturnAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        SalonInvoice invoice,
        CreatePosReturnCommand command,
        string key,
        string requestHash,
        CancellationToken cancellationToken)
    {
        var postedReturns = invoice.Returns
            .Where(item => item.Status == SalesReturnStatuses.Posted)
            .ToArray();
        var returnedByLine = postedReturns
            .SelectMany(item => item.Lines)
            .GroupBy(item => item.InvoiceLineId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.ReturnedQuantity));
        var lineById = invoice.Lines.ToDictionary(item => item.Id);

        var result = new SalesReturn
        {
            SalonId = scope.SalonId,
            BranchId = invoice.BranchId,
            InvoiceId = invoice.Id,
            ReturnNumber = await _numberService.AllocateAsync(
                scope, runtime, "SALES_RETURN", "RET", cancellationToken),
            LocalBusinessDate = runtime.TodayLocalDate,
            CountryCodeSnapshot = runtime.CountryCode,
            CurrencyCodeSnapshot = invoice.CurrencyCodeSnapshot,
            CurrencyDecimalDigitsSnapshot = invoice.CurrencyDecimalDigitsSnapshot,
            TimeZoneIdSnapshot = runtime.TimeZoneId,
            Status = SalesReturnStatuses.Posted,
            Reason = command.Reason.Trim(),
            IdempotencyKey = key,
            RequestHash = requestHash,
            PostedAtUtc = DateTime.UtcNow,
            CreatedByUserId = scope.UserId
        };

        foreach (var input in command.Lines)
        {
            if (!lineById.TryGetValue(input.InvoiceLineId, out var original))
                throw new PosNotFoundException("A selected invoice line was not found.");

            var returned = returnedByLine.GetValueOrDefault(original.Id);
            var remainingQuantity = original.Quantity - returned;
            if (input.Quantity > remainingQuantity)
                throw new PosConflictException("Return quantity exceeds the remaining invoice-line quantity.");
            if (original.LineType is InvoiceLineTypes.Membership or InvoiceLineTypes.Package &&
                (input.Quantity != original.Quantity || returned != 0))
            {
                throw new PosConflictException(
                    "Membership and package purchases can only be returned in full.");
            }
            ValidateDisposition(original, input);

            var finalQuantity = input.Quantity == remainingQuantity;
            var priorLineReturns = postedReturns
                .SelectMany(item => item.Lines)
                .Where(item => item.InvoiceLineId == original.Id)
                .ToArray();
            var remainingGross = original.GrossAmount - priorLineReturns.Sum(item => item.GrossAmount);
            var originalAdjustment = original.LineAdjustmentAmount + original.AllocatedInvoiceAdjustmentAmount;
            var remainingAdjustment = originalAdjustment - priorLineReturns.Sum(item => item.AdjustmentAmount);
            var remainingTax = original.TaxAmount - priorLineReturns.Sum(item => item.TaxAmount);
            var remainingTotal = original.LineTotalAmount - priorLineReturns.Sum(item => item.ReturnTotalAmount);
            var ratio = input.Quantity / original.Quantity;

            result.Lines.Add(new SalesReturnLine
            {
                SalonId = scope.SalonId,
                SalesReturnId = result.Id,
                InvoiceId = invoice.Id,
                InvoiceLineId = original.Id,
                InvoiceLineType = original.LineType,
                ReturnedQuantity = input.Quantity,
                GrossAmount = finalQuantity
                    ? remainingGross
                    : PosMoney.Currency(original.GrossAmount * ratio, runtime),
                AdjustmentAmount = finalQuantity
                    ? remainingAdjustment
                    : PosMoney.Currency(originalAdjustment * ratio, runtime),
                TaxAmount = finalQuantity
                    ? remainingTax
                    : PosMoney.Currency(original.TaxAmount * ratio, runtime),
                ReturnTotalAmount = finalQuantity
                    ? remainingTotal
                    : PosMoney.Currency(original.LineTotalAmount * ratio, runtime),
                RestockQuantity = input.RestockQuantity,
                Disposition = input.Disposition.Trim().ToUpperInvariant(),
                Reason = NormalizeOptional(input.Reason) ?? string.Empty
            });
        }

        result.GrossAmount = PosMoney.Currency(result.Lines.Sum(item => item.GrossAmount), runtime);
        result.AdjustmentAmount = PosMoney.Currency(result.Lines.Sum(item => item.AdjustmentAmount), runtime);
        result.TaxAmount = PosMoney.Currency(result.Lines.Sum(item => item.TaxAmount), runtime);
        result.ReturnTotalAmount = PosMoney.Currency(result.Lines.Sum(item => item.ReturnTotalAmount), runtime);
        if (result.ReturnTotalAmount <= 0 ||
            result.ReturnTotalAmount > invoice.PaidAmount - invoice.RefundedAmount)
        {
            throw new PosConflictException(
                "Calculated return total is outside the refundable invoice value.");
        }

        result.StatusHistory.Add(new SalesReturnStatusHistory
        {
            SalonId = scope.SalonId,
            BranchId = runtime.BranchId,
            SalesReturnId = result.Id,
            FromStatus = null,
            ToStatus = SalesReturnStatuses.Draft,
            Reason = "POS return created.",
            ChangedByUserId = scope.UserId
        });
        result.StatusHistory.Add(new SalesReturnStatusHistory
        {
            SalonId = scope.SalonId,
            BranchId = runtime.BranchId,
            SalesReturnId = result.Id,
            FromStatus = SalesReturnStatuses.Draft,
            ToStatus = SalesReturnStatuses.Posted,
            Reason = command.Reason.Trim(),
            ChangedByUserId = scope.UserId
        });
        return result;
    }

    private static void ValidateDisposition(InvoiceLine original, PosReturnLineInput input)
    {
        var disposition = input.Disposition.Trim().ToUpperInvariant();
        if (original.LineType != InvoiceLineTypes.Product)
        {
            if (input.RestockQuantity != 0 || disposition != SalesReturnDispositions.NoStockEffect)
                throw new PosConflictException("Only product returns may affect stock.");
            return;
        }

        if (disposition == SalesReturnDispositions.Restock && input.RestockQuantity != input.Quantity)
        {
            throw new PosConflictException(
                "RESTOCK disposition requires the full returned quantity to be restocked.");
        }
        if (disposition != SalesReturnDispositions.Restock && input.RestockQuantity != 0)
            throw new PosConflictException("Only RESTOCK disposition may have a restock quantity.");
    }
}
