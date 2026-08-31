using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed class PosSalePricingService(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    public async Task<PricedPosSale> PriceAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PosSaleInput sale,
        bool canApplyDiscount,
        CancellationToken cancellationToken)
    {
        var businessDate = sale.LocalBusinessDate ?? runtime.TodayLocalDate;
        if (businessDate != runtime.TodayLocalDate)
            throw Validation("localBusinessDate", "Manual POS sales must use the current branch business date.");

        var customer = await ResolveCustomerAsync(scope, sale.CustomerId, cancellationToken);
        if (customer is null && string.IsNullOrWhiteSpace(sale.GuestName))
            throw Validation("guestName", "Select a customer or enter a guest name.");

        var appointment = await ResolveAppointmentAsync(
            scope, runtime, sale, customer, cancellationToken);
        var taxComponents = await ResolveTaxesAsync(
            scope, runtime, businessDate, cancellationToken);

        var lines = await ResolveLinesAsync(
            scope, runtime, businessDate, sale, appointment, customer is not null,
            canApplyDiscount, cancellationToken);

        var adjustments = ApplyDiscounts(
            lines, sale.Discounts ?? [], canApplyDiscount, runtime);
        CalculateTaxes(lines, taxComponents, runtime);

        var gross = PosMoney.Currency(lines.Sum(line => line.GrossAmount), runtime);
        var lineDiscount = PosMoney.Currency(lines.Sum(line => line.LineAdjustmentAmount), runtime);
        var invoiceDiscount = PosMoney.Currency(lines.Sum(line => line.InvoiceAdjustmentAmount), runtime);
        var taxable = PosMoney.Currency(lines.Sum(line => line.TaxableAmount), runtime);
        var tax = PosMoney.Currency(lines.Sum(line => line.TaxAmount), runtime);
        var beforeInvoiceRounding = PosMoney.Currency(lines.Sum(line => line.TotalAmount), runtime);
        var grandTotal = PosMoney.Invoice(beforeInvoiceRounding, runtime);
        var rounding = PosMoney.Currency(grandTotal - beforeInvoiceRounding, runtime);

        if (grandTotal < 0)
            throw new PosConflictException("POS grand total cannot be negative.");

        return new PricedPosSale(
            businessDate,
            customer,
            customer is null ? sale.GuestName?.Trim() : null,
            customer is null ? NormalizeOptional(sale.GuestMobile) : null,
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

    public static PosSaleQuoteResult ToQuote(PricedPosSale sale, PosBranchRuntime runtime) =>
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

    private async Task<PosCustomerSnapshot?> ResolveCustomerAsync(
        PosScope scope,
        Guid? customerId,
        CancellationToken cancellationToken)
    {
        if (customerId is null) return null;
        return await _dbContext.Customers
            .AsNoTracking()
            .Where(customer =>
                customer.Id == customerId &&
                customer.SalonId == scope.SalonId &&
                customer.IsActive &&
                customer.DeletedAtUtc == null)
            .Select(customer => new PosCustomerSnapshot(
                customer.Id,
                customer.Code,
                customer.FullName,
                customer.MobileNormalized))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PosNotFoundException("POS customer was not found.");
    }

    private async Task<SalonAppointment?> ResolveAppointmentAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PosSaleInput sale,
        PosCustomerSnapshot? customer,
        CancellationToken cancellationToken)
    {
        if (sale.AppointmentId is null) return null;

        var appointment = await _dbContext.Appointments
            .Include(item => item.Services.Where(service => service.DeletedAtUtc == null))
                .ThenInclude(service => service.Employees.Where(employee => employee.DeletedAtUtc == null))
                    .ThenInclude(employee => employee.Employee)
            .SingleOrDefaultAsync(item =>
                item.Id == sale.AppointmentId &&
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new PosNotFoundException("POS appointment was not found.");

        if (appointment.Status is not AppointmentStatuses.CheckedIn and not AppointmentStatuses.InService)
            throw new PosConflictException("Only checked-in or in-service appointments can be billed.");
        if (appointment.LocalAppointmentDate != (sale.LocalBusinessDate ?? runtime.TodayLocalDate))
            throw new PosConflictException("Appointment and invoice business dates must match.");

        if (appointment.CustomerId != customer?.Id)
            throw new PosConflictException("Appointment and POS customer identities do not match.");
        if (appointment.CustomerId is null &&
            !string.Equals(appointment.GuestName?.Trim(), sale.GuestName?.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new PosConflictException("Appointment and POS guest identities do not match.");

        return appointment;
    }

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
        var normalizedLines = sale.Lines.Select((line, index) => new
        {
            Input = line,
            Index = index,
            Type = NormalizeRequired(line.Type)
        }).ToArray();

        if (!hasCustomer && normalizedLines.Any(item =>
                item.Type is InvoiceLineTypes.Membership or InvoiceLineTypes.Package))
            throw new PosConflictException("Memberships and packages require a saved customer.");

        var serviceIds = normalizedLines.Where(item => item.Type == InvoiceLineTypes.Service)
            .Select(item => item.Input.ItemId).Distinct().ToArray();
        var productIds = normalizedLines.Where(item => item.Type == InvoiceLineTypes.Product)
            .Select(item => item.Input.ItemId).Distinct().ToArray();
        var membershipIds = normalizedLines.Where(item => item.Type == InvoiceLineTypes.Membership)
            .Select(item => item.Input.ItemId).Distinct().ToArray();
        var packageIds = normalizedLines.Where(item => item.Type == InvoiceLineTypes.Package)
            .Select(item => item.Input.ItemId).Distinct().ToArray();

        var services = await _dbContext.Services.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && serviceIds.Contains(item.Id) &&
                           item.IsActive && item.DeletedAtUtc == null &&
                           // Catalog bypass karke inactive category ki service bill na ho sake.
                           item.Category.IsActive && item.Category.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var serviceOverrides = await _dbContext.BranchServicePriceOverrides.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.BranchId == runtime.BranchId &&
                           serviceIds.Contains(item.ServiceId) && item.IsActive && item.DeletedAtUtc == null &&
                           item.EffectiveFrom <= businessDate &&
                           (item.EffectiveTo == null || item.EffectiveTo >= businessDate))
            .OrderByDescending(item => item.EffectiveFrom)
            .ThenByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var servicePrices = serviceOverrides.GroupBy(item => item.ServiceId)
            .ToDictionary(group => group.Key, group => group.First().Price);

        var products = await _dbContext.Products.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && productIds.Contains(item.Id) &&
                           item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var productSettings = await _dbContext.BranchProductSettings.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.BranchId == runtime.BranchId &&
                           productIds.Contains(item.ProductId) && item.IsActive && item.DeletedAtUtc == null &&
                           item.IsAvailableForSale)
            .ToDictionaryAsync(item => item.ProductId, cancellationToken);
        var stockBalances = await _dbContext.BranchStockBalances.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.BranchId == runtime.BranchId &&
                           productIds.Contains(item.ProductId))
            .ToDictionaryAsync(item => item.ProductId, cancellationToken);

        var memberships = await _dbContext.MembershipPlans.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && membershipIds.Contains(item.Id) &&
                           item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var membershipAvailability = await _dbContext.BranchMembershipPlans.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.BranchId == runtime.BranchId &&
                           membershipIds.Contains(item.MembershipPlanId) && item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.MembershipPlanId, cancellationToken);

        var packages = await _dbContext.ServicePackages.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && packageIds.Contains(item.Id) &&
                           item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var packageAvailability = await _dbContext.BranchServicePackages.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.BranchId == runtime.BranchId &&
                           packageIds.Contains(item.ServicePackageId) && item.IsActive && item.DeletedAtUtc == null &&
                           (item.AvailableFrom == null || item.AvailableFrom <= businessDate) &&
                           (item.AvailableTo == null || item.AvailableTo >= businessDate))
            .ToDictionaryAsync(item => item.ServicePackageId, cancellationToken);

        var appointmentServices = appointment?.Services
            .Where(item => item.Status != AppointmentServiceStatuses.Cancelled)
            .OrderBy(item => item.DisplayOrder)
            .ToList() ?? [];
        var usedAppointmentServices = new HashSet<Guid>();

        var requestedEmployeeIds = normalizedLines
            .SelectMany(item => item.Input.Employees ?? [])
            .Select(item => item.EmployeeId)
            .Distinct()
            .ToArray();
        var employees = await _dbContext.Employees.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && requestedEmployeeIds.Contains(item.Id) &&
                           item.IsActive && item.IsBookable && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var assignedEmployeeIds = (await _dbContext.EmployeeBranchAssignments.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.BranchId == runtime.BranchId &&
                           requestedEmployeeIds.Contains(item.EmployeeId) && item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.EmployeeId)
            .ToArrayAsync(cancellationToken)).ToHashSet();
        var bookableSkillRows = await _dbContext.EmployeeSkills.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId &&
                           requestedEmployeeIds.Contains(item.EmployeeId) &&
                           serviceIds.Contains(item.ServiceId) &&
                           item.IsActive && item.IsBookable && item.DeletedAtUtc == null)
            .Select(item => new { item.EmployeeId, item.ServiceId })
            .ToListAsync(cancellationToken);
        var bookableSkillKeys = bookableSkillRows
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
                        throw new PosConflictException("POS service lines must match the appointment service list.");
                    if (appointmentService is not null) usedAppointmentServices.Add(appointmentService.Id);
                    catalogPrice = appointmentService?.UnitPriceSnapshot ??
                                   (servicePrices.TryGetValue(service.Id, out var overridePrice) ? overridePrice : service.Price);
                    code = service.Code;
                    nameEnglish = service.NameEnglish;
                    nameArabic = service.NameArabic;
                    unit = "SERVICE";
                    break;

                case InvoiceLineTypes.Product:
                    if (!products.TryGetValue(input.ItemId, out var product) ||
                        !productSettings.TryGetValue(input.ItemId, out var productSetting))
                        throw new PosNotFoundException("A selected POS product is unavailable at this branch.");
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
                        throw new PosNotFoundException("A selected membership is unavailable at this branch.");
                    catalogPrice = membershipBranch.OverridePrice ?? membership.Price;
                    code = membership.Code;
                    nameEnglish = membership.NameEnglish;
                    nameArabic = membership.NameArabic;
                    unit = "MEMBERSHIP";
                    break;

                case InvoiceLineTypes.Package:
                    if (!packages.TryGetValue(input.ItemId, out var package) ||
                        !packageAvailability.TryGetValue(input.ItemId, out var packageBranch))
                        throw new PosNotFoundException("A selected package is unavailable at this branch.");
                    catalogPrice = packageBranch.OverridePrice ?? package.Price;
                    code = package.Code;
                    nameEnglish = package.NameEnglish;
                    nameArabic = package.NameArabic;
                    unit = "PACKAGE";
                    break;

                default:
                    throw new PosConflictException($"POS line type '{item.Type}' is not supported.");
            }

            var chargedPrice = input.ChargedUnitPrice ?? catalogPrice;
            var isPriceOverride = chargedPrice != catalogPrice;
            if (isPriceOverride && !canApplyDiscount)
                throw new PosAuthorizationException("Price overrides require pos.apply_discount permission.");
            if (isPriceOverride && string.IsNullOrWhiteSpace(input.PriceOverrideReason))
                throw Validation($"lines[{item.Index}].priceOverrideReason", "Price override reason is required.");

            var pricedEmployees = appointmentService is not null
                ? MapAppointmentEmployees(appointmentService)
                : MapRequestedEmployees(
                    input,
                    employees,
                    assignedEmployeeIds,
                    bookableSkillKeys,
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
                PriceOverrideReason = isPriceOverride ? input.PriceOverrideReason?.Trim() : null,
                ProductUnitCost = unitCost is null ? null : PosMoney.Currency(unitCost.Value, runtime),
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
            throw new PosConflictException("Every active appointment service must be included in the POS invoice.");

        return result;
    }

    private async Task<List<EffectiveTaxComponent>> ResolveTaxesAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        if (!runtime.IsTaxEnabled) return [];

        var schemes = await _dbContext.TaxSchemes.AsNoTracking()
            .Include(scheme => scheme.Components.Where(component => component.IsActive && component.DeletedAtUtc == null))
                .ThenInclude(component => component.Rates.Where(rate =>
                    rate.IsEnabled &&
                    rate.EffectiveFrom <= businessDate &&
                    (rate.EffectiveTo == null || rate.EffectiveTo >= businessDate)))
            .Where(scheme => scheme.SalonId == scope.SalonId &&
                             scheme.CountryCode == runtime.CountryCode &&
                             scheme.IsActive && scheme.DeletedAtUtc == null)
            .OrderBy(scheme => scheme.Code)
            .ToListAsync(cancellationToken);

        var result = new List<EffectiveTaxComponent>();
        foreach (var scheme in schemes)
        {
            var effective = new List<EffectiveTaxComponent>();
            foreach (var component in scheme.Components.OrderBy(item => item.CalculationOrder).ThenBy(item => item.Code))
            {
                var rate = component.Rates
                    .Where(item =>
                        (item.ScopeType == "BRANCH" && item.ScopeId == runtime.BranchId && item.BranchId == runtime.BranchId) ||
                        (item.ScopeType == "SALON" && item.ScopeId == scope.SalonId && item.BranchId == null))
                    .OrderByDescending(item => item.ScopeType == "BRANCH")
                    .ThenByDescending(item => item.EffectiveFrom)
                    .FirstOrDefault();
                if (rate is null) continue;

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

            if (effective.Count == 0) continue;
            if (scheme.PricesIncludeTax != runtime.PricesIncludeTax)
                throw new PosConflictException(
                    $"Tax scheme '{scheme.Code}' price mode conflicts with the effective branch settings.");
            result.AddRange(effective);
        }

        if (result.Count == 0)
            throw new PosConflictException("Tax is enabled but no effective branch or salon tax rate is configured.");
        return result;
    }

    private static List<PricedPosAdjustment> ApplyDiscounts(
        IReadOnlyList<PricedPosLine> lines,
        IReadOnlyCollection<PosDiscountInput> inputs,
        bool canApplyDiscount,
        PosBranchRuntime runtime)
    {
        if (inputs.Count > 0 && !canApplyDiscount)
            throw new PosAuthorizationException("Manual discounts require pos.apply_discount permission.");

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
                line.LineAdjustmentAmount = PosMoney.Currency(line.LineAdjustmentAmount + amount, runtime);
                result.Add(new PricedPosAdjustment(
                    lineIndex, method, input.Value, amount, input.Reason.Trim(), displayOrder++, []));
                continue;
            }

            var bases = lines.Select((line, index) => new
            {
                Index = index,
                Amount = line.GrossAmount - line.LineAdjustmentAmount - line.InvoiceAdjustmentAmount
            }).Where(item => item.Amount > 0).ToArray();
            var eligibleTotal = PosMoney.Currency(bases.Sum(item => item.Amount), runtime);
            var invoiceAmount = DiscountAmount(eligibleTotal, method, input.Value, runtime);
            EnsureDiscountFits(invoiceAmount, eligibleTotal);
            var allocations = Allocate(invoiceAmount, bases.Select(item => (item.Index, item.Amount)).ToArray(), runtime);
            foreach (var allocation in allocations)
            {
                lines[allocation.LineIndex].InvoiceAdjustmentAmount = PosMoney.Currency(
                    lines[allocation.LineIndex].InvoiceAdjustmentAmount + allocation.Amount, runtime);
            }
            result.Add(new PricedPosAdjustment(
                null, method, input.Value, invoiceAmount, input.Reason.Trim(), displayOrder++, allocations));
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
            if (discounted < 0) throw new PosConflictException("POS line discount exceeds its eligible amount.");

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
                var taxable = PosMoney.Currency(discounted / (1 + combinedRate / 100m), runtime);
                var totalTax = PosMoney.Currency(discounted - taxable, runtime);
                var allocations = AllocateTax(totalTax, components, combinedRate, runtime);
                line.TaxableAmount = taxable;
                line.TaxAmount = totalTax;
                line.TotalAmount = discounted;
                line.TaxComponents.AddRange(components.Select((component, index) => new PricedTaxComponent(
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
                    var amount = PosMoney.Currency(discounted * component.Rate / 100m, runtime);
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
                line.TaxAmount = PosMoney.Currency(line.TaxComponents.Sum(item => item.TaxAmount), runtime);
                line.TotalAmount = PosMoney.Currency(discounted + line.TaxAmount, runtime);
            }
        }
    }

    private static List<PricedPosEmployee> MapAppointmentEmployees(AppointmentService service) =>
        service.Employees
            .OrderByDescending(item => item.IsPrimary)
            .ThenBy(item => item.Employee.Code)
            .Select(item => new PricedPosEmployee(
                item.EmployeeId,
                item.Employee.Code,
                item.Employee.NameEnglish,
                item.IsPrimary,
                item.ContributionMethod,
                item.ContributionValue))
            .ToList();

    private static List<PricedPosEmployee> MapRequestedEmployees(
        PosSaleLineInput input,
        IReadOnlyDictionary<Guid, EmployeeProfile> employees,
        IReadOnlySet<Guid> assignedEmployeeIds,
        IReadOnlySet<(Guid EmployeeId, Guid ServiceId)> bookableSkillKeys,
        Guid serviceId,
        int lineIndex)
    {
        var requested = input.Employees?.ToArray() ?? [];
        if (requested.Length == 0) return [];

        // UI ko bypass karke unskilled/non-bookable staff invoice me attach na ho.
        if (requested.Any(item =>
                !employees.ContainsKey(item.EmployeeId) ||
                !assignedEmployeeIds.Contains(item.EmployeeId) ||
                !bookableSkillKeys.Contains((item.EmployeeId, serviceId))))
            throw new PosNotFoundException("A selected POS employee is unavailable or not bookable for this service.");

        var usesPercentages = requested.Any(item => item.ContributionPercentage.HasValue);
        return requested.Select(item =>
        {
            var employee = employees[item.EmployeeId];
            return new PricedPosEmployee(
                employee.Id,
                employee.Code,
                employee.NameEnglish,
                item.IsPrimary,
                usesPercentages ? AppointmentContributionMethods.Percentage :
                    requested.Length == 1 ? AppointmentContributionMethods.Individual : AppointmentContributionMethods.RoleBased,
                item.ContributionPercentage);
        }).ToList();
    }

    private static decimal DiscountAmount(
        decimal eligible,
        string method,
        decimal requested,
        PosBranchRuntime runtime) => method switch
    {
        InvoiceAdjustmentCalculationMethods.Amount => PosMoney.Currency(requested, runtime),
        InvoiceAdjustmentCalculationMethods.Percentage => PosMoney.Currency(eligible * requested / 100m, runtime),
        _ => throw new PosConflictException($"Discount calculation method '{method}' is not supported.")
    };

    private static void EnsureDiscountFits(decimal discount, decimal eligible)
    {
        if (discount <= 0 || discount > eligible)
            throw new PosConflictException("A POS discount must be positive and cannot exceed its eligible amount.");
    }

    private static IReadOnlyList<PricedPosAllocation> Allocate(
        decimal total,
        IReadOnlyList<(int LineIndex, decimal Amount)> bases,
        PosBranchRuntime runtime)
    {
        if (total == 0) return [];
        if (bases.Count == 0) throw new PosConflictException("The invoice discount has no eligible lines.");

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
                throw new PosConflictException("Invoice discount allocation exceeds a line's eligible amount.");
            result.Add(new PricedPosAllocation(current.LineIndex, amount, index));
            remaining = PosMoney.Currency(remaining - amount, runtime);
        }
        if (remaining != 0) throw new PosConflictException("Invoice discount allocation did not reconcile.");
        return result;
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

    private static string NormalizeRequired(string value) => value.Trim().ToUpperInvariant();
    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PosValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });
}
