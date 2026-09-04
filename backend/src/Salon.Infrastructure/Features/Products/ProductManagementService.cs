using System.Data;
using System.Text.Json;
using Salon.Application.Abstractions;
using Salon.Application.Features.Products;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Products;

public sealed class ProductManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IProductManagementService
{
    private const int MaximumSearchLength = 100;
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<ProductOptionsResult> GetOptionsAsync(CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        var branches = await _dbContext.Branches.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.IsActive && item.DeletedAtUtc == null &&
                           access.ReadableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new ProductBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                access.ManageableBranchIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);
        return new ProductOptionsResult(
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            branches,
            access.CanManageMaster);
    }

    public async Task<IReadOnlyCollection<ProductSummaryResult>> GetProductsAsync(
        long? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateReadableBranch(access, branchId);
        var normalizedSearch = NormalizeOptional(search);
        ValidateSearch(normalizedSearch);

        var query = ProductQuery(asTracking: false)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null &&
                           (includeInactive || item.IsActive) &&
                           (access.CanManageMaster || item.BranchSettings.Any(setting =>
                               setting.DeletedAtUtc == null &&
                               setting.IsActive &&
                               access.ReadableBranchIds.Contains(setting.BranchId))));
        if (branchId.HasValue)
        {
            var requestedBranchId = branchId.Value;
            query = query.Where(item => item.BranchSettings.Any(setting =>
                setting.BranchId == requestedBranchId && setting.IsActive && setting.DeletedAtUtc == null));
        }
        if (normalizedSearch is not null)
        {
            query = query.Where(item =>
                item.Code.Contains(normalizedSearch) ||
                item.NameEnglish.Contains(normalizedSearch) ||
                item.NameArabic.Contains(normalizedSearch) ||
                (item.Brand != null && item.Brand.Contains(normalizedSearch)) ||
                item.Barcodes.Any(barcode => barcode.DeletedAtUtc == null && barcode.Barcode.Contains(normalizedSearch)));
        }

        var products = await query
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);
        return products.Select(item => MapSummary(item, access.ReadableBranchIds)).ToArray();
    }

    public async Task<ProductDetailsResult> GetProductAsync(long id, CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var product = await GetProductEntityAsync(scope.SalonId, id, asTracking: false, cancellationToken);
        EnsureReadableProduct(product, access);
        return MapDetails(product, access.ReadableBranchIds);
    }

    public Task<ProductDetailsResult> CreateProductAsync(
        CreateProductCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            ProductManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            RequireMasterManage(access);
            await ValidatePricePrecisionAsync(scope.SalonId, command.CostPrice, "costPrice", token);
            await ValidatePricePrecisionAsync(scope.SalonId, command.RetailPrice, "retailPrice", token);
            var code = NormalizeCode(command.Code);
            if (await ProductCodeExistsAsync(scope.SalonId, code, null, token))
                throw new ProductManagementConflictException($"A product with code '{code}' already exists.");

            var product = new Product
            {
                SalonId = scope.SalonId,
                Code = code,
                NameEnglish = NormalizeRequired(command.NameEnglish),
                NameArabic = NormalizeRequired(command.NameArabic),
                PrimaryImageUrl = NormalizeOptional(command.PrimaryImageUrl),
                GalleryImageUrlsJson = NormalizeOptional(command.GalleryImageUrlsJson),
                DescriptionEnglish = NormalizeOptional(command.DescriptionEnglish),
                DescriptionArabic = NormalizeOptional(command.DescriptionArabic),
                Brand = NormalizeOptional(command.Brand),
                UnitOfMeasure = NormalizeCode(command.UnitOfMeasure),
                CostPrice = command.CostPrice,
                RetailPrice = command.RetailPrice,
                DisplayOrder = command.DisplayOrder,
                TrackStock = command.TrackStock,
                CreatedByUserId = scope.UserId
            };
            _dbContext.Products.Add(product);
            await SaveWithWriteHandlingAsync($"A product with code '{code}' already exists.", token);

            AddAudit(scope, null, "PRODUCT_CREATED", nameof(Product), product.Id,
                new { product.Code, product.NameEnglish, product.RetailPrice, product.TrackStock });
            await SaveWithWriteHandlingAsync($"A product with code '{code}' already exists.", token);
            return await ReloadDetailsAsync(scope.SalonId, product.Id, access.ReadableBranchIds, token);
        }, cancellationToken);

    public Task<ProductDetailsResult> UpdateProductAsync(
        UpdateProductCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            ProductManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            RequireMasterManage(access);
            await ValidatePricePrecisionAsync(scope.SalonId, command.CostPrice, "costPrice", token);
            await ValidatePricePrecisionAsync(scope.SalonId, command.RetailPrice, "retailPrice", token);
            var product = await GetProductEntityAsync(scope.SalonId, command.Id, asTracking: true, token);
            EnsureVersion(product.VersionNumber, command.VersionNumber);
            var code = NormalizeCode(command.Code);
            if (await ProductCodeExistsAsync(scope.SalonId, code, product.Id, token))
                throw new ProductManagementConflictException($"A product with code '{code}' already exists.");
            SetOriginalVersion(product, command.VersionNumber);
            product.Code = code;
            product.NameEnglish = NormalizeRequired(command.NameEnglish);
            product.NameArabic = NormalizeRequired(command.NameArabic);
            product.PrimaryImageUrl = NormalizeOptional(command.PrimaryImageUrl);
            product.GalleryImageUrlsJson = NormalizeOptional(command.GalleryImageUrlsJson);
            product.DescriptionEnglish = NormalizeOptional(command.DescriptionEnglish);
            product.DescriptionArabic = NormalizeOptional(command.DescriptionArabic);
            product.Brand = NormalizeOptional(command.Brand);
            product.UnitOfMeasure = NormalizeCode(command.UnitOfMeasure);
            product.CostPrice = command.CostPrice;
            product.RetailPrice = command.RetailPrice;
            product.DisplayOrder = command.DisplayOrder;
            product.TrackStock = command.TrackStock;
            product.UpdatedByUserId = scope.UserId;
            AddAudit(scope, null, "PRODUCT_UPDATED", nameof(Product), product.Id,
                new { product.Code, product.NameEnglish, product.RetailPrice, product.TrackStock });
            await SaveWithWriteHandlingAsync($"A product with code '{code}' already exists.", token);
            return await ReloadDetailsAsync(scope.SalonId, product.Id, access.ReadableBranchIds, token);
        }, cancellationToken);

    public Task<ProductDetailsResult> ChangeProductStatusAsync(
        ChangeProductStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            ProductManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            RequireMasterManage(access);
            var product = await GetProductEntityAsync(scope.SalonId, command.Id, asTracking: true, token);
            EnsureVersion(product.VersionNumber, command.VersionNumber);
            SetOriginalVersion(product, command.VersionNumber);
            product.IsActive = command.IsActive;
            product.UpdatedByUserId = scope.UserId;
            AddAudit(scope, null, command.IsActive ? "PRODUCT_ACTIVATED" : "PRODUCT_DEACTIVATED", nameof(Product), product.Id,
                new { product.Code });
            await SaveWithConcurrencyHandlingAsync(token);
            return await ReloadDetailsAsync(scope.SalonId, product.Id, access.ReadableBranchIds, token);
        }, cancellationToken);

    public Task<ProductBarcodeResult> CreateBarcodeAsync(
        CreateProductBarcodeCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            ProductManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            RequireMasterManage(access);
            var product = await GetProductEntityAsync(scope.SalonId, command.ProductId, asTracking: true, token);
            var barcodeValue = NormalizeCode(command.Barcode);
            if (await BarcodeExistsAsync(scope.SalonId, barcodeValue, null, token))
                throw new ProductManagementConflictException($"Barcode '{barcodeValue}' is already assigned to another product.");
            if (command.IsPrimary) ClearPrimaryBarcodes(product, excludedId: null, scope.UserId);
            var barcode = new ProductBarcode
            {
                SalonId = scope.SalonId,
                ProductId = product.Id,
                Product = product,
                Barcode = barcodeValue,
                BarcodeType = NormalizeCode(command.BarcodeType),
                IsPrimary = command.IsPrimary,
                CreatedByUserId = scope.UserId
            };
            _dbContext.ProductBarcodes.Add(barcode);
            await SaveWithWriteHandlingAsync($"Barcode '{barcodeValue}' is already assigned to another product.", token);

            AddAudit(scope, null, "PRODUCT_BARCODE_CREATED", nameof(ProductBarcode), barcode.Id,
                new { barcode.ProductId, barcode.Barcode, barcode.BarcodeType, barcode.IsPrimary });
            await SaveWithWriteHandlingAsync($"Barcode '{barcodeValue}' is already assigned to another product.", token);
            return MapBarcode(barcode);
        }, cancellationToken);

    public Task<ProductBarcodeResult> UpdateBarcodeAsync(
        UpdateProductBarcodeCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            ProductManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            RequireMasterManage(access);
            var product = await GetProductEntityAsync(scope.SalonId, command.ProductId, asTracking: true, token);
            var barcode = product.Barcodes.SingleOrDefault(item => item.Id == command.Id && item.DeletedAtUtc == null)
                ?? throw new ProductManagementNotFoundException("Product barcode was not found.");
            EnsureVersion(barcode.VersionNumber, command.VersionNumber);
            var barcodeValue = NormalizeCode(command.Barcode);
            if (await BarcodeExistsAsync(scope.SalonId, barcodeValue, barcode.Id, token))
                throw new ProductManagementConflictException($"Barcode '{barcodeValue}' is already assigned to another product.");
            if (command.IsPrimary) ClearPrimaryBarcodes(product, barcode.Id, scope.UserId);
            SetOriginalVersion(barcode, command.VersionNumber);
            barcode.Barcode = barcodeValue;
            barcode.BarcodeType = NormalizeCode(command.BarcodeType);
            barcode.IsPrimary = command.IsPrimary;
            barcode.UpdatedByUserId = scope.UserId;
            AddAudit(scope, null, "PRODUCT_BARCODE_UPDATED", nameof(ProductBarcode), barcode.Id,
                new { barcode.ProductId, barcode.Barcode, barcode.BarcodeType, barcode.IsPrimary });
            await SaveWithWriteHandlingAsync($"Barcode '{barcodeValue}' is already assigned to another product.", token);
            return MapBarcode(barcode);
        }, cancellationToken);

    public Task<ProductBarcodeResult> ChangeBarcodeStatusAsync(
        ChangeProductBarcodeStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            ProductManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            RequireMasterManage(access);
            var product = await GetProductEntityAsync(scope.SalonId, command.ProductId, asTracking: true, token);
            var barcode = product.Barcodes.SingleOrDefault(item => item.Id == command.Id && item.DeletedAtUtc == null)
                ?? throw new ProductManagementNotFoundException("Product barcode was not found.");
            EnsureVersion(barcode.VersionNumber, command.VersionNumber);
            if (command.IsActive && await BarcodeExistsAsync(scope.SalonId, barcode.Barcode, barcode.Id, token))
                throw new ProductManagementConflictException($"Barcode '{barcode.Barcode}' is already assigned to another product.");
            SetOriginalVersion(barcode, command.VersionNumber);
            barcode.IsActive = command.IsActive;
            if (!command.IsActive) barcode.IsPrimary = false;
            barcode.UpdatedByUserId = scope.UserId;
            AddAudit(scope, null, command.IsActive ? "PRODUCT_BARCODE_ACTIVATED" : "PRODUCT_BARCODE_DEACTIVATED",
                nameof(ProductBarcode), barcode.Id, new { barcode.ProductId, barcode.Barcode });
            await SaveWithConcurrencyHandlingAsync(token);
            return MapBarcode(barcode);
        }, cancellationToken);

    public Task<BranchProductSettingResult> SaveBranchSettingAsync(
        SaveBranchProductSettingCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            ProductManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            ValidateManageableBranch(access, command.BranchId);
            if (command.OverridePrice.HasValue)
                await ValidatePricePrecisionAsync(scope.SalonId, command.OverridePrice.Value, "overridePrice", token);
            var product = await GetProductEntityAsync(scope.SalonId, command.ProductId, asTracking: true, token);
            var branch = await GetBranchAsync(scope.SalonId, command.BranchId, token);
            var setting = product.BranchSettings.SingleOrDefault(item => item.BranchId == command.BranchId && item.DeletedAtUtc == null);
            if (setting is null)
            {
                if (command.VersionNumber.HasValue) throw new ProductManagementConcurrencyException();
                setting = new BranchProductSetting
                {
                    SalonId = scope.SalonId,
                    ProductId = product.Id,
                    Product = product,
                    BranchId = branch.Id,
                    Branch = branch,
                    OverridePrice = command.OverridePrice,
                    ReorderLevel = command.ReorderLevel,
                    IsAvailableForSale = command.IsAvailableForSale,
                    IsActive = command.IsActive,
                    CreatedByUserId = scope.UserId
                };
                _dbContext.BranchProductSettings.Add(setting);
            }
            else
            {
                if (!command.VersionNumber.HasValue) throw new ProductManagementConcurrencyException();
                EnsureVersion(setting.VersionNumber, command.VersionNumber.Value);
                SetOriginalVersion(setting, command.VersionNumber.Value);
                setting.OverridePrice = command.OverridePrice;
                setting.ReorderLevel = command.ReorderLevel;
                setting.IsAvailableForSale = command.IsAvailableForSale;
                setting.IsActive = command.IsActive;
                setting.UpdatedByUserId = scope.UserId;
            }

            var balance = product.StockBalances.SingleOrDefault(item => item.BranchId == branch.Id);
            if (balance is null)
            {
                _dbContext.BranchStockBalances.Add(new BranchStockBalance
                {
                    SalonId = scope.SalonId,
                    ProductId = product.Id,
                    Product = product,
                    BranchId = branch.Id,
                    Branch = branch,
                    QuantityOnHand = 0,
                    QuantityReserved = 0,
                    CreatedByUserId = scope.UserId
                });
            }

            // New branch settings need their real database identity before the audit row is built.
            // The outer serializable transaction still keeps the setting, zero balance and audit atomic.
            await SaveWithWriteHandlingAsync("A branch product setting already exists for this product and branch.", token);
            AddAudit(scope, branch.Id, "BRANCH_PRODUCT_SETTING_SAVED", nameof(BranchProductSetting), setting.Id,
                new { setting.ProductId, setting.BranchId, setting.OverridePrice, setting.ReorderLevel, setting.IsAvailableForSale, setting.IsActive });
            await SaveWithWriteHandlingAsync("A branch product setting already exists for this product and branch.", token);
            return MapBranchSetting(setting, product.RetailPrice);
        }, cancellationToken);

    private IQueryable<Product> ProductQuery(bool asTracking)
    {
        IQueryable<Product> query = _dbContext.Products
            .Include(item => item.Barcodes)
            .Include(item => item.BranchSettings).ThenInclude(item => item.Branch)
            .Include(item => item.StockBalances).ThenInclude(item => item.Branch);
        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<Product> GetProductEntityAsync(long salonId, long id, bool asTracking, CancellationToken cancellationToken)
    {
        var product = await ProductQuery(asTracking)
            .SingleOrDefaultAsync(item => item.Id == id && item.SalonId == salonId && item.DeletedAtUtc == null, cancellationToken);
        return product ?? throw new ProductManagementNotFoundException("Product was not found.");
    }

    private async Task<ProductDetailsResult> ReloadDetailsAsync(long salonId, long productId, IReadOnlySet<long> readableBranchIds, CancellationToken cancellationToken)
    {
        _dbContext.ChangeTracker.Clear();
        var product = await GetProductEntityAsync(salonId, productId, asTracking: false, cancellationToken);
        return MapDetails(product, readableBranchIds);
    }

    private static void ClearPrimaryBarcodes(Product product, long? excludedId, long userId)
    {
        foreach (var barcode in product.Barcodes.Where(item => item.DeletedAtUtc == null && item.IsActive && item.IsPrimary && (!excludedId.HasValue || item.Id != excludedId.Value)))
        {
            barcode.IsPrimary = false;
            barcode.UpdatedByUserId = userId;
        }
    }

    private Task<bool> ProductCodeExistsAsync(long salonId, string code, long? excludedId, CancellationToken cancellationToken) =>
        _dbContext.Products.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId && item.Code == code && item.DeletedAtUtc == null &&
            (!excludedId.HasValue || item.Id != excludedId.Value), cancellationToken);

    private Task<bool> BarcodeExistsAsync(long salonId, string barcode, long? excludedId, CancellationToken cancellationToken) =>
        _dbContext.ProductBarcodes.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId && item.Barcode == barcode && item.IsActive && item.DeletedAtUtc == null &&
            (!excludedId.HasValue || item.Id != excludedId.Value), cancellationToken);

    private async Task<Branch> GetBranchAsync(long salonId, long branchId, CancellationToken cancellationToken) =>
        await _dbContext.Branches.SingleOrDefaultAsync(item => item.Id == branchId && item.SalonId == salonId && item.IsActive && item.DeletedAtUtc == null, cancellationToken)
        ?? throw new ProductManagementNotFoundException("Branch was not found.");

    private async Task<CurrencySettings> GetCurrencySettingsAsync(long salonId, CancellationToken cancellationToken)
    {
        var settings = await _dbContext.SalonSettings.AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => new CurrencySettings(item.CurrencyCode, item.CurrencySymbol, item.CurrencyDecimalDigits))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ProductManagementConflictException("Salon currency settings are not configured.");
        if (settings.DecimalDigits is < 0 or > 4) throw new ProductManagementConflictException("Salon currency decimal digits must be configured between 0 and 4.");
        return settings;
    }

    private async Task ValidatePricePrecisionAsync(long salonId, decimal value, string fieldName, CancellationToken cancellationToken)
    {
        var currency = await GetCurrencySettingsAsync(salonId, cancellationToken);
        if (decimal.Round(value, currency.DecimalDigits) != value)
            throw Validation(fieldName, $"Price can contain a maximum of {currency.DecimalDigits} decimal places for {currency.CurrencyCode}.");
    }

    private async Task<BranchAccess> GetBranchAccessAsync(CurrentScope scope, CancellationToken cancellationToken)
    {
        var salonBranchIds = await _dbContext.Branches.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .Select(item => item.Id)
            .ToArrayAsync(cancellationToken);
        var userBranchIds = await _dbContext.UserBranchAccess.AsNoTracking()
            .Where(item => item.UserId == scope.UserId && item.IsActive && item.Branch.SalonId == scope.SalonId && item.Branch.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        var permissionRows = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking() on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking() on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId && assignment.SalonId == scope.SalonId && assignment.IsActive &&
                  role.SalonId == scope.SalonId && role.IsActive && role.DeletedAtUtc == null &&
                  permission.IsActive && permission.DeletedAtUtc == null &&
                  (permission.Code == ProductPermissionCodes.View || permission.Code == ProductPermissionCodes.Manage)
            select new ScopedPermission(assignment.ScopeType, assignment.ScopeId, permission.Code))
            .ToListAsync(cancellationToken);
        var hasSalonView = permissionRows.Any(item => item.ScopeType == "SALON" && item.ScopeId == scope.SalonId && item.PermissionCode == ProductPermissionCodes.View);
        var hasSalonManage = permissionRows.Any(item => item.ScopeType == "SALON" && item.ScopeId == scope.SalonId && item.PermissionCode == ProductPermissionCodes.Manage);
        var branchViewIds = permissionRows.Where(item => item.ScopeType == "BRANCH" && item.PermissionCode == ProductPermissionCodes.View).Select(item => item.ScopeId).ToHashSet();
        var branchManageIds = permissionRows.Where(item => item.ScopeType == "BRANCH" && item.PermissionCode == ProductPermissionCodes.Manage).Select(item => item.ScopeId).ToHashSet();
        var userBranchSet = userBranchIds.ToHashSet();
        var readable = salonBranchIds.Where(id => userBranchSet.Contains(id) && (hasSalonView || branchViewIds.Contains(id))).ToHashSet();
        var manageable = salonBranchIds.Where(id => readable.Contains(id) && (hasSalonManage || branchManageIds.Contains(id))).ToHashSet();
        if (readable.Count == 0) throw new ProductManagementNotFoundException("No readable product branch access is available.");
        return new BranchAccess(readable, manageable, hasSalonView && hasSalonManage && salonBranchIds.All(manageable.Contains));
    }

    private static void RequireMasterManage(BranchAccess access)
    {
        if (!access.CanManageMaster) throw new ProductManagementConflictException("Product master changes require salon-level product management access across every branch.");
    }

    private static void ValidateReadableBranch(BranchAccess access, long? branchId)
    {
        if (branchId.HasValue && !access.ReadableBranchIds.Contains(branchId.Value)) throw new ProductManagementNotFoundException("Branch was not found.");
    }

    private static void ValidateManageableBranch(BranchAccess access, long branchId)
    {
        if (!access.ManageableBranchIds.Contains(branchId)) throw new ProductManagementNotFoundException("Branch was not found or cannot be managed.");
    }

    private static void EnsureReadableProduct(Product product, BranchAccess access)
    {
        if (!access.CanManageMaster && !product.BranchSettings.Any(item => item.DeletedAtUtc == null && item.IsActive && access.ReadableBranchIds.Contains(item.BranchId)))
            throw new ProductManagementNotFoundException("Product was not found.");
    }

    private CurrentScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated || _currentUserContext.UserId is not long userId || _currentUserContext.SalonId is not long salonId)
            throw new ProductManagementAuthenticationException();
        return new CurrentScope(userId, salonId, _currentUserContext.BranchId);
    }

    private async Task<T> ExecuteSerializableAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                try { await transaction.RollbackAsync(CancellationToken.None); } catch { }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity).Property(item => item.VersionNumber).OriginalValue = versionNumber;

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested) throw new ProductManagementConcurrencyException();
    }

    private async Task SaveWithConcurrencyHandlingAsync(CancellationToken cancellationToken)
    {
        try { await _dbContext.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { throw new ProductManagementConcurrencyException(); }
    }

    private async Task SaveWithWriteHandlingAsync(string duplicateMessage, CancellationToken cancellationToken)
    {
        try { await _dbContext.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { throw new ProductManagementConcurrencyException(); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new ProductManagementConflictException(duplicateMessage);
        }
    }

    private void AddAudit(CurrentScope scope, long? branchId, string action, string entityName, long entityId, object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId ?? scope.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata)
        });

    private static ProductSummaryResult MapSummary(Product item, IReadOnlySet<long> readableBranchIds) =>
        new(item.Id, item.Code, item.NameEnglish, item.NameArabic, item.PrimaryImageUrl, item.Brand, item.UnitOfMeasure, item.CostPrice,
            item.RetailPrice, item.DisplayOrder, item.TrackStock,
            item.Barcodes.Where(barcode => barcode.DeletedAtUtc == null && barcode.IsActive).OrderByDescending(barcode => barcode.IsPrimary).Select(barcode => barcode.Barcode).FirstOrDefault(),
            item.BranchSettings.Count(setting => setting.DeletedAtUtc == null && setting.IsActive && readableBranchIds.Contains(setting.BranchId)),
            item.StockBalances.Where(balance => readableBranchIds.Contains(balance.BranchId)).Sum(balance => balance.QuantityOnHand),
            item.IsActive, item.VersionNumber);

    private static ProductDetailsResult MapDetails(Product item, IReadOnlySet<long> readableBranchIds) =>
        new(item.Id, item.Code, item.NameEnglish, item.NameArabic, item.PrimaryImageUrl, item.GalleryImageUrlsJson, item.DescriptionEnglish, item.DescriptionArabic, item.Brand,
            item.UnitOfMeasure, item.CostPrice, item.RetailPrice, item.DisplayOrder, item.TrackStock, item.IsActive,
            item.Barcodes.Where(barcode => barcode.DeletedAtUtc == null).OrderByDescending(barcode => barcode.IsPrimary).ThenBy(barcode => barcode.Barcode).Select(MapBarcode).ToArray(),
            item.BranchSettings.Where(setting => setting.DeletedAtUtc == null && readableBranchIds.Contains(setting.BranchId)).OrderBy(setting => setting.Branch.Name).Select(setting => MapBranchSetting(setting, item.RetailPrice)).ToArray(),
            item.StockBalances.Where(balance => readableBranchIds.Contains(balance.BranchId)).OrderBy(balance => balance.Branch.Name).Select(MapStockBalance).ToArray(),
            item.VersionNumber);

    private static ProductBarcodeResult MapBarcode(ProductBarcode item) =>
        new(item.Id, item.Barcode, item.BarcodeType, item.IsPrimary, item.IsActive, item.VersionNumber);

    private static BranchProductSettingResult MapBranchSetting(BranchProductSetting item, decimal retailPrice) =>
        new(item.Id, item.BranchId, item.Branch.Code, item.Branch.Name, item.OverridePrice, item.OverridePrice ?? retailPrice,
            item.ReorderLevel, item.IsAvailableForSale, item.IsActive, item.VersionNumber);

    private static BranchStockBalanceResult MapStockBalance(BranchStockBalance item) =>
        new(item.Id, item.BranchId, item.Branch.Code, item.Branch.Name, item.QuantityOnHand, item.QuantityReserved,
            item.QuantityOnHand - item.QuantityReserved, item.VersionNumber);

    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();
    private static string NormalizeRequired(string value) => value.Trim();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void ValidateSearch(string? search)
    {
        if (search is not null && search.Length > MaximumSearchLength) throw Validation("search", $"Search cannot exceed {MaximumSearchLength} characters.");
    }

    private static ProductManagementValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });

    private sealed record CurrentScope(long UserId, long SalonId, long? BranchId);
    private sealed record ScopedPermission(string ScopeType, long ScopeId, string PermissionCode);
    private sealed record BranchAccess(IReadOnlySet<long> ReadableBranchIds, IReadOnlySet<long> ManageableBranchIds, bool CanManageMaster);
    private sealed record CurrencySettings(string CurrencyCode, string CurrencySymbol, int DecimalDigits);
}
