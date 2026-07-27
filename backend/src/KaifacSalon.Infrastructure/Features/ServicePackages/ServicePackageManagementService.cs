using System.Text.Json;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.ServicePackages;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.ServicePackages;

public sealed class ServicePackageManagementService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IServicePackageManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<ServicePackageOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);

        var services = await _dbContext.Services
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                item.Category.DeletedAtUtc == null)
            .OrderBy(item => item.Category.DisplayOrder)
            .ThenBy(item => item.Category.NameEnglish)
            .ThenBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .Select(item => new PackageServiceOptionResult(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.Price,
                item.IsActive,
                item.Category.IsActive))
            .ToListAsync(cancellationToken);

        var branchQuery = _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null);

        if (scope.BranchId is Guid restrictedBranchId)
        {
            branchQuery = branchQuery.Where(item => item.Id == restrictedBranchId);
        }

        var branches = await branchQuery
            .OrderBy(item => item.Name)
            .Select(item => new PackageBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                item.IsActive))
            .ToListAsync(cancellationToken);

        return new ServicePackageOptionsResult(
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            today,
            services,
            branches);
    }

    public async Task<ServicePackageListResult> GetPackagesAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        ServicePackageValidators.ValidateSearchAndThrow(search);
        var scope = GetScope();
        ValidateBranchScope(scope, branchId);
        var normalizedSearch = NormalizeOptional(search);

        var query = PackageQuery(asTracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                (includeInactive || item.IsActive));

        if (branchId is Guid requestedBranchId)
        {
            query = query.Where(item => item.BranchAvailability.Any(branch =>
                branch.BranchId == requestedBranchId &&
                branch.DeletedAtUtc == null &&
                (includeInactive || branch.IsActive)));
        }

        if (normalizedSearch is not null)
        {
            query = query.Where(item =>
                item.Code.Contains(normalizedSearch) ||
                item.NameEnglish.Contains(normalizedSearch) ||
                item.NameArabic.Contains(normalizedSearch) ||
                (item.DescriptionEnglish != null && item.DescriptionEnglish.Contains(normalizedSearch)) ||
                (item.DescriptionArabic != null && item.DescriptionArabic.Contains(normalizedSearch)));
        }

        var packages = await query
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);

        return new ServicePackageListResult(
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            packages.Select(item => MapPackage(item, today)).ToArray());
    }

    public async Task<ServicePackageResult> GetPackageAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var package = await GetPackageEntityAsync(
            scope.SalonId,
            id,
            asTracking: false,
            cancellationToken);
        EnsurePackageBranchesWithinScope(scope, package);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        return MapPackage(package, today);
    }

    public async Task<ServicePackageResult> CreatePackageAsync(
        CreateServicePackageCommand command,
        CancellationToken cancellationToken = default)
    {
        ServicePackageValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await ValidatePricePrecisionAsync(scope.SalonId, command.Price, "price", cancellationToken);
        await ValidateBranchPackagePricesAsync(scope.SalonId, command.Branches, cancellationToken);

        var code = NormalizeCode(command.Code);
        if (await PackageCodeExistsAsync(scope.SalonId, code, excludedId: null, cancellationToken))
        {
            throw new ServicePackageConflictException(
                $"A service package with code '{code}' already exists.");
        }

        var services = await LoadPackageServicesAsync(
            scope.SalonId,
            command.Items,
            cancellationToken);
        var branches = await LoadPackageBranchesAsync(
            scope,
            command.Branches,
            cancellationToken);

        var package = new ServicePackage
        {
            SalonId = scope.SalonId,
            Code = code,
            NameEnglish = NormalizeRequired(command.NameEnglish),
            NameArabic = NormalizeRequired(command.NameArabic),
            BannerImageUrl = NormalizeOptional(command.BannerImageUrl),
            DescriptionEnglish = NormalizeOptional(command.DescriptionEnglish),
            DescriptionArabic = NormalizeOptional(command.DescriptionArabic),
            Price = command.Price,
            ValidityDays = command.ValidityDays,
            DisplayOrder = command.DisplayOrder,
            CreatedByUserId = scope.UserId
        };

        foreach (var item in command.Items)
        {
            package.Items.Add(new ServicePackageItem
            {
                SalonId = scope.SalonId,
                ServicePackageId = package.Id,
                ServiceId = item.ServiceId,
                Service = services[item.ServiceId],
                AllowedQuantity = item.AllowedQuantity,
                ValidityDaysOverride = item.ValidityDaysOverride,
                DisplayOrder = item.DisplayOrder,
                CreatedByUserId = scope.UserId
            });
        }

        foreach (var branchInput in command.Branches)
        {
            package.BranchAvailability.Add(new BranchServicePackage
            {
                SalonId = scope.SalonId,
                BranchId = branchInput.BranchId,
                Branch = branches[branchInput.BranchId],
                ServicePackageId = package.Id,
                OverridePrice = branchInput.OverridePrice,
                AvailableFrom = branchInput.AvailableFrom,
                AvailableTo = branchInput.AvailableTo,
                IsActive = branchInput.IsActive,
                CreatedByUserId = scope.UserId
            });
        }

        _dbContext.ServicePackages.Add(package);
        AddAudit(
            scope,
            "SERVICE_PACKAGE_CREATED",
            nameof(ServicePackage),
            package.Id,
            new
            {
                package.Code,
                package.NameEnglish,
                package.Price,
                package.ValidityDays,
                ServiceCount = package.Items.Count,
                BranchCount = package.BranchAvailability.Count
            });

        await SaveWithWriteHandlingAsync(
            $"A service package with code '{code}' or duplicate package relation already exists.",
            cancellationToken);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        return MapPackage(package, today);
    }

    public async Task<ServicePackageResult> UpdatePackageAsync(
        UpdateServicePackageCommand command,
        CancellationToken cancellationToken = default)
    {
        ServicePackageValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await ValidatePricePrecisionAsync(scope.SalonId, command.Price, "price", cancellationToken);
        await ValidateBranchPackagePricesAsync(scope.SalonId, command.Branches, cancellationToken);

        var package = await GetPackageEntityAsync(
            scope.SalonId,
            command.Id,
            asTracking: true,
            cancellationToken);
        EnsurePackageBranchesWithinScope(scope, package);
        EnsureVersion(package.VersionNumber, command.VersionNumber);

        var code = NormalizeCode(command.Code);
        if (await PackageCodeExistsAsync(scope.SalonId, code, package.Id, cancellationToken))
        {
            throw new ServicePackageConflictException(
                $"A service package with code '{code}' already exists.");
        }

        var services = await LoadPackageServicesAsync(
            scope.SalonId,
            command.Items,
            cancellationToken);
        var branches = await LoadPackageBranchesAsync(
            scope,
            command.Branches,
            cancellationToken);

        SetOriginalVersion(package, command.VersionNumber);
        package.Code = code;
        package.NameEnglish = NormalizeRequired(command.NameEnglish);
        package.NameArabic = NormalizeRequired(command.NameArabic);
        package.BannerImageUrl = NormalizeOptional(command.BannerImageUrl);
        package.DescriptionEnglish = NormalizeOptional(command.DescriptionEnglish);
        package.DescriptionArabic = NormalizeOptional(command.DescriptionArabic);
        package.Price = command.Price;
        package.ValidityDays = command.ValidityDays;
        package.DisplayOrder = command.DisplayOrder;
        package.UpdatedByUserId = scope.UserId;
        Touch(package);

        SynchronizePackageItems(package, command.Items, services, scope.UserId);
        SynchronizePackageBranches(package, command.Branches, branches, scope.UserId);

        AddAudit(
            scope,
            "SERVICE_PACKAGE_UPDATED",
            nameof(ServicePackage),
            package.Id,
            new
            {
                package.Code,
                package.NameEnglish,
                package.Price,
                package.ValidityDays,
                ServiceCount = command.Items.Count,
                BranchCount = command.Branches.Count
            });

        await SaveWithWriteHandlingAsync(
            $"A service package with code '{code}' or duplicate package relation already exists.",
            cancellationToken);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        return MapPackage(package, today);
    }

    public async Task<ServicePackageResult> ChangePackageStatusAsync(
        ChangeServicePackageStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ServicePackageValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var package = await GetPackageEntityAsync(
            scope.SalonId,
            command.Id,
            asTracking: true,
            cancellationToken);
        EnsurePackageBranchesWithinScope(scope, package);
        EnsureVersion(package.VersionNumber, command.VersionNumber);

        if (package.IsActive == command.IsActive)
        {
            var unchangedToday = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
            return MapPackage(package, unchangedToday);
        }

        if (command.IsActive)
        {
            ValidatePackageCanActivate(package);
        }

        SetOriginalVersion(package, command.VersionNumber);
        var previousStatus = package.IsActive;
        package.IsActive = command.IsActive;
        package.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "SERVICE_PACKAGE_STATUS_CHANGED",
            nameof(ServicePackage),
            package.Id,
            new { PreviousIsActive = previousStatus, package.IsActive });

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        return MapPackage(package, today);
    }

    public async Task<BranchServicePriceOverrideListResult> GetBranchPriceOverridesAsync(
        Guid? branchId,
        Guid? serviceId,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        ValidateBranchScope(scope, branchId);

        var query = _dbContext.BranchServicePriceOverrides
            .AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Service)
            .ThenInclude(item => item.Category)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                (includeInactive || item.IsActive));

        if (scope.BranchId is Guid restrictedBranchId)
        {
            query = query.Where(item => item.BranchId == restrictedBranchId);
        }
        else if (branchId is Guid requestedBranchId)
        {
            query = query.Where(item => item.BranchId == requestedBranchId);
        }

        if (serviceId is Guid requestedServiceId)
        {
            query = query.Where(item => item.ServiceId == requestedServiceId);
        }

        var items = await query
            .OrderBy(item => item.Branch.Name)
            .ThenBy(item => item.Service.NameEnglish)
            .ThenByDescending(item => item.EffectiveFrom)
            .ToListAsync(cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);

        return new BranchServicePriceOverrideListResult(
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            items.Select(MapBranchPriceOverride).ToArray());
    }

    public async Task<BranchServicePriceOverrideResult> CreateBranchPriceOverrideAsync(
        CreateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default)
    {
        ServicePackageValidators.ValidateAndThrow(command);
        var scope = GetScope();
        ValidateBranchScope(scope, command.BranchId);
        await ValidatePricePrecisionAsync(scope.SalonId, command.Price, "price", cancellationToken);
        var branch = await GetActiveBranchAsync(scope.SalonId, command.BranchId, cancellationToken);
        var service = await GetActiveServiceAsync(scope.SalonId, command.ServiceId, cancellationToken);

        if (await HasOverlappingBranchPriceAsync(
                scope.SalonId,
                command.BranchId,
                command.ServiceId,
                command.EffectiveFrom,
                command.EffectiveTo,
                excludedId: null,
                cancellationToken))
        {
            throw new ServicePackageConflictException(
                "This service already has an active branch price in the selected date range.");
        }

        var priceOverride = new BranchServicePriceOverride
        {
            SalonId = scope.SalonId,
            BranchId = branch.Id,
            Branch = branch,
            ServiceId = service.Id,
            Service = service,
            Price = command.Price,
            EffectiveFrom = command.EffectiveFrom,
            EffectiveTo = command.EffectiveTo,
            CreatedByUserId = scope.UserId
        };

        _dbContext.BranchServicePriceOverrides.Add(priceOverride);
        AddAudit(
            scope,
            "BRANCH_SERVICE_PRICE_CREATED",
            nameof(BranchServicePriceOverride),
            priceOverride.Id,
            new
            {
                priceOverride.BranchId,
                priceOverride.ServiceId,
                priceOverride.Price,
                priceOverride.EffectiveFrom,
                priceOverride.EffectiveTo
            });

        await SaveWithWriteHandlingAsync(
            "A branch service price with the same start date already exists.",
            cancellationToken);
        return MapBranchPriceOverride(priceOverride);
    }

    public async Task<BranchServicePriceOverrideResult> UpdateBranchPriceOverrideAsync(
        UpdateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default)
    {
        ServicePackageValidators.ValidateAndThrow(command);
        var scope = GetScope();
        ValidateBranchScope(scope, command.BranchId);
        await ValidatePricePrecisionAsync(scope.SalonId, command.Price, "price", cancellationToken);

        var priceOverride = await GetBranchPriceOverrideEntityAsync(
            scope.SalonId,
            command.Id,
            cancellationToken);
        ValidateBranchScope(scope, priceOverride.BranchId);
        EnsureVersion(priceOverride.VersionNumber, command.VersionNumber);
        var branch = await GetActiveBranchAsync(scope.SalonId, command.BranchId, cancellationToken);
        var service = await GetActiveServiceAsync(scope.SalonId, command.ServiceId, cancellationToken);

        if (priceOverride.IsActive && await HasOverlappingBranchPriceAsync(
                scope.SalonId,
                command.BranchId,
                command.ServiceId,
                command.EffectiveFrom,
                command.EffectiveTo,
                priceOverride.Id,
                cancellationToken))
        {
            throw new ServicePackageConflictException(
                "This service already has an active branch price in the selected date range.");
        }

        SetOriginalVersion(priceOverride, command.VersionNumber);
        priceOverride.BranchId = branch.Id;
        priceOverride.Branch = branch;
        priceOverride.ServiceId = service.Id;
        priceOverride.Service = service;
        priceOverride.Price = command.Price;
        priceOverride.EffectiveFrom = command.EffectiveFrom;
        priceOverride.EffectiveTo = command.EffectiveTo;
        priceOverride.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "BRANCH_SERVICE_PRICE_UPDATED",
            nameof(BranchServicePriceOverride),
            priceOverride.Id,
            new
            {
                priceOverride.BranchId,
                priceOverride.ServiceId,
                priceOverride.Price,
                priceOverride.EffectiveFrom,
                priceOverride.EffectiveTo
            });

        await SaveWithWriteHandlingAsync(
            "A branch service price with the same start date already exists.",
            cancellationToken);
        return MapBranchPriceOverride(priceOverride);
    }

    public async Task<BranchServicePriceOverrideResult> ChangeBranchPriceOverrideStatusAsync(
        ChangeBranchServicePriceOverrideStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ServicePackageValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var priceOverride = await GetBranchPriceOverrideEntityAsync(
            scope.SalonId,
            command.Id,
            cancellationToken);
        ValidateBranchScope(scope, priceOverride.BranchId);
        EnsureVersion(priceOverride.VersionNumber, command.VersionNumber);

        if (priceOverride.IsActive == command.IsActive)
        {
            return MapBranchPriceOverride(priceOverride);
        }

        if (command.IsActive)
        {
            if (!priceOverride.Branch.IsActive ||
                !priceOverride.Service.IsActive ||
                !priceOverride.Service.Category.IsActive)
            {
                throw new ServicePackageConflictException(
                    "Activate the branch, service and service category before activating this price.");
            }

            if (await HasOverlappingBranchPriceAsync(
                    scope.SalonId,
                    priceOverride.BranchId,
                    priceOverride.ServiceId,
                    priceOverride.EffectiveFrom,
                    priceOverride.EffectiveTo,
                    priceOverride.Id,
                    cancellationToken))
            {
                throw new ServicePackageConflictException(
                    "This service already has an active branch price in the selected date range.");
            }
        }

        SetOriginalVersion(priceOverride, command.VersionNumber);
        var previousStatus = priceOverride.IsActive;
        priceOverride.IsActive = command.IsActive;
        priceOverride.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "BRANCH_SERVICE_PRICE_STATUS_CHANGED",
            nameof(BranchServicePriceOverride),
            priceOverride.Id,
            new { PreviousIsActive = previousStatus, priceOverride.IsActive });

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return MapBranchPriceOverride(priceOverride);
    }

    private IQueryable<ServicePackage> PackageQuery(bool asTracking)
    {
        IQueryable<ServicePackage> query = _dbContext.ServicePackages
            .Include(item => item.Items)
                .ThenInclude(item => item.Service)
                    .ThenInclude(item => item.Category)
            .Include(item => item.BranchAvailability)
                .ThenInclude(item => item.Branch);

        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<ServicePackage> GetPackageEntityAsync(
        Guid salonId,
        Guid packageId,
        bool asTracking,
        CancellationToken cancellationToken) =>
        await PackageQuery(asTracking).SingleOrDefaultAsync(item =>
            item.Id == packageId &&
            item.SalonId == salonId &&
            item.DeletedAtUtc == null,
            cancellationToken)
        ?? throw new ServicePackageNotFoundException("Service package was not found.");

    private async Task<BranchServicePriceOverride> GetBranchPriceOverrideEntityAsync(
        Guid salonId,
        Guid id,
        CancellationToken cancellationToken) =>
        await _dbContext.BranchServicePriceOverrides
            .Include(item => item.Branch)
            .Include(item => item.Service)
                .ThenInclude(item => item.Category)
            .SingleOrDefaultAsync(item =>
                item.Id == id &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null,
                cancellationToken)
        ?? throw new ServicePackageNotFoundException("Branch service price was not found.");

    private async Task<IReadOnlyDictionary<Guid, SalonService>> LoadPackageServicesAsync(
        Guid salonId,
        IReadOnlyCollection<ServicePackageItemInput> items,
        CancellationToken cancellationToken)
    {
        var ids = items.Select(item => item.ServiceId).Distinct().ToArray();
        var services = await _dbContext.Services
            .Include(item => item.Category)
            .Where(item =>
                ids.Contains(item.Id) &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null &&
                item.Category.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);

        if (services.Count != ids.Length)
        {
            throw new ServicePackageConflictException(
                "One or more selected services do not belong to this salon.");
        }

        if (services.Any(item => !item.IsActive || !item.Category.IsActive))
        {
            throw new ServicePackageConflictException(
                "Only active services from active categories can be added to a package.");
        }

        return services.ToDictionary(item => item.Id);
    }

    private async Task<IReadOnlyDictionary<Guid, Branch>> LoadPackageBranchesAsync(
        CurrentScope scope,
        IReadOnlyCollection<ServicePackageBranchInput> branchInputs,
        CancellationToken cancellationToken)
    {
        var ids = branchInputs.Select(item => item.BranchId).Distinct().ToArray();
        if (scope.BranchId is Guid restrictedBranchId && ids.Any(id => id != restrictedBranchId))
        {
            throw new ServicePackageConflictException(
                "Your session can manage package availability for its current branch only.");
        }

        var branches = await _dbContext.Branches
            .Where(item =>
                ids.Contains(item.Id) &&
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);

        if (branches.Count != ids.Length)
        {
            throw new ServicePackageConflictException(
                "One or more selected branches do not belong to this salon.");
        }

        var byId = branches.ToDictionary(item => item.Id);
        if (branchInputs.Any(item => item.IsActive && !byId[item.BranchId].IsActive))
        {
            throw new ServicePackageConflictException(
                "An inactive branch cannot have active package availability.");
        }

        return byId;
    }

    private async Task<Branch> GetActiveBranchAsync(
        Guid salonId,
        Guid branchId,
        CancellationToken cancellationToken) =>
        await _dbContext.Branches.SingleOrDefaultAsync(item =>
            item.Id == branchId &&
            item.SalonId == salonId &&
            item.IsActive &&
            item.DeletedAtUtc == null,
            cancellationToken)
        ?? throw new ServicePackageConflictException("Select an active salon branch.");

    private async Task<SalonService> GetActiveServiceAsync(
        Guid salonId,
        Guid serviceId,
        CancellationToken cancellationToken) =>
        await _dbContext.Services
            .Include(item => item.Category)
            .SingleOrDefaultAsync(item =>
                item.Id == serviceId &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Category.IsActive &&
                item.Category.DeletedAtUtc == null,
                cancellationToken)
        ?? throw new ServicePackageConflictException(
            "Select an active service from an active category.");

    private Task<bool> PackageCodeExistsAsync(
        Guid salonId,
        string code,
        Guid? excludedId,
        CancellationToken cancellationToken) =>
        _dbContext.ServicePackages.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId &&
            item.Code == code &&
            item.DeletedAtUtc == null &&
            (!excludedId.HasValue || item.Id != excludedId.Value),
            cancellationToken);

    private Task<bool> HasOverlappingBranchPriceAsync(
        Guid salonId,
        Guid branchId,
        Guid serviceId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var requestedEnd = effectiveTo ?? DateOnly.MaxValue;
        return _dbContext.BranchServicePriceOverrides.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId &&
            item.BranchId == branchId &&
            item.ServiceId == serviceId &&
            item.IsActive &&
            item.DeletedAtUtc == null &&
            item.EffectiveFrom <= requestedEnd &&
            (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= effectiveFrom) &&
            (!excludedId.HasValue || item.Id != excludedId.Value),
            cancellationToken);
    }

    private void SynchronizePackageItems(
        ServicePackage package,
        IReadOnlyCollection<ServicePackageItemInput> inputs,
        IReadOnlyDictionary<Guid, SalonService> services,
        Guid userId)
    {
        var inputByServiceId = inputs.ToDictionary(item => item.ServiceId);
        var activeItems = package.Items
            .Where(item => item.DeletedAtUtc == null)
            .ToDictionary(item => item.ServiceId);
        var now = DateTime.UtcNow;

        foreach (var existing in activeItems.Values)
        {
            if (!inputByServiceId.TryGetValue(existing.ServiceId, out var input))
            {
                existing.IsActive = false;
                existing.DeletedAtUtc = now;
                existing.UpdatedByUserId = userId;
                continue;
            }

            existing.Service = services[input.ServiceId];
            existing.AllowedQuantity = input.AllowedQuantity;
            existing.ValidityDaysOverride = input.ValidityDaysOverride;
            existing.DisplayOrder = input.DisplayOrder;
            existing.IsActive = true;
            existing.UpdatedByUserId = userId;
        }

        foreach (var input in inputs.Where(item => !activeItems.ContainsKey(item.ServiceId)))
        {
            package.Items.Add(new ServicePackageItem
            {
                SalonId = package.SalonId,
                ServicePackageId = package.Id,
                ServiceId = input.ServiceId,
                Service = services[input.ServiceId],
                AllowedQuantity = input.AllowedQuantity,
                ValidityDaysOverride = input.ValidityDaysOverride,
                DisplayOrder = input.DisplayOrder,
                CreatedByUserId = userId
            });
        }
    }

    private void SynchronizePackageBranches(
        ServicePackage package,
        IReadOnlyCollection<ServicePackageBranchInput> inputs,
        IReadOnlyDictionary<Guid, Branch> branches,
        Guid userId)
    {
        var inputByBranchId = inputs.ToDictionary(item => item.BranchId);
        var currentBranches = package.BranchAvailability
            .Where(item => item.DeletedAtUtc == null)
            .ToDictionary(item => item.BranchId);
        var now = DateTime.UtcNow;

        foreach (var existing in currentBranches.Values)
        {
            if (!inputByBranchId.TryGetValue(existing.BranchId, out var input))
            {
                existing.IsActive = false;
                existing.DeletedAtUtc = now;
                existing.UpdatedByUserId = userId;
                continue;
            }

            existing.Branch = branches[input.BranchId];
            existing.OverridePrice = input.OverridePrice;
            existing.AvailableFrom = input.AvailableFrom;
            existing.AvailableTo = input.AvailableTo;
            existing.IsActive = input.IsActive;
            existing.UpdatedByUserId = userId;
        }

        foreach (var input in inputs.Where(item => !currentBranches.ContainsKey(item.BranchId)))
        {
            package.BranchAvailability.Add(new BranchServicePackage
            {
                SalonId = package.SalonId,
                ServicePackageId = package.Id,
                BranchId = input.BranchId,
                Branch = branches[input.BranchId],
                OverridePrice = input.OverridePrice,
                AvailableFrom = input.AvailableFrom,
                AvailableTo = input.AvailableTo,
                IsActive = input.IsActive,
                CreatedByUserId = userId
            });
        }
    }

    private static void ValidatePackageCanActivate(ServicePackage package)
    {
        var items = package.Items.Where(item => item.DeletedAtUtc == null && item.IsActive).ToArray();
        if (items.Length == 0)
        {
            throw new ServicePackageConflictException(
                "Add at least one active service before activating the package.");
        }

        if (items.Any(item => !item.Service.IsActive || !item.Service.Category.IsActive))
        {
            throw new ServicePackageConflictException(
                "Activate all package services and their categories before activating the package.");
        }

        var branches = package.BranchAvailability
            .Where(item => item.DeletedAtUtc == null && item.IsActive)
            .ToArray();
        if (branches.Length == 0 || branches.All(item => !item.Branch.IsActive))
        {
            throw new ServicePackageConflictException(
                "Add at least one active branch before activating the package.");
        }
    }

    private static ServicePackageResult MapPackage(ServicePackage package, DateOnly today)
    {
        var items = package.Items
            .Where(item => item.DeletedAtUtc == null)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Service.NameEnglish)
            .Select(item => new ServicePackageItemResult(
                item.Id,
                item.ServiceId,
                item.Service.Code,
                item.Service.NameEnglish,
                item.Service.NameArabic,
                item.Service.Price,
                item.AllowedQuantity,
                item.ValidityDaysOverride,
                item.DisplayOrder,
                item.IsActive,
                item.Service.IsActive && item.Service.Category.IsActive,
                item.VersionNumber))
            .ToArray();

        var branches = package.BranchAvailability
            .Where(item => item.DeletedAtUtc == null)
            .OrderBy(item => item.Branch.Name)
            .Select(item => new ServicePackageBranchResult(
                item.Id,
                item.BranchId,
                item.Branch.Code,
                item.Branch.Name,
                item.OverridePrice,
                item.AvailableFrom,
                item.AvailableTo,
                item.IsActive,
                item.Branch.IsActive,
                item.VersionNumber))
            .ToArray();

        var blockReason = GetOperationalBlockReason(package, items, branches, today);
        return new ServicePackageResult(
            package.Id,
            package.Code,
            package.NameEnglish,
            package.NameArabic,
            package.BannerImageUrl,
            package.DescriptionEnglish,
            package.DescriptionArabic,
            package.Price,
            package.ValidityDays,
            package.DisplayOrder,
            package.IsActive,
            blockReason is null,
            blockReason,
            package.VersionNumber,
            items,
            branches);
    }

    private static string? GetOperationalBlockReason(
        ServicePackage package,
        IReadOnlyCollection<ServicePackageItemResult> items,
        IReadOnlyCollection<ServicePackageBranchResult> branches,
        DateOnly today)
    {
        if (!package.IsActive)
        {
            return "Package is inactive.";
        }

        var activeItems = items.Where(item => item.IsActive).ToArray();
        if (activeItems.Length == 0)
        {
            return "Package has no active services.";
        }

        if (activeItems.Any(item => !item.IsServiceActive))
        {
            return "One or more package services are inactive.";
        }

        var availableBranches = branches.Where(item =>
            item.IsActive &&
            item.IsBranchActive &&
            (!item.AvailableFrom.HasValue || item.AvailableFrom.Value <= today) &&
            (!item.AvailableTo.HasValue || item.AvailableTo.Value >= today));

        return availableBranches.Any()
            ? null
            : "Package is not currently available in an active branch.";
    }

    private static BranchServicePriceOverrideResult MapBranchPriceOverride(
        BranchServicePriceOverride item) =>
        new(
            item.Id,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.ServiceId,
            item.Service.Code,
            item.Service.NameEnglish,
            item.Service.NameArabic,
            item.Service.Price,
            item.Price,
            item.EffectiveFrom,
            item.EffectiveTo,
            item.IsActive,
            item.VersionNumber);

    private async Task ValidateBranchPackagePricesAsync(
        Guid salonId,
        IReadOnlyCollection<ServicePackageBranchInput> branches,
        CancellationToken cancellationToken)
    {
        foreach (var branch in branches.Where(item => item.OverridePrice.HasValue))
        {
            await ValidatePricePrecisionAsync(
                salonId,
                branch.OverridePrice!.Value,
                "branches",
                cancellationToken);
        }
    }

    private async Task ValidatePricePrecisionAsync(
        Guid salonId,
        decimal price,
        string fieldName,
        CancellationToken cancellationToken)
    {
        var currency = await GetCurrencySettingsAsync(salonId, cancellationToken);
        if (decimal.Round(price, currency.DecimalDigits) == price)
        {
            return;
        }

        throw new ServicePackageValidationException(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [fieldName] =
                [
                    $"Price can contain a maximum of {currency.DecimalDigits} decimal place" +
                    $"{(currency.DecimalDigits == 1 ? string.Empty : "s")} for {currency.CurrencyCode}."
                ]
            });
    }

    private async Task<CurrencySettings> GetCurrencySettingsAsync(
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var settings = await _dbContext.SalonSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => new CurrencySettings(
                item.CurrencyCode,
                item.CurrencySymbol,
                item.CurrencyDecimalDigits))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ServicePackageConflictException(
                "Salon currency settings are not configured.");

        if (settings.DecimalDigits is < 0 or > 4)
        {
            throw new ServicePackageConflictException(
                "Salon currency decimal digits must be between 0 and 4.");
        }

        return settings;
    }

    private async Task<DateOnly> GetSalonTodayAsync(
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await _dbContext.SalonSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => item.TimeZoneId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ServicePackageConflictException(
                "Salon timezone is not configured.");

        var timeZone = ResolveTimeZone(timeZoneId);
        return DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone));
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            var convertedId = OperatingSystem.IsWindows()
                ? TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId)
                    ? windowsId
                    : null
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId)
                    ? ianaId
                    : null;

            if (convertedId is not null)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(convertedId);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            throw new ServicePackageConflictException(
                $"Salon timezone '{timeZoneId}' is not available on this server.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new ServicePackageConflictException(
                $"Salon timezone '{timeZoneId}' is invalid.");
        }
    }

    private CurrentScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new ServicePackageAuthenticationException();
        }

        return new CurrentScope(userId, salonId, _currentUserContext.BranchId);
    }

    private static void ValidateBranchScope(CurrentScope scope, Guid? requestedBranchId)
    {
        if (scope.BranchId is Guid restrictedBranchId &&
            requestedBranchId is Guid branchId &&
            branchId != restrictedBranchId)
        {
            throw new ServicePackageConflictException(
                "Your session cannot manage another branch.");
        }
    }

    private static void EnsurePackageBranchesWithinScope(
        CurrentScope scope,
        ServicePackage package)
    {
        if (scope.BranchId is not Guid restrictedBranchId)
        {
            return;
        }

        if (package.BranchAvailability.Any(item =>
                item.DeletedAtUtc == null &&
                item.BranchId != restrictedBranchId))
        {
            throw new ServicePackageConflictException(
                "This package contains branch settings outside your current branch session.");
        }
    }

    private void Touch(Entity entity) =>
        _dbContext.Entry(entity)
            .Property(item => item.UpdatedAtUtc)
            .IsModified = true;

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private static void EnsureVersion(long currentVersion, long requestedVersion)
    {
        if (currentVersion != requestedVersion)
        {
            throw new ServicePackageConcurrencyException();
        }
    }

    private async Task SaveWithConcurrencyHandlingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ServicePackageConcurrencyException();
        }
    }

    private async Task SaveWithWriteHandlingAsync(
        string duplicateMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ServicePackageConcurrencyException();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new ServicePackageConflictException(duplicateMessage);
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private void AddAudit(
        CurrentScope scope,
        string action,
        string entityName,
        Guid entityId,
        object metadata)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = scope.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata)
        });
    }

    private static string NormalizeCode(string value) =>
        value.Trim().ToUpperInvariant();

    private static string NormalizeRequired(string value) => value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record CurrentScope(Guid UserId, Guid SalonId, Guid? BranchId);

    private sealed record CurrencySettings(
        string CurrencyCode,
        string CurrencySymbol,
        int DecimalDigits);
}
