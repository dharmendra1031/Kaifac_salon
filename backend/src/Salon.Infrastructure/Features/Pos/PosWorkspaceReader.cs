using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Features.Configuration;

namespace Salon.Infrastructure.Features.Pos;

internal sealed class PosWorkspaceReader(SalonDbContext dbContext, ModuleAccessResolver moduleAccessResolver)
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ModuleAccessResolver _moduleAccessResolver = moduleAccessResolver;

    public async Task<PosWorkspaceResult> GetWorkspaceAsync(
        PosScope scope,
        PosAccessSnapshot access,
        PosBranchRuntime runtime,
        CancellationToken cancellationToken)
    {
        var allowedCodes = PosPaymentMethodPolicy.AllowedCodes(runtime.CountryCode);

        var methods = await _dbContext.SalonPaymentMethods.AsNoTracking()
            .Include(item => item.PaymentMethod)
            .Where(item => item.SalonId == scope.SalonId && item.IsEnabled &&
                           item.PaymentMethod.IsActive && item.PaymentMethod.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);
        var overrides = await _dbContext.BranchPaymentMethodOverrides.AsNoTracking()
            .Where(item => item.BranchId == runtime.BranchId)
            .ToDictionaryAsync(item => item.PaymentMethodId, cancellationToken);

        var effectiveMethods = methods
            .Where(item => allowedCodes.Contains(item.PaymentMethod.Code))
            .Where(item => !overrides.TryGetValue(item.PaymentMethodId, out var branchOverride) || branchOverride.IsEnabled)
            .Select(item =>
            {
                overrides.TryGetValue(item.PaymentMethodId, out var branchOverride);
                return new PosPaymentMethodResult(
                    item.Id,
                    item.PaymentMethod.Code,
                    item.DisplayName,
                    branchOverride?.DisplayOrder ?? item.DisplayOrder,
                    item.PaymentMethod.Code == "CASH",
                    item.ProviderCode);
            })
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Code)
            .ToArray();

        if (effectiveMethods.Length == 0)
            throw new PosConflictException("No approved payment method is enabled for this POS branch.");

        var identity = await _dbContext.Branches.AsNoTracking()
            .Where(item => item.Id == runtime.BranchId && item.SalonId == scope.SalonId)
            .Select(item => new
            {
                SalonName = item.Salon.Name,
                item.Phone,
                item.Email,
                item.AddressLine1,
                item.AddressLine2,
                item.Locality,
                item.AdministrativeArea,
                item.PostalCode
            })
            .SingleAsync(cancellationToken);

        var branch = new PosBranchResult(
            runtime.BranchId,
            runtime.BranchCode,
            runtime.BranchName,
            runtime.PosNo,
            identity.SalonName,
            identity.Phone,
            identity.Email,
            identity.AddressLine1,
            identity.AddressLine2,
            identity.Locality,
            identity.AdministrativeArea,
            identity.PostalCode,
            runtime.CountryCode,
            runtime.CurrencyCode,
            runtime.CurrencyDecimalDigits,
            runtime.TimeZoneId,
            runtime.TodayLocalDate,
            access.SaleCreatableBranchIds.Contains(runtime.BranchId),
            access.DiscountApplicableBranchIds.Contains(runtime.BranchId),
            access.RefundableBranchIds.Contains(runtime.BranchId),
            access.VoidableBranchIds.Contains(runtime.BranchId),
            runtime.Features.CashRegisterRequired,
            runtime.Features.AppointmentsEnabled);

        var discountReasons = await DiscountReasonCatalog.ReadAsync(
            _dbContext, scope.SalonId, runtime.BranchId, cancellationToken);
        var enabledModuleCodes = await _moduleAccessResolver.GetEnabledModuleCodesAsync(
            scope.SalonId, runtime.BranchId, cancellationToken);
        return new PosWorkspaceResult(branch, effectiveMethods, discountReasons)
        {
            EnabledModuleCodes = enabledModuleCodes.OrderBy(code => code).ToArray()
        };
    }

    public async Task<IReadOnlyCollection<PosCatalogItemResult>> GetCatalogAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PosCatalogQuery query,
        CancellationToken cancellationToken)
    {
        var enabledModules = await _moduleAccessResolver.GetEnabledModuleCodesAsync(
            scope.SalonId, runtime.BranchId, cancellationToken);
        var search = NormalizeOptional(query.Search);
        var servicesQuery = _dbContext.Services.AsNoTracking().Where(item =>
            item.SalonId == scope.SalonId &&
            item.IsActive &&
            item.DeletedAtUtc == null &&
            // POS me sirf current branch ke liye enabled active-category services dikhni chahiye.
            item.Category.IsActive &&
            item.Category.DeletedAtUtc == null &&
            item.BranchAvailability.Any(availability =>
                availability.BranchId == runtime.BranchId &&
                availability.IsActive &&
                availability.DeletedAtUtc == null));
        var productsQuery = _dbContext.Products.AsNoTracking().Where(item =>
            item.SalonId == scope.SalonId && item.IsActive && item.DeletedAtUtc == null);
        var membershipsQuery = _dbContext.MembershipPlans.AsNoTracking().Where(item =>
            item.SalonId == scope.SalonId && item.IsActive && item.DeletedAtUtc == null);
        var packagesQuery = _dbContext.ServicePackages.AsNoTracking().Where(item =>
            item.SalonId == scope.SalonId && item.IsActive && item.DeletedAtUtc == null);

        if (search is not null)
        {
            servicesQuery = servicesQuery.Where(item => item.Code.Contains(search) ||
                item.NameEnglish.Contains(search) || item.NameArabic.Contains(search));
            productsQuery = productsQuery.Where(item => item.Code.Contains(search) ||
                item.NameEnglish.Contains(search) || item.NameArabic.Contains(search) ||
                item.Barcodes.Any(barcode => barcode.IsActive && barcode.DeletedAtUtc == null && barcode.Barcode.Contains(search)));
            membershipsQuery = membershipsQuery.Where(item => item.Code.Contains(search) ||
                item.NameEnglish.Contains(search) || item.NameArabic.Contains(search));
            packagesQuery = packagesQuery.Where(item => item.Code.Contains(search) ||
                item.NameEnglish.Contains(search) || item.NameArabic.Contains(search));
        }

        var services = await servicesQuery.Include(item => item.Category)
            .OrderBy(item => item.DisplayOrder).ThenBy(item => item.Code)
            .Take(query.Limit).ToListAsync(cancellationToken);
        var serviceIds = services.Select(item => item.Id).ToArray();
        var serviceOverrides = await ReadWhenEnabledAsync(serviceIds.Length != 0,
            _dbContext.BranchServicePriceOverrides.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.BranchId == runtime.BranchId &&
                           serviceIds.Contains(item.ServiceId) && item.IsActive && item.DeletedAtUtc == null &&
                           item.EffectiveFrom <= runtime.TodayLocalDate &&
                           (item.EffectiveTo == null || item.EffectiveTo >= runtime.TodayLocalDate))
            .OrderByDescending(item => item.EffectiveFrom).ThenByDescending(item => item.CreatedAtUtc),
            cancellationToken);
        var servicePrices = serviceOverrides.GroupBy(item => item.ServiceId)
            .ToDictionary(group => group.Key, group => group.First().Price);

        var productRows = await ReadWhenEnabledAsync(enabledModules.Contains("PRODUCTS"), (
            from product in productsQuery
            join setting in _dbContext.BranchProductSettings.AsNoTracking()
                on new { ProductId = product.Id, scope.SalonId, BranchId = runtime.BranchId }
                equals new { setting.ProductId, setting.SalonId, setting.BranchId }
            where setting.IsActive && setting.DeletedAtUtc == null && setting.IsAvailableForSale
            join balance in _dbContext.BranchStockBalances.AsNoTracking()
                on new { ProductId = product.Id, scope.SalonId, BranchId = runtime.BranchId }
                equals new { balance.ProductId, balance.SalonId, balance.BranchId } into balances
            from balance in balances.DefaultIfEmpty()
            orderby product.DisplayOrder, product.Code
            select new
            {
                Product = product,
                Price = setting.OverridePrice ?? product.RetailPrice,
                Available = balance == null ? 0 : balance.QuantityOnHand - balance.QuantityReserved
            }).Take(query.Limit), cancellationToken);

        var membershipRows = await ReadWhenEnabledAsync(enabledModules.Contains("MEMBERSHIP"), (
            from plan in membershipsQuery
            join available in _dbContext.BranchMembershipPlans.AsNoTracking()
                on new { PlanId = plan.Id, scope.SalonId, BranchId = runtime.BranchId }
                equals new { PlanId = available.MembershipPlanId, available.SalonId, available.BranchId }
            where available.IsActive && available.DeletedAtUtc == null
            orderby plan.DisplayOrder, plan.Code
            select new { Plan = plan, Price = available.OverridePrice ?? plan.Price })
            .Take(query.Limit), cancellationToken);

        var packageRows = await ReadWhenEnabledAsync(enabledModules.Contains("PACKAGES"), (
            from package in packagesQuery
            join available in _dbContext.BranchServicePackages.AsNoTracking()
                on new { PackageId = package.Id, scope.SalonId, BranchId = runtime.BranchId }
                equals new { PackageId = available.ServicePackageId, available.SalonId, available.BranchId }
            where available.IsActive && available.DeletedAtUtc == null &&
                  (available.AvailableFrom == null || available.AvailableFrom <= runtime.TodayLocalDate) &&
                  (available.AvailableTo == null || available.AvailableTo >= runtime.TodayLocalDate)
            orderby package.DisplayOrder, package.Code
            select new { Package = package, Price = available.OverridePrice ?? package.Price, IncludedServiceCount = package.Items.Count(item => item.IsActive && item.DeletedAtUtc == null) })
            .Take(query.Limit), cancellationToken);

        return services.Select(item => new PosCatalogItemResult(
                item.Id, InvoiceLineTypes.Service, item.Code, item.NameEnglish, item.NameArabic,
                "SERVICE", servicePrices.GetValueOrDefault(item.Id, item.Price), 0, false,
                item.DurationMinutes, null, null, null, item.ImageUrl,
                item.ServiceCategoryId, item.Category.NameEnglish, item.Category.NameArabic,
                item.Category.DisplayOrder))
            .Concat(productRows.Select(item => new PosCatalogItemResult(
                item.Product.Id, InvoiceLineTypes.Product, item.Product.Code,
                item.Product.NameEnglish, item.Product.NameArabic, item.Product.UnitOfMeasure,
                item.Price, item.Available, item.Product.TrackStock, null, null, null, null,
                item.Product.PrimaryImageUrl)))
            .Concat(membershipRows.Select(item => new PosCatalogItemResult(
                item.Plan.Id, InvoiceLineTypes.Membership, item.Plan.Code,
                item.Plan.NameEnglish, item.Plan.NameArabic, "MEMBERSHIP", item.Price, 0, false,
                null, item.Plan.ValidityDays, item.Plan.DiscountPercentage, null, item.Plan.ArtworkUrl)))
            .Concat(packageRows.Select(item => new PosCatalogItemResult(
                item.Package.Id, InvoiceLineTypes.Package, item.Package.Code,
                item.Package.NameEnglish, item.Package.NameArabic, "PACKAGE", item.Price, 0, false,
                null, item.Package.ValidityDays, null, item.IncludedServiceCount, item.Package.BannerImageUrl)))
            .OrderBy(item => item.Type)
            .ThenBy(item => item.Code)
            .Take(query.Limit)
            .ToArray();
    }

    // A disabled module (or an empty service result) needs no database round trip.
    private static Task<List<T>> ReadWhenEnabledAsync<T>(
        bool enabled, IQueryable<T> query, CancellationToken cancellationToken) =>
        enabled ? query.ToListAsync(cancellationToken) : Task.FromResult(new List<T>());

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
