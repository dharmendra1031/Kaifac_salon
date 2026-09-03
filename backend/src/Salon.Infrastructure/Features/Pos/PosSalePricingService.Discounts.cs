using Salon.Application.Features.Pos;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosSalePricingService
{
    private static List<PricedPosAdjustment> ApplyDiscounts(
        IReadOnlyList<PricedPosLine> lines,
        IReadOnlyCollection<PosDiscountInput> inputs,
        bool canApplyDiscount,
        PosBranchRuntime runtime)
    {
        if (inputs.Count > 0 && !canApplyDiscount)
        {
            throw new PosAuthorizationException(
                "Manual discounts require pos.apply_discount permission.");
        }

        var result = new List<PricedPosAdjustment>(inputs.Count);
        var displayOrder = 0;
        foreach (var input in inputs)
        {
            var method = NormalizeRequired(input.CalculationMethod);
            if (input.LineIndex is int lineIndex)
            {
                var line = lines[lineIndex];
                var eligible = line.GrossAmount - line.LineAdjustmentAmount;
                var amount = DiscountAmount(eligible, method, input.Value, runtime);
                EnsureDiscountFits(amount, eligible);
                line.LineAdjustmentAmount = PosMoney.Currency(
                    line.LineAdjustmentAmount + amount,
                    runtime);
                result.Add(new PricedPosAdjustment(
                    lineIndex,
                    method,
                    input.Value,
                    amount,
                    input.Reason.Trim(),
                    displayOrder++,
                    []));
                continue;
            }

            var bases = lines
                .Select((line, index) => new
                {
                    Index = index,
                    Amount = line.GrossAmount -
                             line.LineAdjustmentAmount -
                             line.InvoiceAdjustmentAmount
                })
                .Where(item => item.Amount > 0)
                .ToArray();
            var eligibleTotal = PosMoney.Currency(
                bases.Sum(item => item.Amount),
                runtime);
            var invoiceAmount = DiscountAmount(
                eligibleTotal,
                method,
                input.Value,
                runtime);
            EnsureDiscountFits(invoiceAmount, eligibleTotal);
            var allocations = Allocate(
                invoiceAmount,
                bases.Select(item => (item.Index, item.Amount)).ToArray(),
                runtime);
            foreach (var allocation in allocations)
            {
                lines[allocation.LineIndex].InvoiceAdjustmentAmount = PosMoney.Currency(
                    lines[allocation.LineIndex].InvoiceAdjustmentAmount + allocation.Amount,
                    runtime);
            }
            result.Add(new PricedPosAdjustment(
                null,
                method,
                input.Value,
                invoiceAmount,
                input.Reason.Trim(),
                displayOrder++,
                allocations));
        }
        return result;
    }

    private static decimal DiscountAmount(
        decimal eligible,
        string method,
        decimal requested,
        PosBranchRuntime runtime) =>
        method switch
        {
            InvoiceAdjustmentCalculationMethods.Amount =>
                PosMoney.Currency(requested, runtime),
            InvoiceAdjustmentCalculationMethods.Percentage =>
                PosMoney.Currency(eligible * requested / 100m, runtime),
            _ => throw new PosConflictException(
                $"Discount calculation method '{method}' is not supported.")
        };

    private static void EnsureDiscountFits(decimal discount, decimal eligible)
    {
        if (discount <= 0 || discount > eligible)
        {
            throw new PosConflictException(
                "A POS discount must be positive and cannot exceed its eligible amount.");
        }
    }

    private static IReadOnlyList<PricedPosAllocation> Allocate(
        decimal total,
        IReadOnlyList<(int LineIndex, decimal Amount)> bases,
        PosBranchRuntime runtime)
    {
        if (total == 0)
            return [];
        if (bases.Count == 0)
            throw new PosConflictException("The invoice discount has no eligible lines.");

        var baseTotal = bases.Sum(item => item.Amount);
        var remaining = total;
        var result = new List<PricedPosAllocation>(bases.Count);
        for (var index = 0; index < bases.Count; index++)
        {
            var current = bases[index];
            var amount = index == bases.Count - 1
                ? remaining
                : PosMoney.Currency(total * current.Amount / baseTotal, runtime);
            if (amount > current.Amount)
            {
                throw new PosConflictException(
                    "Invoice discount allocation exceeds a line's eligible amount.");
            }
            result.Add(new PricedPosAllocation(current.LineIndex, amount, index));
            remaining = PosMoney.Currency(remaining - amount, runtime);
        }
        if (remaining != 0)
            throw new PosConflictException("Invoice discount allocation did not reconcile.");
        return result;
    }
}
