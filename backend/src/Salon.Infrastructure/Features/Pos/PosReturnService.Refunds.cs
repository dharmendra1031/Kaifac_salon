using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosReturnService
{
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
        {
            throw new PosConflictException(
                "Successful refunds must equal the return total exactly.");
        }

        await AddRefundRowsAsync(
            scope,
            runtime,
            invoice,
            postedReturn,
            inputs,
            key,
            InvoiceRefundSourceTypes.SalesReturn,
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
        {
            throw new PosConflictException(
                "Successful void refunds must equal the original paid amount exactly.");
        }

        await AddRefundRowsAsync(
            scope,
            runtime,
            invoice,
            null,
            inputs,
            key,
            InvoiceRefundSourceTypes.InvoiceVoid,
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
        var requestedByParent = inputs
            .GroupBy(item => item.ParentPaymentId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

        foreach (var (parentId, requested) in requestedByParent)
        {
            if (!parentById.TryGetValue(parentId, out var parent))
                throw new PosNotFoundException("A parent payment was not found for this invoice.");

            var refunded = parent.Refunds
                .Where(item => item.Status == InvoicePaymentStatuses.Succeeded)
                .Sum(item => item.Amount);
            if (requested > parent.Amount - refunded)
                throw new PosConflictException("Refund amount exceeds the remaining parent-payment value.");
        }

        var hasCashRefund = inputs.Any(input =>
            parentById.TryGetValue(input.ParentPaymentId, out var parent) &&
            parent.MethodCodeSnapshot == "CASH");
        if (runtime.Features.CashRegisterRequired && hasCashRefund)
        {
            // Cash refund physical drawer se nikalta hai. Current operator ka open register
            // required rakho, taki close-time reconciliation isi user ke refund outflow ko
            // reliably include kare. Sale aur refund dono ka drawer ownership same rule use kare.
            var hasOpenRegister = await _dbContext.CashRegisterSessions.AsNoTracking().AnyAsync(
                item =>
                    item.SalonId == scope.SalonId &&
                    item.BranchId == runtime.BranchId &&
                    item.CashierUserId == scope.UserId &&
                    item.Status == CashRegisterStatuses.Open,
                cancellationToken);
            if (!hasOpenRegister)
            {
                throw new PosConflictException(
                    "Open the cash register before recording a CASH refund.");
            }
        }

        var index = 0;
        foreach (var input in inputs)
        {
            var parent = parentById[input.ParentPaymentId];
            if (input.SalonPaymentMethodId != parent.SalonPaymentMethodId)
                throw new PosConflictException("Refund method must match its historical parent payment.");
            if (PosMoney.Currency(input.Amount, runtime) != input.Amount)
            {
                throw Validation(
                    $"refunds[{index}].amount",
                    $"Refund amount supports {runtime.CurrencyDecimalDigits} decimal places.");
            }
            if (parent.MethodCodeSnapshot != "CASH" &&
                string.IsNullOrWhiteSpace(input.ExternalReference))
            {
                throw Validation(
                    $"refunds[{index}].externalReference",
                    "A safe external reference is required for a manual non-cash refund.");
            }

            var now = DateTime.UtcNow;
            var refund = new InvoicePayment
            {
                SalonId = scope.SalonId,
                BranchId = invoice.BranchId,
                InvoiceId = invoice.Id,
                SalesReturnId = postedReturn?.Id,
                ParentPaymentId = parent.Id,
                PaymentNumber = await _numberService.AllocateAsync(
                    scope,
                    runtime,
                    "PAYMENT",
                    "PAY",
                    cancellationToken),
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
                IdempotencyKey = Hash(
                    $"{key}|{(sourceType == InvoiceRefundSourceTypes.InvoiceVoid ? "VOID" : "RETURN")}|{index}"),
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
                _dbContext.InvoicePayments.Add(refund);
            else
                postedReturn.Refunds.Add(refund);

            index++;
        }
    }
}
