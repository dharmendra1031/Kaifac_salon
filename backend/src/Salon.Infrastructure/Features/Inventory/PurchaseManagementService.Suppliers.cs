using Salon.Application.Features.Inventory;
using Salon.Application.Features.Customers;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public async Task<SupplierPageResult> GetSuppliersAsync(
        SupplierListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureAnyPurchaseReadable(access);
        var search = NormalizeOptional(query.Search);
        var suppliers = _dbContext.Suppliers
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null);

        if (query.IsActive.HasValue)
            suppliers = suppliers.Where(item => item.IsActive == query.IsActive.Value);
        if (search is not null)
        {
            suppliers = suppliers.Where(item =>
                item.Code.Contains(search) ||
                item.NameEnglish.Contains(search) ||
                item.NameArabic.Contains(search) ||
                (item.ContactPerson != null && item.ContactPerson.Contains(search)) ||
                (item.MobileNormalized != null && item.MobileNormalized.Contains(search)) ||
                (item.EmailNormalized != null && item.EmailNormalized.Contains(search)));
        }

        var totalCount = await suppliers.CountAsync(cancellationToken);
        var items = await suppliers
            .OrderBy(item => item.NameEnglish)
            .ThenBy(item => item.Code)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(item => new SupplierSummaryResult(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.ContactPerson,
                item.MobileNormalized,
                item.EmailNormalized,
                item.PaymentTermsDays,
                item.IsActive,
                item.VersionNumber))
            .ToListAsync(cancellationToken);
        return new SupplierPageResult(
            items,
            query.Page,
            query.PageSize,
            totalCount,
            Pages(totalCount, query.PageSize));
    }

    public async Task<SupplierDetailsResult> GetSupplierAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureAnyPurchaseReadable(access);
        return MapSupplier(await GetSupplierEntityAsync(
            scope.SalonId,
            id,
            tracking: false,
            cancellationToken));
    }

    public Task<SupplierDetailsResult> CreateSupplierAsync(
        CreateSupplierCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureSupplierMasterManageable(access);
            var mobile = await NormalizeSupplierMobileAsync(scope.SalonId, command.Mobile, token);
            var supplier = new Supplier
            {
                SalonId = scope.SalonId,
                Code = NormalizeCode(command.Code),
                NameEnglish = command.NameEnglish.Trim(),
                NameArabic = command.NameArabic.Trim(),
                ContactPerson = NormalizeOptional(command.ContactPerson),
                MobileNormalized = mobile,
                EmailNormalized = NormalizeEmail(command.Email),
                TaxRegistrationNumber = NormalizeOptional(command.TaxRegistrationNumber),
                AddressEnglish = NormalizeOptional(command.AddressEnglish),
                AddressArabic = NormalizeOptional(command.AddressArabic),
                PaymentTermsDays = command.PaymentTermsDays,
                Notes = NormalizeOptional(command.Notes),
                CreatedByUserId = scope.UserId
            };
            _dbContext.Suppliers.Add(supplier);
            await SaveWithWriteHandlingAsync(
                "Supplier code or identity already exists.",
                token);

            AddAudit(
                scope,
                null,
                "SUPPLIER_CREATED",
                nameof(Supplier),
                supplier.Id,
                new { supplier.Code, supplier.NameEnglish });
            await SaveWithWriteHandlingAsync(
                "Supplier code or identity already exists.",
                token);
            return MapSupplier(supplier);
        }, cancellationToken);

    public Task<SupplierDetailsResult> UpdateSupplierAsync(
        UpdateSupplierCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureSupplierMasterManageable(access);
            var mobile = await NormalizeSupplierMobileAsync(scope.SalonId, command.Mobile, token);
            var supplier = await GetSupplierEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            EnsureVersion(supplier.VersionNumber, command.VersionNumber);
            SetOriginalVersion(supplier, command.VersionNumber);
            supplier.Code = NormalizeCode(command.Code);
            supplier.NameEnglish = command.NameEnglish.Trim();
            supplier.NameArabic = command.NameArabic.Trim();
            supplier.ContactPerson = NormalizeOptional(command.ContactPerson);
            supplier.MobileNormalized = mobile;
            supplier.EmailNormalized = NormalizeEmail(command.Email);
            supplier.TaxRegistrationNumber = NormalizeOptional(command.TaxRegistrationNumber);
            supplier.AddressEnglish = NormalizeOptional(command.AddressEnglish);
            supplier.AddressArabic = NormalizeOptional(command.AddressArabic);
            supplier.PaymentTermsDays = command.PaymentTermsDays;
            supplier.Notes = NormalizeOptional(command.Notes);
            supplier.UpdatedByUserId = scope.UserId;
            AddAudit(
                scope,
                null,
                "SUPPLIER_UPDATED",
                nameof(Supplier),
                supplier.Id,
                new { supplier.Code, supplier.NameEnglish });
            await SaveWithWriteHandlingAsync(
                "Supplier code or identity already exists.",
                token);
            return MapSupplier(supplier);
        }, cancellationToken);

    public Task<SupplierDetailsResult> SetSupplierStatusAsync(
        SetSupplierStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureSupplierMasterManageable(access);
            var supplier = await GetSupplierEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            EnsureVersion(supplier.VersionNumber, command.VersionNumber);
            if (supplier.IsActive == command.IsActive)
                return MapSupplier(supplier);

            if (!command.IsActive && await _dbContext.PurchaseOrders.AsNoTracking().AnyAsync(
                    item => item.SalonId == scope.SalonId &&
                            item.SupplierId == supplier.Id &&
                            item.Status != PurchaseOrderStatuses.Closed &&
                            item.Status != PurchaseOrderStatuses.Rejected &&
                            item.Status != PurchaseOrderStatuses.Cancelled,
                    token))
            {
                throw new InventoryPurchaseConflictException(
                    "Supplier has active purchase orders and cannot be deactivated.");
            }

            SetOriginalVersion(supplier, command.VersionNumber);
            supplier.IsActive = command.IsActive;
            supplier.UpdatedByUserId = scope.UserId;
            AddAudit(
                scope,
                null,
                "SUPPLIER_STATUS_CHANGED",
                nameof(Supplier),
                supplier.Id,
                new { supplier.Code, supplier.IsActive });
            await SaveWithConcurrencyHandlingAsync(token);
            return MapSupplier(supplier);
        }, cancellationToken);

    private async Task<string?> NormalizeSupplierMobileAsync(
        long salonId,
        string? value,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var rules = await _dbContext.Salons
            .AsNoTracking()
            .Where(item => item.Id == salonId)
            .Select(item => new
            {
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMinLength,
                item.CountryProfile.PhoneMaxLength
            })
            .SingleAsync(cancellationToken);
        var maximum = rules.PhoneMaxLength ?? 30;
        var digits = CustomerPhoneText.NormalizeSearchDigits(value, rules.PhoneCountryCode, maximum);
        var minimum = rules.PhoneMinLength ?? 1;
        if (digits.Length < minimum || digits.Length > maximum)
        {
            throw new InventoryPurchaseValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["mobile"] = [$"Enter {minimum}-{maximum} local digits for the salon country."]
                });
        }

        return digits;
    }
}
