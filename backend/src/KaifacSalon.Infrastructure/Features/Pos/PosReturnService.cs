using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Application.Features.Loyalty;
using KaifacSalon.Application.Features.Pos;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Features.Inventory;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Pos;

internal sealed class PosReturnService(
    KaifacSalonDbContext dbContext,
    PosAccessService accessService,
    PosBranchRuntimeResolver runtimeResolver,
    PosDocumentNumberService numberService,
    PosInvoiceReader invoiceReader,
    StockLedgerService stockLedgerService)
{
    private const string VoidIdempotencyScopePrefix = "POS_VOID";

    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly PosAccessService _accessService = accessService;
    private readonly PosBranchRuntimeResolver _runtimeResolver = runtimeResolver;
    private readonly PosDocumentNumberService _numberService = numberService;
    private readonly PosInvoiceReader _invoiceReader = invoiceReader;
    private readonly StockLedgerService _stockLedgerService = stockLedgerService;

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
            return await ReturnIdempotentAsync(existing, requestHash, cancellationToken);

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
                await AddRefundsAsync(
                    scope, runtime, invoice, postedReturn, command.Refunds, key, cancellationToken);
                await PostReturnStockAsync(
                    scope, runtime, invoice, postedReturn, key, cancellationToken);
                await ReverseReturnedBenefitsAsync(scope, invoice, postedReturn, cancellationToken);
                UpdateInvoiceForRefund(invoice, postedReturn, scope);
                await RecalculateLastVisitAsync(invoice, scope, cancellationToken);
                AddAuditAndOutbox("POS_RETURN_POSTED", invoice, postedReturn.Id, scope);

                _dbContext.SalesReturns.Add(postedReturn);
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
                return await ReturnIdempotentAsync(existing, requestHash, cancellationToken);
            throw new PosConflictException("The POS return could not be posted because related data changed.");
        }
    }

    public async Task<PosInvoiceResult> VoidAsync(
        VoidPosInvoiceCommand command,
        CancellationToken cancellationToken)
    {
        PosValidators.ValidateAndThrow(command);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var key = command.IdempotencyKey.Trim();
        var requestHash = Hash(command);
        var idempotencyScope = $"{VoidIdempotencyScopePrefix}:{scope.SalonId:N}";

        var existingVoid = await _dbContext.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Scope == idempotencyScope && item.IdempotencyKey == key,
            cancellationToken);
        if (existingVoid is not null)
            return await VoidIdempotentAsync(
                existingVoid, requestHash, scope, access, cancellationToken);

        try
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            var invoiceId = await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, cancellationToken);
                var invoice = await LoadInvoiceAsync(scope.SalonId, command.InvoiceId, cancellationToken);
                PosAccessService.EnsureVoidable(access, invoice.BranchId);
                EnsureVoidable(invoice, command.VersionNumber);
                var runtime = await _runtimeResolver.ResolveAsync(
                    scope.SalonId, invoice.BranchId, cancellationToken);

                await AddVoidRefundsAsync(
                    scope, runtime, invoice, command.Refunds, key, cancellationToken);
                await ReverseSaleStockAsync(scope, runtime, invoice, key, command.Reason, cancellationToken);
                await CancelPurchasedBenefitsAsync(scope, invoice, null, command.Reason, cancellationToken);
                await ReverseLoyaltyAsync(
                    scope, invoice, null, true, new HashSet<Guid>(), cancellationToken);

                var previousSettlement = invoice.SettlementStatus;
                invoice.Status = InvoiceStatuses.Voided;
                invoice.SettlementStatus = InvoiceSettlementStatuses.Refunded;
                invoice.RefundedAmount = invoice.PaidAmount;
                invoice.VoidedAtUtc = DateTime.UtcNow;
                invoice.VoidReason = command.Reason.Trim();
                invoice.UpdatedByUserId = scope.UserId;
                AppendInvoiceStatusHistory(
                    invoice, scope, InvoiceStatusEventTypes.Commercial,
                    InvoiceStatuses.Posted, InvoiceStatuses.Voided, command.Reason);
                if (previousSettlement != InvoiceSettlementStatuses.Refunded)
                {
                    AppendInvoiceStatusHistory(
                        invoice, scope, InvoiceStatusEventTypes.Settlement,
                        previousSettlement, InvoiceSettlementStatuses.Refunded, command.Reason);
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
                return await VoidIdempotentAsync(
                    existingVoid, requestHash, scope, access, cancellationToken);
            throw new PosConflictException("The POS invoice could not be voided because related data changed.");
        }
    }

    private async Task<SalonInvoice> LoadInvoiceAsync(
        Guid salonId,
        Guid invoiceId,
        CancellationToken cancellationToken) =>
        await _dbContext.SalonInvoices
            .AsSplitQuery()
            .Include(item => item.Lines)
            .Include(item => item.Payments)
                .ThenInclude(payment => payment.Refunds)
            .Include(item => item.Returns)
                .ThenInclude(item => item.Lines)
            .Include(item => item.Adjustments)
            .SingleOrDefaultAsync(item => item.Id == invoiceId && item.SalonId == salonId, cancellationToken)
            ?? throw new PosNotFoundException("POS invoice was not found.");

    private static void EnsureReturnable(SalonInvoice invoice)
    {
        if (invoice.Status != InvoiceStatuses.Posted)
            throw new PosConflictException("Only a posted POS invoice can be returned.");
        if (invoice.GrandTotalAmount <= 0 || invoice.RefundedAmount >= invoice.PaidAmount)
            throw new PosConflictException("The POS invoice has no refundable value.");
        if (invoice.Adjustments.Any(item => item.AdjustmentType != InvoiceAdjustmentTypes.ManualDiscount))
            throw new PosConflictException("This invoice uses benefits that require a dedicated benefit-return policy.");
    }

    private static void EnsureVoidable(SalonInvoice invoice, long versionNumber)
    {
        if (invoice.Status != InvoiceStatuses.Posted)
            throw new PosConflictException("Only a posted POS invoice can be voided.");
        if (invoice.VersionNumber != versionNumber) throw new PosConcurrencyException();
        if (invoice.Returns.Any(item => item.Status == SalesReturnStatuses.Posted) || invoice.RefundedAmount > 0)
            throw new PosConflictException("An invoice with a prior return or refund cannot be voided.");
        if (invoice.PaidAmount <= 0)
            throw new PosConflictException("A zero-total invoice cannot use the refund-based void workflow.");
        if (invoice.Adjustments.Any(item => item.AdjustmentType != InvoiceAdjustmentTypes.ManualDiscount))
            throw new PosConflictException("This invoice uses benefits that require a dedicated benefit-void policy.");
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
        var postedReturns = invoice.Returns.Where(item => item.Status == SalesReturnStatuses.Posted).ToArray();
        var returnedByLine = postedReturns.SelectMany(item => item.Lines)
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
                throw new PosConflictException("Membership and package purchases can only be returned in full.");
            ValidateDisposition(original, input);

            var finalQuantity = input.Quantity == remainingQuantity;
            var priorLineReturns = postedReturns.SelectMany(item => item.Lines)
                .Where(item => item.InvoiceLineId == original.Id).ToArray();
            var remainingGross = original.GrossAmount - priorLineReturns.Sum(item => item.GrossAmount);
            var originalAdjustment = original.LineAdjustmentAmount + original.AllocatedInvoiceAdjustmentAmount;
            var remainingAdjustment = originalAdjustment - priorLineReturns.Sum(item => item.AdjustmentAmount);
            var remainingTax = original.TaxAmount - priorLineReturns.Sum(item => item.TaxAmount);
            var remainingTotal = original.LineTotalAmount - priorLineReturns.Sum(item => item.ReturnTotalAmount);
            var ratio = input.Quantity / original.Quantity;

            var line = new SalesReturnLine
            {
                SalonId = scope.SalonId,
                SalesReturnId = result.Id,
                InvoiceId = invoice.Id,
                InvoiceLineId = original.Id,
                InvoiceLineType = original.LineType,
                ReturnedQuantity = input.Quantity,
                GrossAmount = finalQuantity ? remainingGross : PosMoney.Currency(original.GrossAmount * ratio, runtime),
                AdjustmentAmount = finalQuantity ? remainingAdjustment : PosMoney.Currency(originalAdjustment * ratio, runtime),
                TaxAmount = finalQuantity ? remainingTax : PosMoney.Currency(original.TaxAmount * ratio, runtime),
                ReturnTotalAmount = finalQuantity ? remainingTotal : PosMoney.Currency(original.LineTotalAmount * ratio, runtime),
                RestockQuantity = input.RestockQuantity,
                Disposition = input.Disposition.Trim().ToUpperInvariant(),
                Reason = NormalizeOptional(input.Reason) ?? string.Empty
            };
            result.Lines.Add(line);
        }

        result.GrossAmount = PosMoney.Currency(result.Lines.Sum(item => item.GrossAmount), runtime);
        result.AdjustmentAmount = PosMoney.Currency(result.Lines.Sum(item => item.AdjustmentAmount), runtime);
        result.TaxAmount = PosMoney.Currency(result.Lines.Sum(item => item.TaxAmount), runtime);
        result.ReturnTotalAmount = PosMoney.Currency(result.Lines.Sum(item => item.ReturnTotalAmount), runtime);
        if (result.ReturnTotalAmount <= 0 || result.ReturnTotalAmount > invoice.PaidAmount - invoice.RefundedAmount)
            throw new PosConflictException("Calculated return total is outside the refundable invoice value.");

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
            throw new PosConflictException("RESTOCK disposition requires the full returned quantity to be restocked.");
        if (disposition != SalesReturnDispositions.Restock && input.RestockQuantity != 0)
            throw new PosConflictException("Only RESTOCK disposition may have a restock quantity.");
    }

    private async Task AddRefundsAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        SalonInvoice invoice,
        SalesReturn postedReturn,
        IReadOnlyCollection<PosRefundInput> inputs,
        string key,
        CancellationToken cancellationToken)
    {
        if (PosMoney.Currency(inputs.Sum(item => item.Amount), runtime) != postedReturn.ReturnTotalAmount)
            throw new PosConflictException("Successful refunds must equal the return total exactly.");
        await AddRefundRowsAsync(
            scope, runtime, invoice, postedReturn, inputs, key, InvoiceRefundSourceTypes.SalesReturn,
            cancellationToken);
    }

    private async Task AddVoidRefundsAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        SalonInvoice invoice,
        IReadOnlyCollection<PosRefundInput> inputs,
        string key,
        CancellationToken cancellationToken)
    {
        if (PosMoney.Currency(inputs.Sum(item => item.Amount), runtime) != invoice.PaidAmount)
            throw new PosConflictException("Successful void refunds must equal the original paid amount exactly.");
        await AddRefundRowsAsync(
            scope, runtime, invoice, null, inputs, key, InvoiceRefundSourceTypes.InvoiceVoid,
            cancellationToken);
    }

    private async Task AddRefundRowsAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        SalonInvoice invoice,
        SalesReturn? postedReturn,
        IReadOnlyCollection<PosRefundInput> inputs,
        string key,
        string sourceType,
        CancellationToken cancellationToken)
    {
        var parentById = invoice.Payments
            .Where(item => item.Direction == InvoicePaymentDirections.Payment &&
                           item.Status == InvoicePaymentStatuses.Succeeded)
            .ToDictionary(item => item.Id);
        var requestedByParent = inputs.GroupBy(item => item.ParentPaymentId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

        foreach (var (parentId, requested) in requestedByParent)
        {
            if (!parentById.TryGetValue(parentId, out var parent))
                throw new PosNotFoundException("A parent payment was not found for this invoice.");
            var refunded = parent.Refunds.Where(item => item.Status == InvoicePaymentStatuses.Succeeded)
                .Sum(item => item.Amount);
            if (requested > parent.Amount - refunded)
                throw new PosConflictException("Refund amount exceeds the remaining parent-payment value.");
        }

        var index = 0;
        foreach (var input in inputs)
        {
            var parent = parentById[input.ParentPaymentId];
            if (input.SalonPaymentMethodId != parent.SalonPaymentMethodId)
                throw new PosConflictException("Refund method must match its historical parent payment.");
            if (PosMoney.Currency(input.Amount, runtime) != input.Amount)
                throw Validation($"refunds[{index}].amount",
                    $"Refund amount supports {runtime.CurrencyDecimalDigits} decimal places.");
            if (parent.MethodCodeSnapshot != "CASH" && string.IsNullOrWhiteSpace(input.ExternalReference))
                throw Validation($"refunds[{index}].externalReference",
                    "A safe external reference is required for a manual non-cash refund.");

            var now = DateTime.UtcNow;
            var refund = new InvoicePayment
            {
                SalonId = scope.SalonId,
                BranchId = invoice.BranchId,
                InvoiceId = invoice.Id,
                SalesReturnId = postedReturn?.Id,
                ParentPaymentId = parent.Id,
                PaymentNumber = await _numberService.AllocateAsync(
                    scope, runtime, "PAYMENT", "PAY", cancellationToken),
                SalonPaymentMethodId = parent.SalonPaymentMethodId,
                PaymentMethodId = parent.PaymentMethodId,
                MethodCodeSnapshot = parent.MethodCodeSnapshot,
                MethodNameSnapshot = parent.MethodNameSnapshot,
                ProviderCodeSnapshot = parent.ProviderCodeSnapshot,
                Direction = InvoicePaymentDirections.Refund,
                RefundSourceType = sourceType,
                Status = InvoicePaymentStatuses.Succeeded,
                Amount = input.Amount,
                CurrencyCodeSnapshot = parent.CurrencyCodeSnapshot,
                ExternalReference = NormalizeOptional(input.ExternalReference),
                MaskedDisplayData = NormalizeOptional(input.MaskedDisplayData),
                IdempotencyKey = Hash($"{key}|{(sourceType == InvoiceRefundSourceTypes.InvoiceVoid ? "VOID" : "RETURN")}|{index}"),
                RequestHash = Hash(input),
                SucceededAtUtc = now,
                Reason = postedReturn?.Reason ?? "POS invoice void refund.",
                CreatedByUserId = scope.UserId
            };
            refund.StatusHistory.Add(new InvoicePaymentStatusHistory
            {
                SalonId = scope.SalonId,
                BranchId = invoice.BranchId,
                InvoiceId = invoice.Id,
                InvoicePaymentId = refund.Id,
                FromStatus = null,
                ToStatus = InvoicePaymentStatuses.Succeeded,
                Reason = "Manual POS refund recorded.",
                ChangedAtUtc = now,
                ChangedByUserId = scope.UserId
            });
            if (postedReturn is null)
            {
                _dbContext.InvoicePayments.Add(refund);
            }
            else
            {
                postedReturn.Refunds.Add(refund);
            }
            index++;
        }
    }

    private async Task PostReturnStockAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        SalonInvoice invoice,
        SalesReturn postedReturn,
        string key,
        CancellationToken cancellationToken)
    {
        var originalById = invoice.Lines.ToDictionary(item => item.Id);
        var lines = postedReturn.Lines.Where(item => item.RestockQuantity > 0).Select(item =>
        {
            var original = originalById[item.InvoiceLineId];
            if (original.ProductId is null || original.ProductUnitCostSnapshot is null)
                throw new PosConflictException("Only stock-tracked product lines can be restocked.");
            return new StockPostingLine(
                original.ProductId.Value,
                item.RestockQuantity,
                original.ProductUnitCostSnapshot,
                item.Id);
        }).ToArray();
        if (lines.Length == 0) return;

        await _stockLedgerService.PostAsync(
            InventoryScope(scope), InventoryRuntime(runtime),
            StockTransactionTypes.CustomerReturn,
            runtime.TodayLocalDate,
            StockReferenceTypes.Invoice,
            invoice.Id,
            invoice.InvoiceNumber,
            postedReturn.Reason,
            Hash($"{key}|RETURN_STOCK"),
            null,
            lines,
            cancellationToken);
    }

    private async Task ReverseSaleStockAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        SalonInvoice invoice,
        string key,
        string reason,
        CancellationToken cancellationToken)
    {
        var original = await _dbContext.StockTransactions
            .Include(item => item.Movements)
            .SingleOrDefaultAsync(item => item.SalonId == scope.SalonId &&
                item.BranchId == invoice.BranchId &&
                item.TransactionType == StockTransactionTypes.PosSale &&
                item.SourceReferenceType == StockReferenceTypes.Invoice &&
                item.SourceReferenceId == invoice.Id,
                cancellationToken);
        if (original is null) return;
        await _stockLedgerService.ReverseAsync(
            InventoryScope(scope), InventoryRuntime(runtime), original,
            StockTransactionTypes.PosVoid, reason, Hash($"{key}|VOID_STOCK"), cancellationToken);
    }

    private async Task ReverseReturnedBenefitsAsync(
        PosScope scope,
        SalonInvoice invoice,
        SalesReturn postedReturn,
        CancellationToken cancellationToken)
    {
        var returnedByLine = invoice.Returns.Where(item => item.Status == SalesReturnStatuses.Posted)
            .SelectMany(item => item.Lines)
            .Concat(postedReturn.Lines)
            .GroupBy(item => item.InvoiceLineId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.ReturnedQuantity));
        var fullyReturnedLineIds = invoice.Lines
            .Where(line => returnedByLine.GetValueOrDefault(line.Id) == line.Quantity)
            .Select(line => line.Id)
            .ToHashSet();
        var fullyRefunded = invoice.RefundedAmount + postedReturn.ReturnTotalAmount == invoice.PaidAmount;

        await CancelPurchasedBenefitsAsync(
            scope, invoice, postedReturn, postedReturn.Reason, cancellationToken);
        await ReverseLoyaltyAsync(
            scope, invoice, postedReturn.Id, fullyRefunded, fullyReturnedLineIds, cancellationToken);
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
            .Where(item => item.SalonId == scope.SalonId && item.PurchaseInvoiceId == invoice.Id &&
                           item.PurchaseInvoiceLineId != null && lineIds.Contains(item.PurchaseInvoiceLineId.Value))
            .ToListAsync(cancellationToken);
        foreach (var subscription in subscriptions)
        {
            if (subscription.CustomerId != invoice.CustomerId)
                throw new PosConflictException("Membership purchase customer does not match the invoice customer.");
            if (await _dbContext.MembershipSubscriptions.AsNoTracking().AnyAsync(item =>
                    item.RenewedFromSubscriptionId == subscription.Id, cancellationToken))
                throw new PosConflictException("A renewed membership purchase cannot be returned or voided.");
            if (await _dbContext.InvoiceAdjustments.AsNoTracking().AnyAsync(item =>
                    item.MembershipSubscriptionId == subscription.Id, cancellationToken))
                throw new PosConflictException("A used membership purchase cannot be returned or voided.");
            subscription.CancelledAtUtc = DateTime.UtcNow;
            subscription.CancellationReason = reason.Trim();
            subscription.UpdatedByUserId = scope.UserId;
        }

        var packages = await _dbContext.CustomerPackages
            .Include(item => item.Balances)
            .Include(item => item.UsageTransactions)
            .Where(item => item.SalonId == scope.SalonId && item.PurchaseInvoiceId == invoice.Id &&
                           lineIds.Contains(item.PurchaseInvoiceLineId))
            .ToListAsync(cancellationToken);
        foreach (var package in packages)
        {
            if (package.CustomerId != invoice.CustomerId)
                throw new PosConflictException("Package purchase customer does not match the invoice customer.");
            var reversedIds = package.UsageTransactions
                .Where(item => item.TransactionType == CustomerPackageUsageTypes.Reversal && item.ReversesTransactionId != null)
                .Select(item => item.ReversesTransactionId!.Value).ToHashSet();
            if (package.UsageTransactions.Any(item =>
                    item.TransactionType == CustomerPackageUsageTypes.Consume && !reversedIds.Contains(item.Id)))
                throw new PosConflictException("A consumed package purchase cannot be returned or voided.");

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
                    IdempotencyKey = Hash($"{invoice.Id}|PACKAGE_CANCEL|{balance.Id}|{postedReturn?.Id}"),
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
        Guid? salesReturnId,
        bool fullyRefunded,
        IReadOnlySet<Guid> fullyReturnedLineIds,
        CancellationToken cancellationToken)
    {
        var transactions = await _dbContext.LoyaltyTransactions
            .Where(item => item.SalonId == scope.SalonId && item.InvoiceId == invoice.Id &&
                           item.TransactionType != LoyaltyTransactionTypeCodes.Reversal)
            .OrderBy(item => item.OccurredAtUtc)
            .ToListAsync(cancellationToken);
        if (transactions.Count == 0) return;
        if (transactions.Any(item => item.CustomerId != invoice.CustomerId))
            throw new PosConflictException("Loyalty transaction customer does not match the invoice customer.");

        var reversedIds = await _dbContext.LoyaltyTransactions.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.ReversesTransactionId != null &&
                           transactions.Select(transaction => transaction.Id).Contains(item.ReversesTransactionId.Value))
            .Select(item => item.ReversesTransactionId!.Value)
            .ToArrayAsync(cancellationToken);
        var reversed = reversedIds.ToHashSet();
        var pending = transactions.Where(item => !reversed.Contains(item.Id)).ToArray();

        if (!fullyRefunded && pending.Any(item => item.InvoiceLineId == null))
            throw new PosConflictException("Invoice-level loyalty effects require a full refund.");
        var eligible = pending.Where(item => fullyRefunded ||
            item.InvoiceLineId is Guid lineId && fullyReturnedLineIds.Contains(lineId)).ToArray();
        if (eligible.Length == 0) return;

        var accountIds = eligible.Select(item => item.LoyaltyAccountId).Distinct().ToArray();
        var accounts = await _dbContext.LoyaltyAccounts
            .Where(item => item.SalonId == scope.SalonId && accountIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        foreach (var original in eligible)
        {
            var account = accounts[original.LoyaltyAccountId];
            if (account.CustomerId != original.CustomerId)
                throw new PosConflictException("Loyalty account customer does not match the transaction customer.");
            var delta = -original.PointsDelta;
            var after = account.CurrentPoints + delta;
            if (after < 0)
                throw new PosConflictException("Loyalty points earned by this sale have already been spent.");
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
                Reason = salesReturnId.HasValue ? "POS return loyalty reversal." : "POS void loyalty reversal.",
                IdempotencyKey = Hash($"{invoice.Id}|LOYALTY_REVERSAL|{original.Id}|{salesReturnId}"),
                RequestHash = Hash($"{original.Id}|{delta}|{salesReturnId}"),
                OccurredAtUtc = DateTime.UtcNow,
                CreatedByUserId = scope.UserId
            });
        }
    }

    private void UpdateInvoiceForRefund(
        SalonInvoice invoice,
        SalesReturn postedReturn,
        PosScope scope)
    {
        var previous = invoice.SettlementStatus;
        invoice.RefundedAmount += postedReturn.ReturnTotalAmount;
        invoice.SettlementStatus = invoice.RefundedAmount == invoice.PaidAmount
            ? InvoiceSettlementStatuses.Refunded
            : InvoiceSettlementStatuses.PartiallyRefunded;
        invoice.UpdatedByUserId = scope.UserId;
        if (previous != invoice.SettlementStatus)
        {
            AppendInvoiceStatusHistory(
                invoice, scope, InvoiceStatusEventTypes.Settlement,
                previous, invoice.SettlementStatus, postedReturn.Reason);
        }
    }

    private async Task RecalculateLastVisitAsync(
        SalonInvoice invoice,
        PosScope scope,
        CancellationToken cancellationToken)
    {
        if (invoice.CustomerId is null ||
            (invoice.Status != InvoiceStatuses.Voided && invoice.RefundedAmount != invoice.PaidAmount)) return;
        var customer = await _dbContext.Customers.SingleAsync(item =>
            item.Id == invoice.CustomerId && item.SalonId == scope.SalonId,
            cancellationToken);
        customer.LastVisitAtUtc = await _dbContext.SalonInvoices.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.CustomerId == invoice.CustomerId &&
                           item.Id != invoice.Id && item.Status == InvoiceStatuses.Posted &&
                           item.SettlementStatus != InvoiceSettlementStatuses.Refunded)
            .MaxAsync(item => (DateTime?)item.PostedAtUtc, cancellationToken);
        customer.UpdatedByUserId = scope.UserId;
    }

    private void AddAuditAndOutbox(
        string action,
        SalonInvoice invoice,
        Guid entityId,
        PosScope scope)
    {
        var payload = JsonSerializer.Serialize(new
        {
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.Status,
            invoice.SettlementStatus,
            invoice.RefundedAmount
        });
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = invoice.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = nameof(SalonInvoice),
            EntityId = entityId.ToString(),
            MetadataJson = payload
        });
        _dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = action,
            PayloadJson = payload
        });
    }

    private async Task<PosInvoiceResult> ReturnIdempotentAsync(
        SalesReturn existing,
        string requestHash,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            throw new PosConflictException("The idempotency key was used for a different POS return.");
        return await _invoiceReader.GetAsync(existing.SalonId, existing.InvoiceId, cancellationToken);
    }

    private async Task<PosInvoiceResult> VoidIdempotentAsync(
        IdempotencyRecord existing,
        string requestHash,
        PosScope scope,
        PosAccessSnapshot access,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            throw new PosConflictException("The idempotency key was used for a different POS void.");
        if (string.IsNullOrWhiteSpace(existing.ResponseBodyJson))
            throw new PosConflictException("The stored POS void response is unavailable.");

        Guid invoiceId;
        try
        {
            invoiceId = JsonSerializer.Deserialize<Guid>(existing.ResponseBodyJson);
        }
        catch (JsonException)
        {
            throw new PosConflictException("The stored POS void response is invalid.");
        }

        var result = await _invoiceReader.GetAsync(scope.SalonId, invoiceId, cancellationToken);
        PosAccessService.EnsureVoidable(access, result.Invoice.BranchId);
        return result;
    }

    private void AppendInvoiceStatusHistory(
        SalonInvoice invoice,
        PosScope scope,
        string eventType,
        string from,
        string to,
        string reason)
    {
        var history = new InvoiceStatusHistory
        {
            SalonId = scope.SalonId,
            BranchId = invoice.BranchId,
            InvoiceId = invoice.Id,
            EventType = eventType,
            FromStatus = from,
            ToStatus = to,
            Reason = reason.Trim(),
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = scope.UserId
        };
        _dbContext.InvoiceStatusHistory.Add(history);
        invoice.StatusHistory.Add(history);
    }

    private static InventoryScope InventoryScope(PosScope scope) =>
        new(scope.UserId, scope.SalonId, scope.CurrentBranchId);

    private static InventoryBranchRuntime InventoryRuntime(PosBranchRuntime runtime) =>
        new(runtime.BranchId, runtime.BranchCode, runtime.BranchName,
            runtime.CurrencyCode, runtime.CurrencyDecimalDigits,
            runtime.TimeZoneId, runtime.TimeZone, runtime.TodayLocalDate);

    private static string Hash<T>(T value)
    {
        var json = value is string text ? text : JsonSerializer.Serialize(value);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PosValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });
}
