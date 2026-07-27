using System.Globalization;
using System.Text;
using System.Text.Json;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Customers;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Customers;

public sealed class CustomerManagementService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : ICustomerManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<CustomerOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var phoneRules = await GetPhoneRulesAsync(scope.SalonId, cancellationToken);
        var languages = await _dbContext.SalonLanguages
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsEnabled &&
                item.Language.IsActive &&
                item.Language.DeletedAtUtc == null)
            .OrderByDescending(item => item.IsDefault)
            .ThenBy(item => item.Language.Name)
            .Select(item => new CustomerLanguageOptionResult(
                item.Language.Code,
                item.Language.Name,
                item.Language.NativeName,
                item.Language.IsRightToLeft))
            .ToListAsync(cancellationToken);

        return new CustomerOptionsResult(
            phoneRules.CountryCode,
            phoneRules.PhoneCountryCode,
            phoneRules.MinimumLength,
            phoneRules.MaximumLength,
            phoneRules.TimeZoneId,
            GetLocalToday(phoneRules),
            languages);
    }

    public async Task<CustomerListResult> GetCustomersAsync(
        int page,
        int pageSize,
        bool includeInactive,
        int? birthdayMonth,
        string? search,
        CancellationToken cancellationToken = default)
    {
        CustomerManagementValidators.ValidateListRequestAndThrow(
            page,
            pageSize,
            birthdayMonth,
            search);

        var scope = GetScope();
        var normalizedSearch = NormalizeOptional(search);
        string? phoneSearch = null;
        if (normalizedSearch is not null && ContainsDecimalDigit(normalizedSearch))
        {
            var phoneRules = await GetPhoneRulesAsync(scope.SalonId, cancellationToken);
            phoneSearch = NormalizePhoneSearch(normalizedSearch, phoneRules);
        }

        var query = _dbContext.Customers
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                (includeInactive || item.IsActive));

        if (birthdayMonth is int month)
        {
            query = query.Where(item =>
                item.DateOfBirth.HasValue &&
                item.DateOfBirth.Value.Month == month);
        }

        if (normalizedSearch is not null)
        {
            if (!string.IsNullOrEmpty(phoneSearch))
            {
                query = query.Where(item =>
                    item.Code.Contains(normalizedSearch) ||
                    item.FullName.Contains(normalizedSearch) ||
                    item.MobileNormalized.Contains(phoneSearch) ||
                    (item.WhatsAppNormalized != null && item.WhatsAppNormalized.Contains(phoneSearch)) ||
                    (item.EmailNormalized != null && item.EmailNormalized.Contains(normalizedSearch)));
            }
            else
            {
                query = query.Where(item =>
                    item.Code.Contains(normalizedSearch) ||
                    item.FullName.Contains(normalizedSearch) ||
                    (item.EmailNormalized != null && item.EmailNormalized.Contains(normalizedSearch)));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);
        var items = await query
            .OrderBy(item => item.FullName)
            .ThenBy(item => item.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(item => new CustomerSummaryResult(
                item.Id,
                item.Code,
                item.FullName,
                item.PhotoUrl,
                item.MobileNormalized,
                item.EmailNormalized,
                item.DateOfBirth,
                item.LastVisitAtUtc,
                item.IsActive,
                item.VersionNumber))
            .ToListAsync(cancellationToken);

        return new CustomerListResult(
            page,
            pageSize,
            totalCount,
            totalPages,
            items);
    }

    public async Task<CustomerResult> GetCustomerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var customer = await GetCustomerEntityAsync(
            scope.SalonId,
            id,
            asTracking: false,
            cancellationToken);

        return MapCustomer(customer);
    }

    public async Task<CustomerResult> CreateCustomerAsync(
        CreateCustomerCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var phoneRules = await GetPhoneRulesAsync(scope.SalonId, cancellationToken);
        ValidateDateOfBirthOrThrow(command.DateOfBirth, GetLocalToday(phoneRules));
        var mobile = NormalizePhoneOrThrow(command.Mobile, "mobile", phoneRules);
        var whatsApp = string.IsNullOrWhiteSpace(command.WhatsApp)
            ? null
            : NormalizePhoneOrThrow(command.WhatsApp, "whatsApp", phoneRules);
        var languageCode = await ValidateLanguageAsync(
            scope.SalonId,
            command.PreferredLanguageCode,
            cancellationToken);

        if (await MobileExistsAsync(
                scope.SalonId,
                mobile,
                excludedCustomerId: null,
                cancellationToken))
        {
            throw new CustomerManagementConflictException(
                "A customer with this mobile number already exists.");
        }

        var customerId = Guid.NewGuid();
        var customer = new Customer
        {
            Id = customerId,
            SalonId = scope.SalonId,
            Code = GenerateCustomerCode(customerId),
            FullName = NormalizeRequired(command.FullName),
            PhotoUrl = NormalizeOptional(command.PhotoUrl),
            MobileNormalized = mobile,
            WhatsAppNormalized = whatsApp,
            EmailNormalized = NormalizeEmail(command.Email),
            Gender = NormalizeGender(command.Gender),
            DateOfBirth = command.DateOfBirth,
            PreferredLanguageCode = languageCode,
            AddressLine1 = NormalizeOptional(command.AddressLine1),
            AddressLine2 = NormalizeOptional(command.AddressLine2),
            Locality = NormalizeOptional(command.Locality),
            AdministrativeArea = NormalizeOptional(command.AdministrativeArea),
            PostalCode = NormalizeOptional(command.PostalCode),
            Notes = NormalizeOptional(command.Notes),
            CreatedByUserId = scope.UserId
        };

        _dbContext.Customers.Add(customer);
        AddAudit(
            scope,
            "CUSTOMER_CREATED",
            customer.Id,
            new
            {
                customer.Code,
                Fields = new[]
                {
                    "fullName",
                    "mobile",
                    "whatsApp",
                    "email",
                    "gender",
                    "dateOfBirth",
                    "preferredLanguageCode",
                    "address",
                    "notes"
                }
            });

        await SaveWithWriteHandlingAsync(cancellationToken);
        return MapCustomer(customer);
    }

    public async Task<CustomerResult> UpdateCustomerAsync(
        UpdateCustomerCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var customer = await GetCustomerEntityAsync(
            scope.SalonId,
            command.Id,
            asTracking: true,
            cancellationToken);
        EnsureVersion(customer.VersionNumber, command.VersionNumber);

        var phoneRules = await GetPhoneRulesAsync(scope.SalonId, cancellationToken);
        ValidateDateOfBirthOrThrow(command.DateOfBirth, GetLocalToday(phoneRules));
        var mobile = NormalizePhoneOrThrow(command.Mobile, "mobile", phoneRules);
        var whatsApp = string.IsNullOrWhiteSpace(command.WhatsApp)
            ? null
            : NormalizePhoneOrThrow(command.WhatsApp, "whatsApp", phoneRules);
        var languageCode = await ValidateLanguageAsync(
            scope.SalonId,
            command.PreferredLanguageCode,
            cancellationToken);

        if (await MobileExistsAsync(
                scope.SalonId,
                mobile,
                customer.Id,
                cancellationToken))
        {
            throw new CustomerManagementConflictException(
                "A customer with this mobile number already exists.");
        }

        var fullName = NormalizeRequired(command.FullName);
        var photoUrl = NormalizeOptional(command.PhotoUrl);
        var email = NormalizeEmail(command.Email);
        var gender = NormalizeGender(command.Gender);
        var addressLine1 = NormalizeOptional(command.AddressLine1);
        var addressLine2 = NormalizeOptional(command.AddressLine2);
        var locality = NormalizeOptional(command.Locality);
        var administrativeArea = NormalizeOptional(command.AdministrativeArea);
        var postalCode = NormalizeOptional(command.PostalCode);
        var notes = NormalizeOptional(command.Notes);
        var changedFields = new List<string>();

        AddChangedField(changedFields, "fullName", customer.FullName, fullName);
        AddChangedField(changedFields, "photoUrl", customer.PhotoUrl, photoUrl);
        AddChangedField(changedFields, "mobile", customer.MobileNormalized, mobile);
        AddChangedField(changedFields, "whatsApp", customer.WhatsAppNormalized, whatsApp);
        AddChangedField(changedFields, "email", customer.EmailNormalized, email);
        AddChangedField(changedFields, "gender", customer.Gender, gender);
        AddChangedField(changedFields, "dateOfBirth", customer.DateOfBirth, command.DateOfBirth);
        AddChangedField(changedFields, "preferredLanguageCode", customer.PreferredLanguageCode, languageCode);
        AddChangedField(changedFields, "addressLine1", customer.AddressLine1, addressLine1);
        AddChangedField(changedFields, "addressLine2", customer.AddressLine2, addressLine2);
        AddChangedField(changedFields, "locality", customer.Locality, locality);
        AddChangedField(changedFields, "administrativeArea", customer.AdministrativeArea, administrativeArea);
        AddChangedField(changedFields, "postalCode", customer.PostalCode, postalCode);
        AddChangedField(changedFields, "notes", customer.Notes, notes);

        if (changedFields.Count == 0)
        {
            return MapCustomer(customer);
        }

        SetOriginalVersion(customer, command.VersionNumber);
        customer.FullName = fullName;
        customer.PhotoUrl = photoUrl;
        customer.MobileNormalized = mobile;
        customer.WhatsAppNormalized = whatsApp;
        customer.EmailNormalized = email;
        customer.Gender = gender;
        customer.DateOfBirth = command.DateOfBirth;
        customer.PreferredLanguageCode = languageCode;
        customer.AddressLine1 = addressLine1;
        customer.AddressLine2 = addressLine2;
        customer.Locality = locality;
        customer.AdministrativeArea = administrativeArea;
        customer.PostalCode = postalCode;
        customer.Notes = notes;
        customer.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "CUSTOMER_UPDATED",
            customer.Id,
            new
            {
                customer.Code,
                ChangedFields = changedFields
            });

        await SaveWithWriteHandlingAsync(cancellationToken);
        return MapCustomer(customer);
    }

    public async Task<CustomerResult> ChangeCustomerStatusAsync(
        ChangeCustomerStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerManagementValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var customer = await GetCustomerEntityAsync(
            scope.SalonId,
            command.Id,
            asTracking: true,
            cancellationToken);
        EnsureVersion(customer.VersionNumber, command.VersionNumber);

        if (customer.IsActive == command.IsActive)
        {
            return MapCustomer(customer);
        }

        SetOriginalVersion(customer, command.VersionNumber);
        var previousStatus = customer.IsActive;
        customer.IsActive = command.IsActive;
        customer.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "CUSTOMER_STATUS_CHANGED",
            customer.Id,
            new
            {
                customer.Code,
                PreviousIsActive = previousStatus,
                customer.IsActive
            });

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return MapCustomer(customer);
    }

    private CurrentScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new CustomerManagementAuthenticationException();
        }

        return new CurrentScope(userId, salonId, _currentUserContext.BranchId);
    }

    private async Task<Customer> GetCustomerEntityAsync(
        Guid salonId,
        Guid customerId,
        bool asTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Customer> query = _dbContext.Customers;
        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.SingleOrDefaultAsync(item =>
            item.Id == customerId &&
            item.SalonId == salonId &&
            item.DeletedAtUtc == null,
            cancellationToken)
            ?? throw new CustomerManagementNotFoundException("Customer was not found.");
    }

    private Task<bool> MobileExistsAsync(
        Guid salonId,
        string mobile,
        Guid? excludedCustomerId,
        CancellationToken cancellationToken) =>
        _dbContext.Customers.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId &&
            item.MobileNormalized == mobile &&
            item.DeletedAtUtc == null &&
            (!excludedCustomerId.HasValue || item.Id != excludedCustomerId.Value),
            cancellationToken);

    private async Task<PhoneRules> GetPhoneRulesAsync(
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var rules = await _dbContext.Salons
            .AsNoTracking()
            .Where(item =>
                item.Id == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.CountryProfile.IsActive &&
                item.CountryProfile.DeletedAtUtc == null)
            .Select(item => new PhoneRules(
                item.CountryProfile.CountryCode,
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMinLength,
                item.CountryProfile.PhoneMaxLength,
                item.Settings.TimeZoneId))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new CustomerManagementConflictException(
                "Salon country and phone rules are not configured.");

        if (DigitsOnly(rules.PhoneCountryCode).Length == 0 ||
            rules.MinimumLength is not int minimumLength ||
            rules.MaximumLength is not int maximumLength ||
            minimumLength < 1 ||
            maximumLength < minimumLength ||
            maximumLength > 30 ||
            string.IsNullOrWhiteSpace(rules.TimeZoneId))
        {
            throw new CustomerManagementConflictException(
                "Salon phone or timezone rules are invalid. Configure a country prefix, valid phone lengths and timezone.");
        }

        _ = GetLocalToday(rules);
        return rules;
    }

    private async Task<string?> ValidateLanguageAsync(
        Guid salonId,
        string? preferredLanguageCode,
        CancellationToken cancellationToken)
    {
        var languageCode = NormalizeOptional(preferredLanguageCode)?.ToLowerInvariant();
        if (languageCode is null)
        {
            return null;
        }

        var isEnabled = await _dbContext.SalonLanguages
            .AsNoTracking()
            .AnyAsync(item =>
                item.SalonId == salonId &&
                item.IsEnabled &&
                item.Language.Code == languageCode &&
                item.Language.IsActive &&
                item.Language.DeletedAtUtc == null,
                cancellationToken);

        if (!isEnabled)
        {
            throw new CustomerManagementValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["preferredLanguageCode"] = ["Select an enabled salon language."]
                });
        }

        return languageCode;
    }

    private static void ValidateDateOfBirthOrThrow(
        DateOnly? dateOfBirth,
        DateOnly today)
    {
        if (dateOfBirth is null)
        {
            return;
        }

        string? message = null;
        if (dateOfBirth > today)
        {
            message = "Date of birth cannot be in the future.";
        }
        else if (dateOfBirth < today.AddYears(-120))
        {
            message = "Date of birth cannot be more than 120 years ago.";
        }

        if (message is not null)
        {
            throw new CustomerManagementValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["dateOfBirth"] = [message]
                });
        }
    }

    private static DateOnly GetLocalToday(PhoneRules rules)
    {
        var timeZone = ResolveTimeZone(rules.TimeZoneId);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);
        return DateOnly.FromDateTime(localNow);
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            var convertedId = TryConvertTimeZoneId(timeZoneId);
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

            throw new CustomerManagementConflictException(
                $"Salon timezone '{timeZoneId}' is not available on this server.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new CustomerManagementConflictException(
                $"Salon timezone '{timeZoneId}' is invalid.");
        }
    }

    private static string? TryConvertTimeZoneId(string timeZoneId)
    {
        if (OperatingSystem.IsWindows())
        {
            return TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId)
                ? windowsId
                : null;
        }

        return TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId)
            ? ianaId
            : null;
    }

    private static string NormalizePhoneOrThrow(
        string value,
        string fieldName,
        PhoneRules rules)
    {
        var digits = StripInternationalPrefix(DigitsOnly(value), rules);
        var minimumLength = rules.MinimumLength!.Value;
        var maximumLength = rules.MaximumLength!.Value;

        if (digits.Length < minimumLength || digits.Length > maximumLength)
        {
            var requirement = minimumLength == maximumLength
                ? $"exactly {minimumLength} digits"
                : $"between {minimumLength} and {maximumLength} digits";

            throw new CustomerManagementValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    [fieldName] = [$"Phone number must contain {requirement} after the country code."]
                });
        }

        return digits;
    }

    private static string NormalizePhoneSearch(string value, PhoneRules rules) =>
        StripInternationalPrefix(DigitsOnly(value), rules);

    private static string StripInternationalPrefix(string digits, PhoneRules rules)
    {
        var countryPrefix = DigitsOnly(rules.PhoneCountryCode);
        var maximumLength = rules.MaximumLength!.Value;
        if (digits.Length <= maximumLength)
        {
            return digits;
        }

        var internationalPrefix = $"00{countryPrefix}";
        if (digits.StartsWith(internationalPrefix, StringComparison.Ordinal))
        {
            return digits[internationalPrefix.Length..];
        }

        return digits.StartsWith(countryPrefix, StringComparison.Ordinal)
            ? digits[countryPrefix.Length..]
            : digits;
    }

    private void SetOriginalVersion(Customer customer, long versionNumber) =>
        _dbContext.Entry(customer)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private static void EnsureVersion(long currentVersion, long requestedVersion)
    {
        if (currentVersion != requestedVersion)
        {
            throw new CustomerManagementConcurrencyException();
        }
    }

    private async Task SaveWithWriteHandlingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new CustomerManagementConcurrencyException();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new CustomerManagementConflictException(
                "A customer with this mobile number or customer code already exists.");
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
            throw new CustomerManagementConcurrencyException();
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private void AddAudit(
        CurrentScope scope,
        string action,
        Guid customerId,
        object metadata)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = scope.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = nameof(Customer),
            EntityId = customerId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata)
        });
    }

    private static CustomerResult MapCustomer(Customer customer) =>
        new(
            customer.Id,
            customer.Code,
            customer.FullName,
            customer.PhotoUrl,
            customer.MobileNormalized,
            customer.WhatsAppNormalized,
            customer.EmailNormalized,
            customer.Gender,
            customer.DateOfBirth,
            customer.PreferredLanguageCode,
            customer.AddressLine1,
            customer.AddressLine2,
            customer.Locality,
            customer.AdministrativeArea,
            customer.PostalCode,
            customer.Notes,
            customer.LastVisitAtUtc,
            customer.IsActive,
            customer.VersionNumber);

    private static string GenerateCustomerCode(Guid customerId) =>
        $"CUS-{customerId:N}"[..24].ToUpperInvariant();

    private static string NormalizeRequired(string value) => value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeEmail(string? value) =>
        NormalizeOptional(value)?.ToLowerInvariant();

    private static string? NormalizeGender(string? value) =>
        NormalizeOptional(value)?.ToUpperInvariant();

    private static bool ContainsDecimalDigit(string value)
    {
        foreach (var character in value)
        {
            if (CharUnicodeInfo.GetDecimalDigitValue(character) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private static string DigitsOnly(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            var digit = CharUnicodeInfo.GetDecimalDigitValue(character);
            if (digit >= 0)
            {
                builder.Append((char)('0' + digit));
            }
        }

        return builder.ToString();
    }

    private static void AddChangedField<T>(
        ICollection<string> changedFields,
        string fieldName,
        T currentValue,
        T nextValue)
    {
        if (!EqualityComparer<T>.Default.Equals(currentValue, nextValue))
        {
            changedFields.Add(fieldName);
        }
    }

    private sealed record CurrentScope(Guid UserId, Guid SalonId, Guid? BranchId);

    private sealed record PhoneRules(
        string CountryCode,
        string PhoneCountryCode,
        int? MinimumLength,
        int? MaximumLength,
        string TimeZoneId);
}
