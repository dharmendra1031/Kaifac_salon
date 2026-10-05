using System.Data;
using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    public async Task<PosInvoiceResult> CompleteAsync(
        CompletePosSaleCommand command,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(command);
        var key = command.IdempotencyKey.Trim();
        var requestHash = Hash(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureSaleCreatable(access, command.Sale.BranchId);

        var existing = await FindIdempotentInvoiceAsync(
            scope.SalonId,
            key,
            cancellationToken);
        if (existing is not null)
            return await ReturnIdempotentAsync(existing, requestHash, cancellationToken);

        try
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            var invoiceId = await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

                var retry = await _dbContext.SalonInvoices.SingleOrDefaultAsync(item =>
                    item.SalonId == scope.SalonId &&
                    item.CompletionIdempotencyKey == key,
                    cancellationToken);
                if (retry is not null)
                {
                    if (!string.Equals(
                            retry.CompletionRequestHash,
                            requestHash,
                            StringComparison.Ordinal))
                    {
                        throw new PosConflictException(
                            "The idempotency key was used for a different POS sale.");
                    }
                    await transaction.CommitAsync(cancellationToken);
                    return retry.Id;
                }

                // Restored held bill ko isi financial transaction me lock karte hain. Isse
                // do terminals same hold ko ek saath final invoice me consume nahi kar sakte.
                var heldBill = await LoadHeldBillForCompletionAsync(
                    scope,
                    command.Sale.BranchId,
                    command.HeldBillId,
                    command.HeldBillVersionNumber,
                    cancellationToken);

                var runtime = await _runtimeResolver.ResolveAsync(
                    scope.SalonId,
                    command.Sale.BranchId,
                    cancellationToken);
                var priced = await _pricingService.PriceAsync(
                    scope,
                    runtime,
                    command.Sale,
                    access.DiscountApplicableBranchIds.Contains(runtime.BranchId),
                    cancellationToken);
                var paymentMethods = await ValidatePaymentsAsync(
                    scope,
                    runtime,
                    priced.GrandTotalAmount,
                    command.Payments,
                    cancellationToken);

                var reservation = await FindInvoiceReservationAsync(
                    scope.SalonId, key, cancellationToken);
                var reservedNumber = reservation is null
                    ? null
                    : ReadReservedInvoiceNumber(reservation, scope, runtime.BranchId);

                var invoice = await CreateInvoiceAsync(
                    scope,
                    runtime,
                    priced,
                    command.Sale,
                    key,
                    requestHash,
                    reservedNumber,
                    cancellationToken);
                var invoiceLines = AddLines(invoice, priced, scope, runtime);
                AddAdjustments(invoice, invoiceLines, priced, scope);
                await AddPaymentsAsync(
                    invoice,
                    scope,
                    runtime,
                    command.Payments,
                    paymentMethods,
                    cancellationToken);

                _dbContext.SalonInvoices.Add(invoice);

                // Invoice, lines, payments aur adjustments sab SQL BIGINT identity use karte
                // hain. Stock references, membership/package purchase FKs aur outbox JSON
                // scalar IDs copy karte hain; EF un scalar/serialized values ko temporary key
                // se real key me fix-up nahi kar sakta. Parent graph ko pehle save karo.
                await _dbContext.SaveChangesAsync(cancellationToken);

                await PostStockAsync(
                    scope,
                    runtime,
                    priced,
                    invoice,
                    invoiceLines,
                    key,
                    cancellationToken);
                await _benefitPostingService.PostPurchasesAsync(
                    scope,
                    runtime,
                    priced,
                    invoice,
                    invoiceLines,
                    cancellationToken);
                CompleteAppointment(priced.Appointment, scope, runtime);
                await UpdateCustomerVisitAsync(priced.Customer, scope, cancellationToken);
                AddAuditAndOutbox(invoice, scope, runtime);
                ConsumeHeldBill(heldBill, invoice, scope);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return invoice.Id;
            });

            return await _invoiceReader.GetAsync(
                scope.SalonId,
                invoiceId,
                cancellationToken);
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
            existing = await FindIdempotentInvoiceAsync(
                scope.SalonId,
                key,
                cancellationToken);
            if (existing is not null)
                return await ReturnIdempotentAsync(existing, requestHash, cancellationToken);
            throw new PosConflictException(
                "The POS sale could not be completed because related data changed.");
        }
    }
}
