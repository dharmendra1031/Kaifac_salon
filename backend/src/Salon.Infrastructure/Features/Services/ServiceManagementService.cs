using System.Data;
using System.Text.Json;
using Salon.Application.Abstractions;
using Salon.Application.Features.Services;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Services;

public sealed class ServiceManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IServiceManagementService
{
    private const int MaximumSearchLength = 100;

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<IReadOnlyCollection<ServiceCategoryResult>> GetCategoriesAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();

        return await _dbContext.ServiceCategories
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                (includeInactive || item.IsActive))
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .Select(item => new ServiceCategoryResult(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.DisplayOrder,
                item.IsActive,
                item.VersionNumber))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceCategoryResult> CreateCategoryAsync(
        CreateServiceCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        ServiceManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        EnsureServiceMasterPermission(await GetBranchAccessAsync(scope, cancellationToken));
        var code = await GenerateNextCategoryCodeAsync(scope.SalonId, cancellationToken);
        var nameEnglish = NormalizeRequired(command.NameEnglish);
        var nameArabic = NormalizeRequired(command.NameArabic);

        if (await CategoryCodeExistsAsync(scope.SalonId, code, excludedId: null, cancellationToken))
        {
            throw new ServiceManagementConflictException(
                $"A service category with code '{code}' already exists.");
        }
        if (await _dbContext.ServiceCategories.AnyAsync(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                item.NameEnglish == nameEnglish, cancellationToken))
        {
            throw new ServiceManagementConflictException(
                $"A service category with English name '{nameEnglish}' already exists.");
        }
        if (await _dbContext.ServiceCategories.AnyAsync(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                item.NameArabic == nameArabic, cancellationToken))
        {
            throw new ServiceManagementConflictException(
                $"A service category with Arabic name '{nameArabic}' already exists.");
        }

        var category = new ServiceCategory
        {
            SalonId = scope.SalonId,
            Code = code,
            NameEnglish = nameEnglish,
            NameArabic = nameArabic,
            DisplayOrder = command.DisplayOrder,
            CreatedByUserId = scope.UserId
        };

        _dbContext.ServiceCategories.Add(category);
        await SaveCreatedEntityWithAuditAsync(
            $"A service category with code '{code}' already exists.",
            () => AddAudit(
                scope,
                "SERVICE_CATEGORY_CREATED",
                nameof(ServiceCategory),
                category.Id,
                new
                {
                    category.Code,
                    category.NameEnglish,
                    category.NameArabic,
                    category.DisplayOrder
                }),
            cancellationToken);
        return MapCategory(category);
    }


    private async Task<string> GenerateNextCategoryCodeAsync(
    long salonId,
    CancellationToken cancellationToken)
    {
        var codes =
            await _dbContext.ServiceCategories
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == salonId &&
                    item.DeletedAtUtc == null)
                .Select(item => item.Code)
                .ToArrayAsync(cancellationToken);

        var next = codes
            .Select(code =>
                int.TryParse(code, out var value)
                    ? value
                    : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        return next.ToString();
    }
    public async Task<ServiceCategoryResult> UpdateCategoryAsync(
        UpdateServiceCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        ServiceManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        EnsureServiceMasterPermission(await GetBranchAccessAsync(scope, cancellationToken));
        var category = await GetCategoryEntityAsync(scope.SalonId, command.Id, cancellationToken);
        EnsureVersion(category.VersionNumber, command.VersionNumber);

        var code = NormalizeCode(command.Code);
        var nameEnglish = NormalizeRequired(command.NameEnglish);
        var nameArabic = NormalizeRequired(command.NameArabic);
        if (await CategoryCodeExistsAsync(scope.SalonId, code, category.Id, cancellationToken))
        {
            throw new ServiceManagementConflictException(
                $"A service category with code '{code}' already exists.");
        }

        if (await _dbContext.ServiceCategories.AsNoTracking().AnyAsync(
     item =>
         item.SalonId == scope.SalonId &&
         item.Id != category.Id &&
         item.DeletedAtUtc == null &&
         item.NameEnglish == nameEnglish,
     cancellationToken))
        {
            throw new ServiceManagementConflictException(
                $"A service category with English name '{nameEnglish}' already exists.");
        }

        if (await _dbContext.ServiceCategories.AsNoTracking().AnyAsync(
            item =>
                item.SalonId == scope.SalonId &&
                item.Id != category.Id &&
                item.DeletedAtUtc == null &&
                item.NameArabic == nameArabic,
            cancellationToken))
        {
            throw new ServiceManagementConflictException(
                $"A service category with Arabic name '{nameArabic}' already exists.");
        }
        var before = new
        {
            category.Code,
            category.NameEnglish,
            category.NameArabic,
            category.DisplayOrder
        };

        SetOriginalVersion(category, command.VersionNumber);
        category.Code = code;
        category.NameEnglish = nameEnglish;
        category.NameArabic = nameArabic;
        category.DisplayOrder = command.DisplayOrder;
        category.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "SERVICE_CATEGORY_UPDATED",
            nameof(ServiceCategory),
            category.Id,
            new
            {
                Before = before,
                After = new
                {
                    category.Code,
                    category.NameEnglish,
                    category.NameArabic,
                    category.DisplayOrder
                }
            });

        await SaveWithWriteHandlingAsync(
            $"A service category with code '{code}' already exists.",
            cancellationToken);
        return MapCategory(category);
    }

    public async Task<ServiceCategoryResult> ChangeCategoryStatusAsync(
        ChangeServiceCategoryStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ServiceManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        EnsureServiceMasterPermission(await GetBranchAccessAsync(scope, cancellationToken));
        var category = await GetCategoryEntityAsync(scope.SalonId, command.Id, cancellationToken);
        EnsureVersion(category.VersionNumber, command.VersionNumber);

        if (category.IsActive == command.IsActive)
        {
            return MapCategory(category);
        }

        if (!command.IsActive && await _dbContext.Services
                .AsNoTracking()
                .AnyAsync(item =>
                    item.SalonId == scope.SalonId &&
                    item.ServiceCategoryId == category.Id &&
                    item.IsActive &&
                    item.DeletedAtUtc == null,
                    cancellationToken))
        {
            throw new ServiceManagementConflictException(
                "Deactivate the active services in this category before deactivating the category.");
        }

        SetOriginalVersion(category, command.VersionNumber);
        var previousStatus = category.IsActive;
        category.IsActive = command.IsActive;
        category.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "SERVICE_CATEGORY_STATUS_CHANGED",
            nameof(ServiceCategory),
            category.Id,
            new { PreviousIsActive = previousStatus, category.IsActive });

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return MapCategory(category);
    }
    private async Task<string> GenerateNextServiceCodeAsync(
    long salonId,
    ServiceCategory category,
    CancellationToken cancellationToken)
    {
        var prefix = $"{category.Code}-";

        var codes = await _dbContext.Services
            .AsNoTracking()
            .Where(item =>
                item.SalonId == salonId &&
                item.ServiceCategoryId == category.Id &&
                item.DeletedAtUtc == null &&
                item.Code.StartsWith(prefix))
            .Select(item => item.Code)
            .ToArrayAsync(cancellationToken);

        var highestNumber = codes
            .Select(code =>
            {
                var part = code.Substring(prefix.Length);

                return int.TryParse(part, out var number)
                    ? number
                    : 0;
            })
            .DefaultIfEmpty(0)
            .Max();

        return $"{category.Code}-{highestNumber + 1}";
    }
    private async Task<IReadOnlyCollection<ServiceBranchOptionResult>> GetServiceBranchesAsync(
        long salonId,
        IReadOnlySet<long> readableBranchIds,
        IReadOnlySet<long> manageableBranchIds,
        CancellationToken cancellationToken)
    {
        var branches = await _dbContext.Branches.AsNoTracking()
            .Where(item =>
                item.SalonId == salonId &&
                readableBranchIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .ThenBy(item => item.Code)
            .Select(item => new { item.Id, item.Code, item.Name })
            .ToArrayAsync(cancellationToken);

        return branches.Select(item => new ServiceBranchOptionResult(
            item.Id, item.Code, item.Name, manageableBranchIds.Contains(item.Id))).ToArray();
    }

    public async Task<ServiceListResult> GetServicesAsync(
         long? branchId,
        long? categoryId,
        bool includeInactive,
        string? search,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is not (10 or 20 or 50 or 100))
            throw new ServiceManagementValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["page"] = ["Select a valid page and a page size of 10, 20, 50 or 100."]
                });

        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var normalizedSearch = NormalizeOptional(search);
        ValidateSearch(normalizedSearch);
        if (
            branchId.HasValue &&
            !access.ReadableBranchIds.Contains(branchId.Value))
        {
            throw new ServiceManagementNotFoundException(
                "Branch was not found.");
        }

        var effectiveBranchId = branchId;
        if (!effectiveBranchId.HasValue && !access.CanViewAllBranches)
        {
            effectiveBranchId = scope.BranchId;
        }

        var query = _dbContext.Services
            .AsNoTracking()
            .AsSplitQuery()
            .Include(item => item.Category)
            .Include(item => item.BranchAvailability.Where(availability =>
                availability.IsActive && availability.DeletedAtUtc == null))
            .Include(item => item.BranchPriceOverrides.Where(price =>
                price.IsActive && price.DeletedAtUtc == null))
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                item.Category.DeletedAtUtc == null &&
                (includeInactive || (item.IsActive && item.Category.IsActive)));

        if (effectiveBranchId is long requestedBranchId)
        {
            query = query.Where(item =>
                item.BranchAvailability.Any(
                    availability =>
                        availability.BranchId ==
                            requestedBranchId &&
                        availability.IsActive &&
                        availability.DeletedAtUtc ==
                            null));
        }
        else
        {
            query = query.Where(item =>
                item.BranchAvailability.Any(
                    availability =>
                        access.ReadableBranchIds.Contains(
                            availability.BranchId) &&
                        availability.IsActive &&
                        availability.DeletedAtUtc ==
                            null));
        }

        if (categoryId is long requestedCategoryId)
        {
            query = query.Where(item => item.ServiceCategoryId == requestedCategoryId);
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

        var totalCount = await query.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        var entities = await query
            .OrderBy(item => item.Category.DisplayOrder)
            .ThenBy(item => item.Category.NameEnglish)
            .ThenBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ThenBy(item => item.Id)
            .Skip((int)Math.Min(offset, int.MaxValue))
            .Take(offset > int.MaxValue ? 0 : pageSize)
            .ToListAsync(cancellationToken);

        var branchDates = await GetBranchDatesAsync(scope.SalonId, access.ReadableBranchIds, cancellationToken);
        var items = entities
            .Select(item => MapService(item, access.ReadableBranchIds, branchDates))
            .ToArray();
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        var branches = await GetServiceBranchesAsync(
            scope.SalonId,
            access.ReadableBranchIds,
            access.ManageableBranchIds,
            cancellationToken);

        return new ServiceListResult(
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            branches,
            access.CanViewAllBranches,
            access.CanManageServiceMaster,
            items,
            page,
            pageSize,
            totalCount);
    }

    public async Task<SalonServiceResult> GetServiceAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var service = await _dbContext.Services
            .AsNoTracking()
            .AsSplitQuery()
            .Include(item => item.Category)
            .Include(item => item.BranchAvailability.Where(availability =>
                availability.IsActive && availability.DeletedAtUtc == null))
            .Include(item => item.BranchPriceOverrides.Where(price =>
                price.IsActive && price.DeletedAtUtc == null))
            .SingleOrDefaultAsync(item =>
                item.Id == id &&
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                item.Category.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new ServiceManagementNotFoundException("Service was not found.");

        if (!service.BranchAvailability.Any(item => access.ReadableBranchIds.Contains(item.BranchId)))
            throw new ServiceManagementNotFoundException("Service was not found.");
        var branchDates = await GetBranchDatesAsync(scope.SalonId, access.ReadableBranchIds, cancellationToken);
        return MapService(service, access.ReadableBranchIds, branchDates);
    }

    public async Task<SalonServiceResult> CreateServiceAsync(
        CreateSalonServiceCommand command,
        CancellationToken cancellationToken = default)
    {
        ServiceManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        EnsureServiceMasterPermission(access);
        await ValidatePricePrecisionAsync(scope.SalonId, command.Price, cancellationToken);
        var category = await GetActiveCategoryAsync(scope.SalonId, command.CategoryId, cancellationToken);
        var branchIds = await ValidateServiceBranchesAsync(scope.SalonId, command.BranchIds, cancellationToken);
        EnsureManageableServiceBranches(access, branchIds);
        await ValidateBranchPricesAsync(scope.SalonId, command.BranchPrices, cancellationToken);
        //var code = NormalizeCode(command.Code);
        var code = await GenerateNextServiceCodeAsync(
    scope.SalonId,
    category,
    cancellationToken);
        var nameEnglish = NormalizeRequired(command.NameEnglish);
        var nameArabic = NormalizeRequired(command.NameArabic);
        if (await ServiceCodeExistsAsync(
            scope.SalonId,
            category.Id,
            code,
            excludedId: null,
            cancellationToken))
        {
            throw new ServiceManagementConflictException(
                $"A service with code '{code}' already exists.");
        }
        await EnsureServiceNamesAvailableAsync(
            scope.SalonId, category.Id, null, branchIds, nameEnglish, nameArabic, cancellationToken);

        var service = new SalonService
        {
            SalonId = scope.SalonId,
            ServiceCategoryId = category.Id,
            Category = category,
            Code = code,
            NameEnglish = nameEnglish,
            NameArabic = nameArabic,
            ImageUrl = NormalizeOptional(command.ImageUrl),
            DescriptionEnglish = NormalizeOptional(command.DescriptionEnglish),
            DescriptionArabic = NormalizeOptional(command.DescriptionArabic),
            DurationMinutes = command.DurationMinutes,
            Price = command.Price,
            DisplayOrder = command.DisplayOrder,
            CreatedByUserId = scope.UserId
        };
        SynchronizeServiceBranches(service, branchIds, scope.UserId);
        if (command.BranchPrices is not null)
        {
            var dates = await GetBranchDatesAsync(scope.SalonId, branchIds, cancellationToken);
            ApplyBranchPrices(service, command.BranchPrices, dates, scope.UserId);
        }
        _dbContext.Services.Add(service);
        await SaveCreatedEntityWithAuditAsync(
            $"A service with code '{code}' already exists.",
            () => AddAudit(
                scope,
                "SERVICE_CREATED",
                nameof(SalonService),
                service.Id,
                new
                {
                    service.Code,
                    service.ServiceCategoryId,
                    service.NameEnglish,
                    service.NameArabic,
                    service.DurationMinutes,
                    service.Price,
                    service.DisplayOrder,
                    BranchIds = branchIds,
                    BranchPrices = command.BranchPrices
                }),
            cancellationToken,
            () => EnsureSalonServiceNameAvailableAsync(
                scope.SalonId, category.Id, null, nameEnglish, nameArabic, cancellationToken));
        var createdDates = await GetBranchDatesAsync(scope.SalonId, branchIds, cancellationToken);
        return MapService(service, null, createdDates);
    }

    public async Task<SalonServiceResult> UpdateServiceAsync(
        UpdateSalonServiceCommand command,
        CancellationToken cancellationToken = default)
    {
        ServiceManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        EnsureServiceMasterPermission(access);
        await ValidatePricePrecisionAsync(scope.SalonId, command.Price, cancellationToken);
        var service = await GetServiceEntityAsync(
            scope.SalonId, command.Id, cancellationToken, includeInactiveBranches: true);
        EnsureManageableServiceBranches(access, service.BranchAvailability
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.BranchId));
        EnsureVersion(service.VersionNumber, command.VersionNumber);
        var category = await GetActiveCategoryAsync(scope.SalonId, command.CategoryId, cancellationToken);
        var branchIds = await ValidateServiceBranchesAsync(scope.SalonId, command.BranchIds, cancellationToken);
        EnsureManageableServiceBranches(access, branchIds);
        var currentBranchIds = service.BranchAvailability
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .OrderBy(id => id)
            .ToArray();
        var removedBranchIds = currentBranchIds.Except(branchIds).ToArray();
        await ValidateBranchPricesAsync(scope.SalonId, command.BranchPrices, cancellationToken);
        // Historical report filters use these codes to match legacy service IDs.
        var preservesLegacyCode = System.Text.RegularExpressions.Regex.IsMatch(
            service.Code, @"\ABS[1-9][0-9]*-S[1-9][0-9]*\z");
        var code = service.Code;
        if (!preservesLegacyCode)
        {
            code = service.ServiceCategoryId != category.Id
                ? await GenerateNextServiceCodeAsync(scope.SalonId, category, cancellationToken)
                : NormalizeCode(command.Code);
        }
        var nameEnglish = NormalizeRequired(command.NameEnglish);
        var nameArabic = NormalizeRequired(command.NameArabic);

        if (await ServiceCodeExistsAsync(
            scope.SalonId,
            category.Id,
            code,
            service.Id,
            cancellationToken))
        {
            throw new ServiceManagementConflictException(
                $"A service with code '{code}' already exists.");
        }
        await EnsureServiceNamesAvailableAsync(
            scope.SalonId, category.Id, service.Id, branchIds, nameEnglish, nameArabic, cancellationToken);
        // Grandfather unchanged legacy names only when the category is unchanged.
        // Different categories may have the same service name.
        var namesChanged = service.ServiceCategoryId != category.Id ||
            !string.Equals(nameEnglish, service.NameEnglish, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(nameArabic, service.NameArabic, StringComparison.OrdinalIgnoreCase);

        var beforeBranchIds = service.BranchAvailability
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .OrderBy(id => id)
            .ToArray();
        var before = new
        {
            service.Code,
            service.ServiceCategoryId,
            service.NameEnglish,
            service.NameArabic,
            service.DescriptionEnglish,
            service.DescriptionArabic,
            service.DurationMinutes,
            service.Price,
            service.DisplayOrder,
            BranchIds = beforeBranchIds
        };

        SetOriginalVersion(service, command.VersionNumber);
        _dbContext.Entry(service).Property(item => item.UpdatedAtUtc).IsModified = true;
        service.ServiceCategoryId = category.Id;
        service.Category = category;
        service.Code = code;
        service.NameEnglish = nameEnglish;
        service.NameArabic = nameArabic;
        service.ImageUrl = NormalizeOptional(command.ImageUrl);
        service.DescriptionEnglish = NormalizeOptional(command.DescriptionEnglish);
        service.DescriptionArabic = NormalizeOptional(command.DescriptionArabic);
        service.DurationMinutes = command.DurationMinutes;
        service.Price = command.Price;
        service.DisplayOrder = command.DisplayOrder;
        service.UpdatedByUserId = scope.UserId;
        SynchronizeServiceBranches(service, branchIds, scope.UserId);
        if (command.BranchPrices is not null)
        {
            var dates = await GetBranchDatesAsync(scope.SalonId,
                branchIds.Concat(currentBranchIds), cancellationToken);
            ApplyBranchPrices(service, command.BranchPrices, dates, scope.UserId);
        }

        AddAudit(
            scope,
            "SERVICE_UPDATED",
            nameof(SalonService),
            service.Id,
            new
            {
                Before = before,
                After = new
                {
                    service.Code,
                    service.ServiceCategoryId,
                    service.NameEnglish,
                    service.NameArabic,
                    service.DescriptionEnglish,
                    service.DescriptionArabic,
                    service.DurationMinutes,
                    service.Price,
                    service.DisplayOrder,
                    BranchIds = branchIds,
                    BranchPrices = command.BranchPrices
                }
            });

        // Repeat name and branch-collision checks in the write transaction.
        // This closes the cross-branch race between two concurrent master edits.
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, cancellationToken);
                await EnsureNoScheduledAppointmentsOnRemovedBranchesAsync(
                    scope.SalonId, service.Id, removedBranchIds, cancellationToken);
                await EnsureServiceNamesAvailableAsync(
                    scope.SalonId, category.Id, service.Id, branchIds, nameEnglish, nameArabic, cancellationToken);
                if (namesChanged)
                    await EnsureSalonServiceNameAvailableAsync(
                        scope.SalonId, category.Id, service.Id, nameEnglish, nameArabic, cancellationToken);
                await SaveWithWriteHandlingAsync(
                    $"A service with code '{code}' already exists.", cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            });
        }
        catch
        {
            // Failed saves must not leave a modified tracked master that a later save can persist.
            _dbContext.ChangeTracker.Clear();
            throw;
        }
        var updatedDates = await GetBranchDatesAsync(scope.SalonId, branchIds, cancellationToken);
        return MapService(service, null, updatedDates);
    }

    public async Task<SalonServiceResult> UpdateCurrentBranchPriceAsync(
        UpdateCurrentBranchServicePriceCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.VersionNumber < 1)
            throw new ServiceManagementValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["versionNumber"] = ["A valid record version is required."]
                });

        var scope = GetScope();
        if (scope.BranchId is not long branchId)
            throw new ServiceManagementNotFoundException("Current branch was not found.");

        var access = await GetBranchAccessAsync(scope, cancellationToken);
        if (!access.ReadableBranchIds.Contains(branchId) ||
            !access.ManageableBranchIds.Contains(branchId))
            throw new ServiceManagementNotFoundException("Branch was not found or cannot be managed.");

        if (command.Price is decimal price)
        {
            if (price is < 0 or > 999999999999999m || decimal.Round(price, 4) != price)
                throw new ServiceManagementValidationException(
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["price"] = ["Enter a valid custom branch price."]
                    });

            await ValidatePricePrecisionAsync(scope.SalonId, price, cancellationToken);
        }

        var service = await GetServiceEntityAsync(scope.SalonId, command.ServiceId, cancellationToken);
        if (!service.IsActive || !service.Category.IsActive ||
            !service.BranchAvailability.Any(item =>
                item.BranchId == branchId && item.IsActive && item.DeletedAtUtc == null))
            throw new ServiceManagementNotFoundException("Service is not active in your branch.");

        EnsureVersion(service.VersionNumber, command.VersionNumber);
        var dates = await GetBranchDatesAsync(scope.SalonId, [branchId], cancellationToken);
        var today = dates[branchId];
        var previous = service.BranchPriceOverrides
            .Where(item => item.BranchId == branchId && item.IsActive &&
                item.DeletedAtUtc == null && item.EffectiveFrom <= today &&
                (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= today))
            .Select(item => (decimal?)item.Price)
            .FirstOrDefault();

        IReadOnlyCollection<ServiceBranchPrice> requested = command.Price is decimal customPrice
            ? [new ServiceBranchPrice(branchId, customPrice)]
            : [];
        ApplyBranchPrices(service, requested, dates, scope.UserId);

        SetOriginalVersion(service, command.VersionNumber);
        _dbContext.Entry(service).Property(item => item.UpdatedAtUtc).IsModified = true;
        service.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "BRANCH_SERVICE_PRICE_UPDATED",
            nameof(SalonService),
            service.Id,
            new { BranchId = branchId, PreviousPrice = previous, RequestedPrice = command.Price });

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return MapService(service, access.ReadableBranchIds, dates);
    }

    public async Task<SalonServiceResult> ChangeServiceStatusAsync(
        ChangeSalonServiceStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ServiceManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        EnsureServiceMasterPermission(access);
        var service = await GetServiceEntityAsync(scope.SalonId, command.Id, cancellationToken);
        EnsureManageableServiceBranches(access, service.BranchAvailability
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.BranchId));
        EnsureVersion(service.VersionNumber, command.VersionNumber);

        if (service.IsActive == command.IsActive)
        {
            var existingDates = await GetBranchDatesAsync(scope.SalonId,
                service.BranchAvailability.Select(item => item.BranchId), cancellationToken);
            return MapService(service, null, existingDates);
        }

        if (command.IsActive && !service.Category.IsActive)
        {
            throw new ServiceManagementConflictException(
                "Activate the service category before activating this service.");
        }

        if (command.IsActive && !service.BranchAvailability.Any(item =>
                item.IsActive && item.DeletedAtUtc == null))
        {
            throw new ServiceManagementConflictException(
                "Assign at least one active branch before activating this service.");
        }

        SetOriginalVersion(service, command.VersionNumber);
        var previousStatus = service.IsActive;
        service.IsActive = command.IsActive;
        service.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "SERVICE_STATUS_CHANGED",
            nameof(SalonService),
            service.Id,
            new { PreviousIsActive = previousStatus, service.IsActive });

        if (command.IsActive)
        {
            // A retired duplicate must not be reactivated after catalog consolidation.
            // Protect the active-name check from concurrent new service creation.
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            try
            {
                await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable, cancellationToken);
                    await EnsureSalonServiceNameAvailableAsync(
                        scope.SalonId, service.ServiceCategoryId, service.Id, service.NameEnglish, service.NameArabic,
                        cancellationToken);
                    await SaveWithConcurrencyHandlingAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                });
            }
            catch
            {
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        }
        else
        {
            await SaveWithConcurrencyHandlingAsync(cancellationToken);
        }
        var statusDates = await GetBranchDatesAsync(scope.SalonId,
            service.BranchAvailability.Select(item => item.BranchId), cancellationToken);
        return MapService(service, null, statusDates);
    }

    private async Task<BranchAccess> GetBranchAccessAsync(
        CurrentScope scope,
        CancellationToken cancellationToken)
    {
        var activeBranchIds = await _dbContext.Branches.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .Select(item => item.Id)
            .ToArrayAsync(cancellationToken);

        var userBranchIds = await _dbContext.UserBranchAccess.AsNoTracking()
            .Where(item =>
                item.UserId == scope.UserId &&
                item.IsActive &&
                item.Branch.SalonId == scope.SalonId &&
                item.Branch.IsActive &&
                item.Branch.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        var permissionRows = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking() on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking() on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId &&
                  assignment.SalonId == scope.SalonId &&
                  assignment.IsActive &&
                  role.SalonId == scope.SalonId &&
                  role.IsActive &&
                  role.DeletedAtUtc == null &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null &&
                  (permission.Code == ServicePermissionCodes.View ||
                   permission.Code == ServicePermissionCodes.Manage)
            select new ScopedPermission(
                assignment.ScopeType,
                assignment.ScopeId,
                permission.Code))
            .ToListAsync(cancellationToken);

        var hasSalonView = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == ServicePermissionCodes.View);

        var hasSalonManage = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == ServicePermissionCodes.Manage);

        var branchViewIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == ServicePermissionCodes.View)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var branchManageIds = permissionRows
            .Where(item => item.ScopeType == "BRANCH" &&
                item.PermissionCode == ServicePermissionCodes.Manage)
            .Select(item => item.ScopeId)
            .ToHashSet();

        var userBranchSet = userBranchIds.ToHashSet();

        if (hasSalonView && (hasSalonManage || branchManageIds.Count == 0))
        {
            return new BranchAccess(
                activeBranchIds.ToHashSet(),
                activeBranchIds.Where(id => hasSalonManage ||
                    (userBranchSet.Contains(id) && branchManageIds.Contains(id))).ToHashSet(),
                true,
                hasSalonManage);
        }

        var currentBranchId = scope.BranchId;
        var canReadCurrentBranch =
            currentBranchId.HasValue &&
            activeBranchIds.Contains(currentBranchId.Value) &&
            userBranchSet.Contains(currentBranchId.Value) &&
            (hasSalonView || branchViewIds.Contains(currentBranchId.Value));

        var readableBranchIds = canReadCurrentBranch
            ? new HashSet<long> { currentBranchId!.Value }
            : new HashSet<long>();

        if (readableBranchIds.Count == 0)
        {
            throw new ServiceManagementNotFoundException(
                "No readable service branch access is available.");
        }

        return new BranchAccess(
            readableBranchIds,
            readableBranchIds.Where(id => hasSalonManage || branchManageIds.Contains(id)).ToHashSet(),
            false,
            false);
    }

    private CurrentScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new ServiceManagementAuthenticationException();
        }

        return new CurrentScope(userId, salonId, _currentUserContext.BranchId);
    }

    private async Task<ServiceCategory> GetCategoryEntityAsync(
        long salonId,
        long categoryId,
        CancellationToken cancellationToken) =>
        await _dbContext.ServiceCategories
            .SingleOrDefaultAsync(item =>
                item.Id == categoryId &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null,
                cancellationToken)
        ?? throw new ServiceManagementNotFoundException("Service category was not found.");

    private async Task<ServiceCategory> GetActiveCategoryAsync(
        long salonId,
        long categoryId,
        CancellationToken cancellationToken) =>
        await _dbContext.ServiceCategories
            .SingleOrDefaultAsync(item =>
                item.Id == categoryId &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null,
                cancellationToken)
        ?? throw new ServiceManagementConflictException(
            "Select an active service category.");

    private async Task<SalonService> GetServiceEntityAsync(
        long salonId,
        long serviceId,
        CancellationToken cancellationToken,
        bool includeInactiveBranches = false) =>
        await _dbContext.Services
            .AsSplitQuery()
            .Include(item => item.Category)
            .Include(item => item.BranchAvailability.Where(availability =>
                availability.DeletedAtUtc == null && (includeInactiveBranches || availability.IsActive)))
            .Include(item => item.BranchPriceOverrides.Where(price =>
                price.DeletedAtUtc == null))
            .SingleOrDefaultAsync(item =>
                item.Id == serviceId &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null &&
                item.Category.DeletedAtUtc == null,
                cancellationToken)
        ?? throw new ServiceManagementNotFoundException("Service was not found.");

    private async Task<long[]> ValidateServiceBranchesAsync(
        long salonId,
        IReadOnlyCollection<long> branchIds,
        CancellationToken cancellationToken)
    {
        var requestedIds = branchIds.Distinct().OrderBy(id => id).ToArray();
        var validIds = await _dbContext.Branches.AsNoTracking()
            .Where(item =>
                item.SalonId == salonId &&
                requestedIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .Select(item => item.Id)
            .OrderBy(id => id)
            .ToArrayAsync(cancellationToken);

        if (!requestedIds.SequenceEqual(validIds))
        {
            throw new ServiceManagementValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["branchIds"] = ["Select only active branches from this salon."]
                });
        }

        return validIds;
    }

    private static void EnsureServiceMasterPermission(BranchAccess access)
    {
        if (!access.CanManageServiceMaster)
            throw new ServiceManagementNotFoundException("Service master changes require salon-level permission.");
    }

    private static void EnsureManageableServiceBranches(
        BranchAccess access,
        IEnumerable<long> branchIds)
    {
        if (branchIds.Any(id => !access.ManageableBranchIds.Contains(id)))
            throw new ServiceManagementNotFoundException("Branch was not found or cannot be managed.");
    }

    private async Task EnsureNoScheduledAppointmentsOnRemovedBranchesAsync(
        long salonId,
        long serviceId,
        IReadOnlyCollection<long> removedBranchIds,
        CancellationToken cancellationToken)
    {
        if (removedBranchIds.Count == 0) return;

        var now = DateTime.UtcNow;
        var hasBookings = await _dbContext.AppointmentServices.AsNoTracking()
            .AnyAsync(line =>
                line.SalonId == salonId &&
                line.ServiceId == serviceId &&
                line.DeletedAtUtc == null &&
                line.Status != AppointmentServiceStatuses.Cancelled &&
                line.Status != AppointmentServiceStatuses.Completed &&
                line.Appointment.SalonId == salonId &&
                removedBranchIds.Contains(line.Appointment.BranchId) &&
                line.Appointment.DeletedAtUtc == null &&
                line.Appointment.EndAtUtc >= now &&
                (line.Appointment.Status == AppointmentStatuses.Booked ||
                 line.Appointment.Status == AppointmentStatuses.Confirmed ||
                 line.Appointment.Status == AppointmentStatuses.CheckedIn ||
                 line.Appointment.Status == AppointmentStatuses.InService),
                cancellationToken);

        if (hasBookings)
            throw new ServiceManagementConflictException(
                "This service has an upcoming or in-progress appointment in a removed branch. " +
                "Complete, cancel or reschedule those appointments before removing the branch.");
    }

    private void SynchronizeServiceBranches(
        SalonService service,
        IReadOnlyCollection<long> branchIds,
        long userId)
    {
        var requested = branchIds.ToHashSet();
        var current = service.BranchAvailability
            .Where(item => item.DeletedAtUtc == null)
            .ToArray();

        foreach (var assignment in current)
        {
            if (requested.Contains(assignment.BranchId))
            {
                if (!assignment.IsActive)
                {
                    assignment.IsActive = true;
                    assignment.UpdatedByUserId = userId;
                }
            }
            else if (assignment.IsActive)
            {
                _dbContext.Remove(assignment);
            }
        }

        var existingIds = current.Select(item => item.BranchId).ToHashSet();
        foreach (var branchId in requested.Where(id => !existingIds.Contains(id)))
        {
            service.BranchAvailability.Add(new BranchServiceAvailability
            {
                SalonId = service.SalonId,
                BranchId = branchId,
                ServiceId = service.Id,
                CreatedByUserId = userId
            });
        }
    }

    private async Task ValidateBranchPricesAsync(
        long salonId,
        IReadOnlyCollection<ServiceBranchPrice>? prices,
        CancellationToken cancellationToken)
    {
        if (prices is null) return;

        foreach (var price in prices)
        {
            if (price.Price is < 0 or > 999999999999999m || decimal.Round(price.Price, 4) != price.Price)
            {
                throw new ServiceManagementValidationException(new Dictionary<string, string[]>
                {
                    ["branchPrices"] = ["Enter a valid custom branch price."]
                });
            }
            await ValidatePricePrecisionAsync(salonId, price.Price, cancellationToken, "branchPrices");
        }
    }

    private async Task<IReadOnlyDictionary<long, DateOnly>> GetBranchDatesAsync(
        long salonId,
        IEnumerable<long> branchIds,
        CancellationToken cancellationToken)
    {
        var ids = branchIds.Distinct().ToArray();
        var branches = await _dbContext.Branches.AsNoTracking()
            .Where(item => item.SalonId == salonId && ids.Contains(item.Id))
            .Select(item => new
            {
                item.Id,
                item.TimeZoneId,
                OverrideTimeZoneId = item.Settings.TimeZoneId
            })
            .ToArrayAsync(cancellationToken);

        var now = DateTime.UtcNow;
        return branches.ToDictionary(item => item.Id, item =>
        {
            var zoneId = string.IsNullOrWhiteSpace(item.OverrideTimeZoneId)
                ? item.TimeZoneId
                : item.OverrideTimeZoneId;
            var zone = ResolveBranchTimeZone(zoneId);
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, zone));
        });
    }

    private static TimeZoneInfo ResolveBranchTimeZone(string zoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            var alternative = OperatingSystem.IsWindows()
                ? TimeZoneInfo.TryConvertIanaIdToWindowsId(zoneId, out var windowsId) ? windowsId : null
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(zoneId, out var ianaId) ? ianaId : null;
            if (alternative is not null)
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(alternative); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            throw new ServiceManagementConflictException("Branch timezone is not configured correctly.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new ServiceManagementConflictException("Branch timezone is not configured correctly.");
        }
    }

    internal static void ApplyBranchPrices(
        SalonService service,
        IReadOnlyCollection<ServiceBranchPrice> prices,
        IReadOnlyDictionary<long, DateOnly> branchDates,
        long userId)
    {
        var customByBranch = prices.ToDictionary(item => item.BranchId, item => item.Price);
        foreach (var (branchId, today) in branchDates)
        {
            var rules = service.BranchPriceOverrides
                .Where(item => item.BranchId == branchId && item.DeletedAtUtc == null)
                .ToArray();
            var currentRules = rules.Where(item => item.IsActive &&
                item.EffectiveFrom <= today &&
                (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= today)).ToArray();
            if (currentRules.Length > 1)
            {
                throw new ServiceManagementConflictException(
                    "Overlapping branch prices exist. Ask an administrator to correct the existing price data before saving.");
            }
            var current = currentRules.SingleOrDefault();
            var wantsCustom = customByBranch.TryGetValue(branchId, out var requestedPrice);
            if (wantsCustom && current?.Price == requestedPrice) continue;
            if (!wantsCustom && current is null) continue;

            if (current is not null)
            {
                if (current.EffectiveFrom == today)
                {
                    if (wantsCustom)
                    {
                        current.Price = requestedPrice;
                        current.UpdatedByUserId = userId;
                        continue;
                    }
                    current.IsActive = false;
                }
                else
                {
                    current.EffectiveTo = today.AddDays(-1);
                }
                current.UpdatedByUserId = userId;
            }

            if (!wantsCustom) continue;
            var nextRule = rules.Where(item => item.IsActive && item.EffectiveFrom > today)
                .OrderBy(item => item.EffectiveFrom).FirstOrDefault();
            var sameDay = rules.FirstOrDefault(item => item.EffectiveFrom == today);
            if (sameDay is not null)
            {
                sameDay.IsActive = true;
                sameDay.Price = requestedPrice;
                sameDay.EffectiveTo = nextRule?.EffectiveFrom.AddDays(-1);
                sameDay.UpdatedByUserId = userId;
                continue;
            }
            service.BranchPriceOverrides.Add(new BranchServicePriceOverride
            {
                SalonId = service.SalonId,
                BranchId = branchId,
                Price = requestedPrice,
                EffectiveFrom = today,
                EffectiveTo = nextRule?.EffectiveFrom.AddDays(-1),
                CreatedByUserId = userId
            });
        }
    }

    private Task<bool> CategoryCodeExistsAsync(
        long salonId,
        string code,
        long? excludedId,
        CancellationToken cancellationToken) =>
        _dbContext.ServiceCategories.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId &&
            item.Code == code &&
            item.DeletedAtUtc == null &&
            (!excludedId.HasValue || item.Id != excludedId.Value),
            cancellationToken);

    private async Task EnsureServiceNamesAvailableAsync(
        long salonId,
        long categoryId,
        long? excludedId,
        IReadOnlyCollection<long> branchIds,
        string nameEnglish,
        string nameArabic,
        CancellationToken cancellationToken)
    {
        var conflict = await _dbContext.Services.AsNoTracking()
            .Where(service => service.SalonId == salonId && service.ServiceCategoryId == categoryId && service.Id != excludedId &&
                service.IsActive && service.DeletedAtUtc == null &&
                (service.NameEnglish == nameEnglish || service.NameArabic == nameArabic))
            .SelectMany(service => service.BranchAvailability
                .Where(assignment => assignment.SalonId == salonId &&
                    assignment.IsActive && assignment.DeletedAtUtc == null &&
                    branchIds.Contains(assignment.BranchId)),
                (service, assignment) => new
                {
                    BranchName = assignment.Branch.Name,
                    BranchCode = assignment.Branch.Code,
                    ServiceCode = service.Code,
                    ServiceName = service.NameEnglish
                })
            .OrderBy(item => item.BranchCode)
            .ThenBy(item => item.ServiceCode)
            .FirstOrDefaultAsync(cancellationToken);

        if (conflict is not null)
        {
            throw new ServiceManagementConflictException(
                $"A matching English or Arabic service name is already assigned to {conflict.BranchName} " +
                $"({conflict.BranchCode}): {conflict.ServiceName} ({conflict.ServiceCode}). Edit that service or choose another branch.");
        }
    }

    private async Task EnsureSalonServiceNameAvailableAsync(
        long salonId,
        long categoryId,
        long? excludedId,
        string nameEnglish,
        string nameArabic,
        CancellationToken cancellationToken)
    {
        var existing = await _dbContext.Services.AsNoTracking()
            .Where(service => service.SalonId == salonId &&
                service.ServiceCategoryId == categoryId &&
                (!excludedId.HasValue || service.Id != excludedId.Value) &&
                service.IsActive && service.DeletedAtUtc == null &&
                (service.NameEnglish == nameEnglish || service.NameArabic == nameArabic))
            .OrderBy(service => service.Id)
            .Select(service => new { service.Id, service.Code, service.NameEnglish })
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null)
        {
            throw new ServiceManagementConflictException(
                $"Service '{existing.NameEnglish}' (ID {existing.Id}, code {existing.Code}) " +
                "already exists in this category. Edit the existing service and assign the required branches instead of creating a duplicate.");
        }
    }

    private Task<bool> ServiceCodeExistsAsync(
        long salonId,
        long categoryId,
        string code,
        long? excludedId,
        CancellationToken cancellationToken) =>
        _dbContext.Services.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId &&
            item.ServiceCategoryId == categoryId &&
            item.Code == code &&
            item.DeletedAtUtc == null &&
            (!excludedId.HasValue || item.Id != excludedId.Value),
            cancellationToken);

    private async Task<CurrencySettings> GetCurrencySettingsAsync(
        long salonId,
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
            ?? throw new ServiceManagementConflictException(
                "Salon currency settings are not configured.");

        if (settings.DecimalDigits is < 0 or > 4)
        {
            throw new ServiceManagementConflictException(
                "Salon currency decimal digits must be configured between 0 and 4.");
        }

        return settings;
    }

    private async Task ValidatePricePrecisionAsync(
        long salonId,
        decimal price,
        CancellationToken cancellationToken,
        string field = "price")
    {
        var currency = await GetCurrencySettingsAsync(salonId, cancellationToken);
        if (decimal.Round(price, currency.DecimalDigits) == price)
        {
            return;
        }

        throw new ServiceManagementValidationException(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [field] =
                [
                    $"Price can contain a maximum of {currency.DecimalDigits} decimal place" +
                    $"{(currency.DecimalDigits == 1 ? string.Empty : "s")} for {currency.CurrencyCode}."
                ]
            });
    }

    private static void ValidateSearch(string? search)
    {
        if (search is null || search.Length <= MaximumSearchLength)
        {
            return;
        }

        throw new ServiceManagementValidationException(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["search"] = [$"Search cannot exceed {MaximumSearchLength} characters."]
            });
    }

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private static void EnsureVersion(long currentVersion, long requestedVersion)
    {
        if (currentVersion != requestedVersion)
        {
            throw new ServiceManagementConcurrencyException();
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
            throw new ServiceManagementConcurrencyException();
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
            throw new ServiceManagementConcurrencyException();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new ServiceManagementConflictException(duplicateMessage);
        }
    }

    private async Task SaveCreatedEntityWithAuditAsync(
        string duplicateMessage,
        Action addAudit,
        CancellationToken cancellationToken,
        Func<Task>? validateBeforeSave = null)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            // A serializable name lookup and insert must share one transaction:
            // two concurrent requests must never create a new cross-branch duplicate.
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                validateBeforeSave is null ? IsolationLevel.ReadCommitted : IsolationLevel.Serializable,
                cancellationToken);
            try
            {
                if (validateBeforeSave is not null)
                    await validateBeforeSave();
                await SaveWithWriteHandlingAsync(duplicateMessage, cancellationToken);
                addAudit();
                await SaveWithWriteHandlingAsync(duplicateMessage, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                try { await transaction.RollbackAsync(CancellationToken.None); } catch { }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private void AddAudit(
        CurrentScope scope,
        string action,
        string entityName,
        long entityId,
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

    private static ServiceCategoryResult MapCategory(ServiceCategory category) =>
        new(
            category.Id,
            category.Code,
            category.NameEnglish,
            category.NameArabic,
            category.DisplayOrder,
            category.IsActive,
            category.VersionNumber);

    private static SalonServiceResult MapService(
        SalonService service,
        IReadOnlySet<long>? readableBranchIds = null,
        IReadOnlyDictionary<long, DateOnly>? branchDates = null) =>
        new(
            service.Id,
            service.ServiceCategoryId,
            service.Category.NameEnglish,
            service.Category.NameArabic,
            service.Code,
            service.NameEnglish,
            service.NameArabic,
            service.ImageUrl,
            service.DescriptionEnglish,
            service.DescriptionArabic,
            service.DurationMinutes,
            service.Price,
            service.DisplayOrder,
            service.BranchAvailability
                .Where(item =>
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    (readableBranchIds == null || readableBranchIds.Contains(item.BranchId)))
                .Select(item => item.BranchId)
                .OrderBy(id => id)
                .ToArray(),
            service.IsActive,
            service.VersionNumber,
            service.BranchPriceOverrides
                .Where(item =>
                    item.IsActive && item.DeletedAtUtc == null &&
                    (readableBranchIds == null || readableBranchIds.Contains(item.BranchId)) &&
                    branchDates != null && branchDates.TryGetValue(item.BranchId, out var today) &&
                    item.EffectiveFrom <= today &&
                    (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= today))
                .GroupBy(item => item.BranchId)
                .Select(group => group.OrderByDescending(item => item.EffectiveFrom).First())
                .Select(item => new ServiceBranchPrice(item.BranchId, item.Price))
                .ToArray(),
            service.BranchPriceOverrides
                .Where(item =>
                    item.IsActive && item.DeletedAtUtc == null &&
                    (readableBranchIds == null || readableBranchIds.Contains(item.BranchId)) &&
                    branchDates != null && branchDates.TryGetValue(item.BranchId, out var today) &&
                    item.EffectiveFrom > today)
                .Select(item => item.BranchId)
                .Distinct()
                .ToArray());

    private static string NormalizeCode(string value) =>
        value.Trim().ToUpperInvariant();

    private static string NormalizeRequired(string value) => value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record ScopedPermission(
        string ScopeType,
        long ScopeId,
        string PermissionCode);

    private sealed record BranchAccess(
        IReadOnlySet<long> ReadableBranchIds,
        IReadOnlySet<long> ManageableBranchIds,
        bool CanViewAllBranches,
        bool CanManageServiceMaster);

    private sealed record CurrentScope(long UserId, long SalonId, long? BranchId);

    private sealed record CurrencySettings(
        string CurrencyCode,
        string CurrencySymbol,
        int DecimalDigits);
}
