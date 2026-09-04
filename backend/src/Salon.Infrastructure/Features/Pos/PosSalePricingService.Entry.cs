using Salon.Application.Features.Pos;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosSalePricingService
{
    public async Task<PricedPosSale> PriceAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PosSaleInput sale,
        bool canApplyDiscount,
        CancellationToken cancellationToken)
    {
        var businessDate = sale.LocalBusinessDate ?? runtime.TodayLocalDate;
        if (businessDate != runtime.TodayLocalDate)
        {
            throw Validation(
                "localBusinessDate",
                "Manual POS sales must use the current branch business date.");
        }

        var customer = await ResolveCustomerAsync(scope, sale.CustomerId, cancellationToken);
        if (customer is null && string.IsNullOrWhiteSpace(sale.GuestName))
            throw Validation("guestName", "Select a customer or enter a guest name.");

        var appointment = await ResolveAppointmentAsync(
            scope,
            runtime,
            sale,
            customer,
            cancellationToken);
        var taxComponents = await ResolveTaxesAsync(
            scope,
            runtime,
            businessDate,
            cancellationToken);
        var lines = await ResolveLinesAsync(
            scope,
            runtime,
            businessDate,
            sale,
            appointment,
            customer is not null,
            canApplyDiscount,
            cancellationToken);

        var adjustments = ApplyDiscounts(
            lines,
            sale.Discounts ?? [],
            canApplyDiscount,
            runtime);
        CalculateTaxes(lines, taxComponents, runtime);

        var gross = PosMoney.Currency(lines.Sum(line => line.GrossAmount), runtime);
        var lineDiscount = PosMoney.Currency(
            lines.Sum(line => line.LineAdjustmentAmount),
            runtime);
        var invoiceDiscount = PosMoney.Currency(
            lines.Sum(line => line.InvoiceAdjustmentAmount),
            runtime);
        var taxable = PosMoney.Currency(lines.Sum(line => line.TaxableAmount), runtime);
        var tax = PosMoney.Currency(lines.Sum(line => line.TaxAmount), runtime);
        var beforeInvoiceRounding = PosMoney.Currency(
            lines.Sum(line => line.TotalAmount),
            runtime);
        var grandTotal = PosMoney.Invoice(beforeInvoiceRounding, runtime);
        var rounding = PosMoney.Currency(grandTotal - beforeInvoiceRounding, runtime);

        if (grandTotal < 0)
            throw new PosConflictException("POS grand total cannot be negative.");

        var guestName = customer is null
            ? appointment?.GuestName?.Trim() ?? sale.GuestName?.Trim()
            : null;
        var guestMobile = customer is null
            ? appointment?.GuestMobileNormalized ?? NormalizeOptional(sale.GuestMobile)
            : null;

        return new PricedPosSale(
            businessDate,
            customer,
            guestName,
            guestMobile,
            appointment,
            lines,
            adjustments,
            gross,
            lineDiscount,
            invoiceDiscount,
            taxable,
            tax,
            rounding,
            grandTotal);
    }

    public static PosSaleQuoteResult ToQuote(
        PricedPosSale sale,
        PosBranchRuntime runtime) =>
        new(
            sale.LocalBusinessDate,
            sale.Lines.Select(line => new PosSaleLineResult(
                null,
                line.DisplayOrder,
                line.Type,
                line.ItemId,
                line.Code,
                line.NameEnglish,
                line.NameArabic,
                line.Quantity,
                line.ChargedUnitPrice,
                line.GrossAmount,
                line.LineAdjustmentAmount + line.InvoiceAdjustmentAmount,
                line.TaxAmount,
                line.TotalAmount)).ToArray(),
            new PosSaleTotalsResult(
                sale.GrossAmount,
                sale.LineAdjustmentAmount + sale.InvoiceAdjustmentAmount,
                sale.TaxableAmount,
                sale.TaxAmount,
                sale.RoundingAmount,
                sale.GrandTotalAmount,
                runtime.CurrencyCode,
                runtime.CurrencyDecimalDigits));
}
