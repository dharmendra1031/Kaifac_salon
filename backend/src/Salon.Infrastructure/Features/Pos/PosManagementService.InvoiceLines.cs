using Salon.Application.Features.Pos;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private static List<InvoiceLine> AddLines(
        SalonInvoice invoice,
        PricedPosSale sale,
        PosScope scope,
        PosBranchRuntime runtime)
    {
        var result = new List<InvoiceLine>(sale.Lines.Count);
        foreach (var priced in sale.Lines)
        {
            var line = new InvoiceLine
            {
                SalonId = scope.SalonId,
                InvoiceId = invoice.Id,
                ItemReferenceId = priced.ItemId,
                ServiceId = priced.Type == InvoiceLineTypes.Service ? priced.ItemId : null,
                ProductId = priced.Type == InvoiceLineTypes.Product ? priced.ItemId : null,
                MembershipPlanId = priced.Type == InvoiceLineTypes.Membership ? priced.ItemId : null,
                ServicePackageId = priced.Type == InvoiceLineTypes.Package ? priced.ItemId : null,
                AppointmentServiceId = priced.AppointmentServiceId,
                AppointmentId = priced.AppointmentServiceId is null ? null : sale.Appointment?.Id,
                LineType = priced.Type,
                ItemCodeSnapshot = priced.Code,
                ItemNameEnglishSnapshot = priced.NameEnglish,
                ItemNameArabicSnapshot = priced.NameArabic,
                UnitOfMeasureSnapshot = priced.UnitOfMeasure,
                Quantity = priced.Quantity,
                CatalogUnitPriceSnapshot = priced.CatalogUnitPrice,
                ChargedUnitPriceSnapshot = priced.ChargedUnitPrice,
                PriceOverrideReason = priced.PriceOverrideReason,
                ProductUnitCostSnapshot = priced.ProductUnitCost,
                ProductTotalCostSnapshot = priced.ProductUnitCost is null
                    ? null
                    : PosMoney.Currency(priced.ProductUnitCost.Value * priced.Quantity, runtime),
                GrossAmount = priced.GrossAmount,
                LineAdjustmentAmount = priced.LineAdjustmentAmount,
                AllocatedInvoiceAdjustmentAmount = priced.InvoiceAdjustmentAmount,
                DiscountedAmount = priced.GrossAmount -
                                   priced.LineAdjustmentAmount -
                                   priced.InvoiceAdjustmentAmount,
                TaxableBaseAmount = priced.TaxableAmount,
                TaxAmount = priced.TaxAmount,
                LineTotalAmount = priced.TotalAmount,
                PricesIncludeTaxSnapshot = runtime.PricesIncludeTax,
                DisplayOrder = priced.DisplayOrder,
                Notes = priced.Notes,
                CreatedByUserId = scope.UserId
            };

            foreach (var employee in priced.Employees)
            {
                line.Employees.Add(new InvoiceLineEmployee
                {
                    SalonId = scope.SalonId,
                    InvoiceId = invoice.Id,
                    InvoiceLineId = line.Id,
                    InvoiceLineType = InvoiceLineTypes.Service,
                    EmployeeId = employee.EmployeeId,
                    EmployeeCodeSnapshot = employee.Code,
                    EmployeeNameSnapshot = employee.Name,
                    IsPrimary = employee.IsPrimary,
                    ContributionMethod = employee.ContributionMethod,
                    ContributionValue = employee.ContributionValue
                });
            }
            foreach (var component in priced.TaxComponents)
            {
                line.TaxComponents.Add(new InvoiceLineTaxComponent
                {
                    SalonId = scope.SalonId,
                    InvoiceId = invoice.Id,
                    InvoiceLineId = line.Id,
                    TaxSchemeId = component.TaxSchemeId,
                    TaxComponentId = component.TaxComponentId,
                    ComponentCodeSnapshot = component.Code,
                    ComponentNameEnglishSnapshot = component.Name,
                    ComponentNameArabicSnapshot = component.Name,
                    PricesIncludeTaxSnapshot = component.PricesIncludeTax,
                    RatePercentageSnapshot = component.Rate,
                    TaxableAmount = component.TaxableAmount,
                    TaxAmount = component.TaxAmount,
                    CalculationOrder = component.CalculationOrder,
                    DisplayOrder = component.DisplayOrder
                });
            }

            invoice.Lines.Add(line);
            result.Add(line);
        }
        return result;
    }

    private static void AddAdjustments(
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> lines,
        PricedPosSale sale,
        PosScope scope)
    {
        foreach (var priced in sale.Adjustments)
        {
            var invoiceLine = priced.LineIndex is int lineIndex
                ? lines[lineIndex]
                : null;

            var adjustment = new InvoiceAdjustment
            {
                SalonId = scope.SalonId,
                InvoiceId = invoice.Id,
                InvoiceLine = invoiceLine,
                Scope = invoiceLine is null
                    ? InvoiceAdjustmentScopes.Invoice
                    : InvoiceAdjustmentScopes.Line,
                AdjustmentType = InvoiceAdjustmentTypes.ManualDiscount,
                CalculationMethod = priced.CalculationMethod,
                RequestedValue = priced.RequestedValue,
                CalculatedAmount = priced.Amount,
                Reason = priced.Reason,
                DisplayOrder = priced.DisplayOrder
            };

            foreach (var allocation in priced.Allocations)
            {
                // Line IDs database save par milte hain, isliye relationship navigation se bind hoti hai.
                adjustment.Allocations.Add(new InvoiceAdjustmentAllocation
                {
                    SalonId = scope.SalonId,
                    InvoiceId = invoice.Id,
                    Adjustment = adjustment,
                    InvoiceLine = lines[allocation.LineIndex],
                    AdjustmentScope = InvoiceAdjustmentScopes.Invoice,
                    AllocatedAmount = allocation.Amount,
                    DisplayOrder = allocation.DisplayOrder
                });
            }

            invoice.Adjustments.Add(adjustment);
        }
    }
}
