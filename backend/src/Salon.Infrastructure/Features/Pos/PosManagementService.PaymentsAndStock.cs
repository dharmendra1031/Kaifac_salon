using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private async Task AddPaymentsAsync(
        SalonInvoice invoice,
        PosScope scope,
        PosBranchRuntime runtime,
        IReadOnlyCollection<PosPaymentInput> inputs,
        IReadOnlyDictionary<long, EffectivePaymentMethod> methods,
        CancellationToken cancellationToken)
    {
        var index = 0;
        foreach (var input in inputs)
        {
            var method = methods[input.SalonPaymentMethodId];
            var isCash = method.Code == "CASH";
            var now = DateTime.UtcNow;
            var payment = new InvoicePayment
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                InvoiceId = invoice.Id,
                PaymentNumber = await _numberService.AllocateAsync(
                    scope,
                    runtime,
                    "PAYMENT",
                    "PAY",
                    cancellationToken),
                SalonPaymentMethodId = method.SalonPaymentMethodId,
                PaymentMethodId = method.PaymentMethodId,
                MethodCodeSnapshot = method.Code,
                MethodNameSnapshot = method.Name,
                ProviderCodeSnapshot = method.ProviderCode,
                Direction = InvoicePaymentDirections.Payment,
                Status = InvoicePaymentStatuses.Succeeded,
                Amount = input.Amount,
                CashTenderedAmount = isCash ? input.CashTenderedAmount : null,
                CashChangeReturnedAmount = isCash
                    ? input.CashTenderedAmount!.Value - input.Amount
                    : null,
                CurrencyCodeSnapshot = runtime.CurrencyCode,
                ExternalReference = NormalizeOptional(input.ExternalReference),
                MaskedDisplayData = NormalizeOptional(input.MaskedDisplayData),
                IdempotencyKey = Hash($"{invoice.CompletionIdempotencyKey}|PAYMENT|{index}"),
                RequestHash = Hash(input),
                SucceededAtUtc = now,
                CreatedByUserId = scope.UserId
            };
            payment.StatusHistory.Add(new InvoicePaymentStatusHistory
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                InvoiceId = invoice.Id,
                InvoicePaymentId = payment.Id,
                FromStatus = null,
                ToStatus = InvoicePaymentStatuses.Succeeded,
                Reason = "Manual POS payment recorded.",
                ChangedAtUtc = now,
                ChangedByUserId = scope.UserId
            });
            invoice.Payments.Add(payment);
            index++;
        }
    }

    private async Task<IReadOnlyDictionary<long, EffectivePaymentMethod>> ValidatePaymentsAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        decimal grandTotal,
        IReadOnlyCollection<PosPaymentInput> inputs,
        CancellationToken cancellationToken)
    {
        if (grandTotal == 0 && inputs.Count != 0)
            throw new PosConflictException("A zero-total POS sale must not contain payments.");
        if (grandTotal > 0 && inputs.Count == 0)
            throw new PosConflictException("At least one payment is required for a non-zero POS sale.");
        if (PosMoney.Currency(inputs.Sum(item => item.Amount), runtime) != grandTotal)
            throw new PosConflictException("Split payments must equal the POS grand total exactly.");

        var methodIds = inputs.Select(item => item.SalonPaymentMethodId).Distinct().ToArray();
        var rows = await _dbContext.SalonPaymentMethods.AsNoTracking()
            .Include(item => item.PaymentMethod)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                methodIds.Contains(item.Id) &&
                item.IsEnabled &&
                item.PaymentMethod.IsActive &&
                item.PaymentMethod.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);
        var paymentMethodIds = rows.Select(row => row.PaymentMethodId).ToArray();
        var overrides = await _dbContext.BranchPaymentMethodOverrides.AsNoTracking()
            .Where(item =>
                item.BranchId == runtime.BranchId &&
                paymentMethodIds.Contains(item.PaymentMethodId))
            .ToDictionaryAsync(item => item.PaymentMethodId, cancellationToken);

        // Workspace aur completion dono same country-approved payment contract follow karein.
        var allowedCodes = runtime.CountryCode switch
        {
            "IN" => new HashSet<string>(
                ["CASH", "CARD", "UPI", "NET_BANKING", "WALLET"],
                StringComparer.Ordinal),
            "KW" => new HashSet<string>(
                ["CASH", "CARD", "WAMD", "KNET", "VISA", "MASTERCARD", "APPLE_PAY"],
                StringComparer.Ordinal),
            _ => throw new PosConflictException(
                $"Country '{runtime.CountryCode}' is not supported by POS.")
        };

        var methods = rows
            .Where(item => allowedCodes.Contains(item.PaymentMethod.Code))
            .Where(item =>
                !overrides.TryGetValue(item.PaymentMethodId, out var branchOverride) ||
                branchOverride.IsEnabled)
            .ToDictionary(
                item => item.Id,
                item => new EffectivePaymentMethod(
                    item.Id,
                    item.PaymentMethodId,
                    item.PaymentMethod.Code,
                    item.DisplayName,
                    item.ProviderCode));
        if (methods.Count != methodIds.Length)
        {
            throw new PosNotFoundException(
                "A selected payment method is unavailable for this POS branch.");
        }

        var index = 0;
        foreach (var input in inputs)
        {
            if (PosMoney.Currency(input.Amount, runtime) != input.Amount)
            {
                throw Validation(
                    $"payments[{index}].amount",
                    $"Payment amount supports {runtime.CurrencyDecimalDigits} decimal places.");
            }

            var method = methods[input.SalonPaymentMethodId];
            if (method.Code == "CASH")
            {
                if (input.CashTenderedAmount is null ||
                    PosMoney.Currency(input.CashTenderedAmount.Value, runtime) != input.CashTenderedAmount.Value ||
                    input.CashTenderedAmount.Value < input.Amount)
                {
                    throw Validation(
                        $"payments[{index}].cashTenderedAmount",
                        "Cash tender must be precise and at least the cash payment amount.");
                }
            }
            else
            {
                if (input.CashTenderedAmount is not null)
                {
                    throw Validation(
                        $"payments[{index}].cashTenderedAmount",
                        "Cash tender is allowed only for CASH payments.");
                }
                if (string.IsNullOrWhiteSpace(input.ExternalReference))
                {
                    throw Validation(
                        $"payments[{index}].externalReference",
                        "A safe external reference is required for a manual non-cash payment.");
                }
            }
            index++;
        }
        return methods;
    }

    private async Task PostStockAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var stockLines = sale.Lines
            .Select((line, index) => (line, index))
            .Where(item => item.line.Type == InvoiceLineTypes.Product && item.line.TrackStock)
            .Select(item => new StockPostingLine(
                item.line.ItemId,
                -item.line.Quantity,
                item.line.ProductUnitCost,
                invoiceLines[item.index].Id))
            .ToArray();
        if (stockLines.Length == 0)
            return;

        await _stockLedgerService.PostAsync(
            new InventoryScope(scope.UserId, scope.SalonId, scope.CurrentBranchId),
            new InventoryBranchRuntime(
                runtime.BranchId,
                runtime.BranchCode,
                runtime.BranchName,
                runtime.CurrencyCode,
                runtime.CurrencyDecimalDigits,
                runtime.TimeZoneId,
                runtime.TimeZone,
                runtime.TodayLocalDate),
            StockTransactionTypes.PosSale,
            sale.LocalBusinessDate,
            StockReferenceTypes.Invoice,
            invoice.Id,
            invoice.InvoiceNumber,
            "POS sale stock deduction.",
            Hash($"{idempotencyKey}|STOCK"),
            null,
            stockLines,
            cancellationToken);
    }

    private sealed record EffectivePaymentMethod(
        long SalonPaymentMethodId,
        long PaymentMethodId,
        string Code,
        string Name,
        string? ProviderCode);
}
