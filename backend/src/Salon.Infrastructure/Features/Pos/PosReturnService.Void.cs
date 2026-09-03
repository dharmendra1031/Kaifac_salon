using System.Data;
using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosReturnService
{
    public async Task<PosInvoiceResult> VoidAsync(
        VoidPosInvoiceCommand command,
        CancellationToken cancellationToken)
    {
        PosValidators.ValidateAndThrow(command);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var key = command.IdempotencyKey.Trim();
        var requestHash = Hash(command);
        var idempotencyScope = $"{VoidIdempotencyScopePrefix}:{scope.SalonId}";

        var existingVoid = await _dbContext.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Scope == idempotencyScope && item.IdempotencyKey == key,
            cancellationToken);
        if (existingVoid is not null)
        {
            return await VoidIdempotentAsync(
                existingVoid,
                requestHash,
                scope,
                access,
                cancellationToken);
        }

        try
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            var invoiceId = await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);
                var invoice = await LoadInvoiceAsync(scope.SalonId, command.InvoiceId, cancellationToken);
                PosAccessService.EnsureVoidable(access, invoice.BranchId);
                EnsureVoidable(invoice, command.VersionNumber);
                var runtime = await _runtimeResolver.ResolveAsync(
                    scope.SalonId,
                    invoice.BranchId,
                    cancellationToken);

                await AddVoidRefundsAsync(
                    scope,
                    runtime,
                    invoice,
                    command.Refunds,
                    key,
                    cancellationToken);
                await ReverseSaleStockAsync(
                    scope,
                    runtime,
                    invoice,
                    key,
                    command.Reason,
                    cancellationToken);
                await CancelPurchasedBenefitsAsync(
                    scope,
                    invoice,
                    null,
                    command.Reason,
                    cancellationToken);
                await ReverseLoyaltyAsync(
                    scope,
                    invoice,
                    null,
                    fullyRefunded: true,
                    new HashSet<long>(),
                    cancellationToken);

                var previousSettlement = invoice.SettlementStatus;
                invoice.Status = InvoiceStatuses.Voided;
                invoice.SettlementStatus = InvoiceSettlementStatuses.Refunded;
                invoice.RefundedAmount = invoice.PaidAmount;
                invoice.VoidedAtUtc = DateTime.UtcNow;
                invoice.VoidReason = command.Reason.Trim();
                invoice.UpdatedByUserId = scope.UserId;
                AppendInvoiceStatusHistory(
                    invoice,
                    scope,
                    InvoiceStatusEventTypes.Commercial,
                    InvoiceStatuses.Posted,
                    InvoiceStatuses.Voided,
                    command.Reason);
                if (previousSettlement != InvoiceSettlementStatuses.Refunded)
                {
                    AppendInvoiceStatusHistory(
                        invoice,
                        scope,
                        InvoiceStatusEventTypes.Settlement,
                        previousSettlement,
                        InvoiceSettlementStatuses.Refunded,
                        command.Reason);
                }

                await RecalculateLastVisitAsync(invoice, scope, cancellationToken);
                AddAuditAndOutbox("POS_INVOICE_VOIDED", invoice, invoice.Id, scope);
                _dbContext.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    Scope = idempotencyScope,
                    IdempotencyKey = key,
                    RequestHash = requestHash,
                    ResponseStatusCode = 200,
                    ResponseBodyJson = JsonSerializer.Serialize(invoice.Id),
                    ExpiresAtUtc = DateTime.UtcNow.AddDays(30)
                });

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
            existingVoid = await _dbContext.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(item =>
                item.Scope == idempotencyScope && item.IdempotencyKey == key,
                cancellationToken);
            if (existingVoid is not null)
            {
                return await VoidIdempotentAsync(
                    existingVoid,
                    requestHash,
                    scope,
                    access,
                    cancellationToken);
            }
            throw new PosConflictException(
                "The POS invoice could not be voided because related data changed.");
        }
    }

    private static void EnsureVoidable(SalonInvoice invoice, long versionNumber)
    {
        if (invoice.Status != InvoiceStatuses.Posted)
            throw new PosConflictException("Only a posted POS invoice can be voided.");
        if (invoice.VersionNumber != versionNumber)
            throw new PosConcurrencyException();
        if (invoice.Returns.Any(item => item.Status == SalesReturnStatuses.Posted) ||
            invoice.RefundedAmount > 0)
        {
            throw new PosConflictException(
                "An invoice with a prior return or refund cannot be voided.");
        }
        if (invoice.PaidAmount <= 0)
            throw new PosConflictException("A zero-total invoice cannot use the refund-based void workflow.");
        if (invoice.Adjustments.Any(item => item.AdjustmentType != InvoiceAdjustmentTypes.ManualDiscount))
        {
            throw new PosConflictException(
                "This invoice uses benefits that require a dedicated benefit-void policy.");
        }
    }
}
