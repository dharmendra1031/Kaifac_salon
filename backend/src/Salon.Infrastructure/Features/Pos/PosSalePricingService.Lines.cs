using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosSalePricingService
{
    private async Task<List<PricedPosLine>> ResolveLinesAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        DateOnly businessDate,
        PosSaleInput sale,
        SalonAppointment? appointment,
        bool hasCustomer,
        bool canApplyDiscount,
        CancellationToken cancellationToken)
    {
        var enabledModules = await _moduleAccessResolver.GetEnabledModuleCodesAsync(
            scope.SalonId, runtime.BranchId, cancellationToken);

        var normalizedLines = sale.Lines.Select((line, index) => new
        {
            Input = line,
            Index = index,
            Type = NormalizeRequired(line.Type)
        }).ToArray();

        if (!hasCustomer && normalizedLines.Any(item =>
                item.Type is InvoiceLineTypes.Membership or InvoiceLineTypes.Package))
        {
            throw new PosConflictException(
                "Memberships and packages require a saved customer.");
        }

        // Direct quote/sale API requests must follow the same branch module rules as the catalog.
        foreach (var line in normalizedLines)
        {
            var requiredModule = line.Type switch
            {
                InvoiceLineTypes.Product => "PRODUCTS",
                InvoiceLineTypes.Membership => "MEMBERSHIP",
                InvoiceLineTypes.Package => "PACKAGES",
                _ => null
            };
            if (requiredModule is not null && !enabledModules.Contains(requiredModule))
                throw new PosConflictException(
                    $"The {requiredModule} module is disabled for this POS branch.");
        }

        var serviceIds = normalizedLines
            .Where(item => item.Type == InvoiceLineTypes.Service)
            .Select(item => item.Input.ItemId)
            .Distinct()
            .ToArray();
        var productIds = normalizedLines
            .Where(item => item.Type == InvoiceLineTypes.Product)
            .Select(item => item.Input.ItemId)
            .Distinct()
            .ToArray();
        var membershipIds = normalizedLines
            .Where(item => item.Type == InvoiceLineTypes.Membership)
            .Select(item => item.Input.ItemId)
            .Distinct()
            .ToArray();
        var packageIds = normalizedLines
            .Where(item => item.Type == InvoiceLineTypes.Package)
            .Select(item => item.Input.ItemId)
            .Distinct()
            .ToArray();

        var services = await _dbContext.Services.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                serviceIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                // Catalog bypass karke inactive category ki service bill na ho sake.
                item.Category.IsActive &&
                item.Category.DeletedAtUtc == null &&
                // Catalog visibility is not an authorization boundary: repeat branch validation on posting.
                item.BranchAvailability.Any(availability =>
                    availability.BranchId == runtime.BranchId &&
                    availability.IsActive &&
                    availability.DeletedAtUtc == null))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var serviceOverrides = await _dbContext.BranchServicePriceOverrides.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                serviceIds.Contains(item.ServiceId) &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.EffectiveFrom <= businessDate &&
                (item.EffectiveTo == null || item.EffectiveTo >= businessDate))
            .OrderByDescending(item => item.EffectiveFrom)
            .ThenByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var servicePrices = serviceOverrides
            .GroupBy(item => item.ServiceId)
            .ToDictionary(group => group.Key, group => group.First().Price);

        var products = await _dbContext.Products.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                productIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var productSettings = await _dbContext.BranchProductSettings.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                productIds.Contains(item.ProductId) &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.IsAvailableForSale)
            .ToDictionaryAsync(item => item.ProductId, cancellationToken);
        var stockBalances = await _dbContext.BranchStockBalances.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                productIds.Contains(item.ProductId))
            .ToDictionaryAsync(item => item.ProductId, cancellationToken);

        var memberships = await _dbContext.MembershipPlans.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                membershipIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var membershipAvailability = await _dbContext.BranchMembershipPlans.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                membershipIds.Contains(item.MembershipPlanId) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.MembershipPlanId, cancellationToken);

        var packages = await _dbContext.ServicePackages.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                packageIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var packageAvailability = await _dbContext.BranchServicePackages.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                packageIds.Contains(item.ServicePackageId) &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                (item.AvailableFrom == null || item.AvailableFrom <= businessDate) &&
                (item.AvailableTo == null || item.AvailableTo >= businessDate))
            .ToDictionaryAsync(item => item.ServicePackageId, cancellationToken);

        var appointmentServices = appointment?.Services
            .Where(item => item.Status != AppointmentServiceStatuses.Cancelled)
            .OrderBy(item => item.DisplayOrder)
            .ToList() ?? [];
        var usedAppointmentServices = new HashSet<long>();

        var requestedEmployeeIds = normalizedLines
            .SelectMany(item => item.Input.Employees ?? [])
            .Select(item => item.EmployeeId)
            .Distinct()
            .ToArray();
        var employees = await _dbContext.Employees.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                requestedEmployeeIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var assignedEmployeeIds = (await _dbContext.EmployeeBranchAssignments.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                requestedEmployeeIds.Contains(item.EmployeeId) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .Select(item => item.EmployeeId)
            .ToArrayAsync(cancellationToken))
            .ToHashSet();
        var activeSkillRows = await _dbContext.EmployeeSkills.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                requestedEmployeeIds.Contains(item.EmployeeId) &&
                serviceIds.Contains(item.ServiceId) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .Select(item => new { item.EmployeeId, item.ServiceId })
            .ToListAsync(cancellationToken);
        var activeSkillKeys = activeSkillRows
            .Select(item => (item.EmployeeId, item.ServiceId))
            .ToHashSet();

        var result = new List<PricedPosLine>(normalizedLines.Length);
        foreach (var item in normalizedLines)
        {
            var input = item.Input;
            var catalogPrice = 0m;
            string code;
            string nameEnglish;
            string nameArabic;
            string unit;
            decimal? unitCost = null;
            var trackStock = false;
            AppointmentService? appointmentService = null;

            switch (item.Type)
            {
                case InvoiceLineTypes.Service:
                    if (!services.TryGetValue(input.ItemId, out var service))
                        throw new PosNotFoundException("A selected POS service was not found.");
                    appointmentService = appointmentServices.FirstOrDefault(candidate =>
                        candidate.ServiceId == service.Id &&
                        candidate.Quantity == input.Quantity &&
                        !usedAppointmentServices.Contains(candidate.Id));
                    if (appointment is not null && appointmentService is null)
                    {
                        throw new PosConflictException(
                            "POS service lines must match the appointment service list.");
                    }
                    if (appointmentService is not null)
                        usedAppointmentServices.Add(appointmentService.Id);
                    catalogPrice = appointmentService?.UnitPriceSnapshot ??
                        (servicePrices.TryGetValue(service.Id, out var overridePrice)
                            ? overridePrice
                            : service.Price);
                    code = service.Code;
                    nameEnglish = service.NameEnglish;
                    nameArabic = service.NameArabic;
                    unit = "SERVICE";
                    break;

                case InvoiceLineTypes.Product:
                    if (!products.TryGetValue(input.ItemId, out var product) ||
                        !productSettings.TryGetValue(input.ItemId, out var productSetting))
                    {
                        throw new PosNotFoundException(
                            "A selected POS product is unavailable at this branch.");
                    }
                    catalogPrice = productSetting.OverridePrice ?? product.RetailPrice;
                    code = product.Code;
                    nameEnglish = product.NameEnglish;
                    nameArabic = product.NameArabic;
                    unit = product.UnitOfMeasure;
                    trackStock = product.TrackStock;
                    unitCost = product.TrackStock
                        ? stockBalances.GetValueOrDefault(product.Id)?.AverageUnitCost ?? 0
                        : product.CostPrice;
                    break;

                case InvoiceLineTypes.Membership:
                    if (!memberships.TryGetValue(input.ItemId, out var membership) ||
                        !membershipAvailability.TryGetValue(input.ItemId, out var membershipBranch))
                    {
                        throw new PosNotFoundException(
                            "A selected membership is unavailable at this branch.");
                    }
                    catalogPrice = membershipBranch.OverridePrice ?? membership.Price;
                    code = membership.Code;
                    nameEnglish = membership.NameEnglish;
                    nameArabic = membership.NameArabic;
                    unit = "MEMBERSHIP";
                    break;

                case InvoiceLineTypes.Package:
                    if (!packages.TryGetValue(input.ItemId, out var package) ||
                        !packageAvailability.TryGetValue(input.ItemId, out var packageBranch))
                    {
                        throw new PosNotFoundException(
                            "A selected package is unavailable at this branch.");
                    }
                    catalogPrice = packageBranch.OverridePrice ?? package.Price;
                    code = package.Code;
                    nameEnglish = package.NameEnglish;
                    nameArabic = package.NameArabic;
                    unit = "PACKAGE";
                    break;

                default:
                    throw new PosConflictException(
                        $"POS line type '{item.Type}' is not supported.");
            }

            var chargedPrice = input.ChargedUnitPrice ?? catalogPrice;
            var isPriceOverride = chargedPrice != catalogPrice;
            if (isPriceOverride && !canApplyDiscount)
            {
                throw new PosAuthorizationException(
                    "Price overrides require pos.apply_discount permission.");
            }
            if (isPriceOverride && string.IsNullOrWhiteSpace(input.PriceOverrideReason))
            {
                throw Validation(
                    $"lines[{item.Index}].priceOverrideReason",
                    "Price override reason is required.");
            }

            var pricedEmployees = appointmentService is not null
                ? MapAppointmentEmployees(appointmentService)
                : MapRequestedEmployees(
                    input,
                    employees,
                    assignedEmployeeIds,
                    activeSkillKeys,
                    input.ItemId,
                    item.Index);

            result.Add(new PricedPosLine
            {
                Type = item.Type,
                ItemId = input.ItemId,
                Code = code,
                NameEnglish = nameEnglish,
                NameArabic = nameArabic,
                UnitOfMeasure = unit,
                Quantity = input.Quantity,
                CatalogUnitPrice = PosMoney.Currency(catalogPrice, runtime),
                ChargedUnitPrice = PosMoney.Currency(chargedPrice, runtime),
                PriceOverrideReason = isPriceOverride
                    ? input.PriceOverrideReason?.Trim()
                    : null,
                ProductUnitCost = unitCost is null
                    ? null
                    : PosMoney.Currency(unitCost.Value, runtime),
                TrackStock = trackStock,
                AppointmentServiceId = appointmentService?.Id,
                DisplayOrder = item.Index,
                Notes = NormalizeOptional(input.Notes),
                Employees = pricedEmployees,
                GrossAmount = PosMoney.Currency(input.Quantity * chargedPrice, runtime),
                TaxComponents = []
            });
        }

        if (appointment is not null && usedAppointmentServices.Count != appointmentServices.Count)
        {
            throw new PosConflictException(
                "Every active appointment service must be included in the POS invoice.");
        }

        return result;
    }
}
