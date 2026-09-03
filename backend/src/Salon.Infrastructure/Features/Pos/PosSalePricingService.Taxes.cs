using Salon.Application.Features.Pos;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosSalePricingService
{
    private async Task<List<EffectiveTaxComponent>> ResolveTaxesAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        if (!runtime.IsTaxEnabled)
            return [];

        var schemes = await _dbContext.TaxSchemes.AsNoTracking()
            .Include(scheme => scheme.Components.Where(component =>
                component.IsActive && component.DeletedAtUtc == null))
                .ThenInclude(component => component.Rates.Where(rate =>
                    rate.IsEnabled &&
                    rate.EffectiveFrom <= businessDate &&
                    (rate.EffectiveTo == null || rate.EffectiveTo >= businessDate)))
            .Where(scheme =>
                scheme.SalonId == scope.SalonId &&
                scheme.CountryCode == runtime.CountryCode &&
                scheme.IsActive &&
                scheme.DeletedAtUtc == null)
            .OrderBy(scheme => scheme.Code)
            .ToListAsync(cancellationToken);

        var result = new List<EffectiveTaxComponent>();
        foreach (var scheme in schemes)
        {
            var effective = new List<EffectiveTaxComponent>();
            foreach (var component in scheme.Components
                         .OrderBy(item => item.CalculationOrder)
                         .ThenBy(item => item.Code))
            {
                var rate = component.Rates
                    .Where(item =>
                        (item.ScopeType == "BRANCH" &&
                         item.ScopeId == runtime.BranchId &&
                         item.BranchId == runtime.BranchId) ||
                        (item.ScopeType == "SALON" &&
                         item.ScopeId == scope.SalonId &&
                         item.BranchId == null))
                    .OrderByDescending(item => item.ScopeType == "BRANCH")
                    .ThenByDescending(item => item.EffectiveFrom)
                    .FirstOrDefault();
                if (rate is null)
                    continue;

                effective.Add(new EffectiveTaxComponent(
                    scheme.Id,
                    component.Id,
                    component.Code,
                    component.Name,
                    scheme.PricesIncludeTax,
                    rate.Percentage,
                    component.CalculationOrder,
                    effective.Count));
            }

            if (effective.Count == 0)
                continue;
            if (scheme.PricesIncludeTax != runtime.PricesIncludeTax)
            {
                throw new PosConflictException(
                    $"Tax scheme '{scheme.Code}' price mode conflicts with the effective branch settings.");
            }
            result.AddRange(effective);
        }

        if (result.Count == 0)
        {
            throw new PosConflictException(
                "Tax is enabled but no effective branch or salon tax rate is configured.");
        }
        return result;
    }

    private static void CalculateTaxes(
        IReadOnlyList<PricedPosLine> lines,
        IReadOnlyList<EffectiveTaxComponent> components,
        PosBranchRuntime runtime)
    {
        foreach (var line in lines)
        {
            var discounted = PosMoney.Currency(
                line.GrossAmount - line.LineAdjustmentAmount - line.InvoiceAdjustmentAmount,
                runtime);
            if (discounted < 0)
                throw new PosConflictException("POS line discount exceeds its eligible amount.");

            if (components.Count == 0)
            {
                line.TaxableAmount = discounted;
                line.TaxAmount = 0;
                line.TotalAmount = discounted;
                continue;
            }

            if (runtime.PricesIncludeTax)
            {
                var combinedRate = components.Sum(component => component.Rate);
                if (combinedRate <= 0)
                {
                    line.TaxableAmount = discounted;
                    line.TotalAmount = discounted;
                    continue;
                }

                var taxable = PosMoney.Currency(
                    discounted / (1 + combinedRate / 100m),
                    runtime);
                var totalTax = PosMoney.Currency(discounted - taxable, runtime);
                var allocations = AllocateTax(totalTax, components, combinedRate, runtime);
                line.TaxableAmount = taxable;
                line.TaxAmount = totalTax;
                line.TotalAmount = discounted;
                line.TaxComponents.AddRange(components.Select((component, index) =>
                    new PricedTaxComponent(
                        component.TaxSchemeId,
                        component.TaxComponentId,
                        component.Code,
                        component.Name,
                        true,
                        component.Rate,
                        taxable,
                        allocations[index],
                        component.CalculationOrder,
                        component.DisplayOrder)));
            }
            else
            {
                line.TaxableAmount = discounted;
                foreach (var component in components)
                {
                    var amount = PosMoney.Currency(
                        discounted * component.Rate / 100m,
                        runtime);
                    line.TaxComponents.Add(new PricedTaxComponent(
                        component.TaxSchemeId,
                        component.TaxComponentId,
                        component.Code,
                        component.Name,
                        false,
                        component.Rate,
                        discounted,
                        amount,
                        component.CalculationOrder,
                        component.DisplayOrder));
                }
                line.TaxAmount = PosMoney.Currency(
                    line.TaxComponents.Sum(item => item.TaxAmount),
                    runtime);
                line.TotalAmount = PosMoney.Currency(discounted + line.TaxAmount, runtime);
            }
        }
    }

    private static decimal[] AllocateTax(
        decimal total,
        IReadOnlyList<EffectiveTaxComponent> components,
        decimal combinedRate,
        PosBranchRuntime runtime)
    {
        var amounts = new decimal[components.Count];
        var remaining = total;
        for (var index = 0; index < components.Count; index++)
        {
            amounts[index] = index == components.Count - 1
                ? remaining
                : PosMoney.Currency(total * components[index].Rate / combinedRate, runtime);
            remaining = PosMoney.Currency(remaining - amounts[index], runtime);
        }
        return amounts;
    }
}
