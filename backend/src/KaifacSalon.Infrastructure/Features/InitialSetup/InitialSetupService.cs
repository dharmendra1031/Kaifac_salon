using System.Data;
using System.Text.Json;
using KaifacSalon.Application.Common.Security;
using KaifacSalon.Application.Features.Customers;
using KaifacSalon.Application.Features.InitialSetup;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.InitialSetup;

public sealed class InitialSetupService(
    KaifacSalonDbContext dbContext,
    IPasswordHasher passwordHasher)
    : IInitialSetupService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;

    public async Task<InitialSetupStatusResult> GetStatusAsync(
        CancellationToken cancellationToken = default)
    {
        var isSetupCompleted = await _dbContext.Salons
            .AsNoTracking()
            .AnyAsync(cancellationToken);

        return new InitialSetupStatusResult(isSetupCompleted);
    }

    public async Task<InitializeSalonResult> InitializeAsync(
        InitializeSalonCommand command,
        CancellationToken cancellationToken = default)
    {
        InitializeSalonCommandValidator.ValidateAndThrow(command);

        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                if (await _dbContext.Salons.AnyAsync(cancellationToken))
                {
                    throw new InitialSetupAlreadyCompletedException();
                }

                var countryCode = command.CountryCode.Trim().ToUpperInvariant();
                var country = await _dbContext.CountryProfiles
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        item => item.CountryCode == countryCode &&
                                item.IsActive &&
                                item.DeletedAtUtc == null,
                        cancellationToken)
                    ?? throw new InitialSetupValidationException(
                        SingleError(nameof(command.CountryCode), $"Country '{countryCode}' is not supported."));

                var languages = await _dbContext.Languages
                    .AsNoTracking()
                    .Where(item => item.IsActive && item.DeletedAtUtc == null)
                    .OrderBy(item => item.Code)
                    .ToListAsync(cancellationToken);

                var enabledLanguages = ResolveEnabledLanguages(command, country, languages);

                var modules = await _dbContext.ModuleCatalog
                    .AsNoTracking()
                    .Where(item => item.IsActive && item.DeletedAtUtc == null)
                    .OrderBy(item => item.Code)
                    .ToListAsync(cancellationToken);

                if (modules.Count == 0)
                {
                    throw new InitialSetupConfigurationException(
                        "Module catalog is empty. Run the foundation seed before initial setup.");
                }

                var permissions = await _dbContext.Permissions
                    .AsNoTracking()
                    .Where(item => item.IsActive && item.DeletedAtUtc == null)
                    .OrderBy(item => item.Code)
                    .ToListAsync(cancellationToken);

                if (permissions.Count == 0)
                {
                    throw new InitialSetupConfigurationException(
                        "Permission catalog is empty. Run the foundation seed before initial setup.");
                }

                var paymentMethods = await _dbContext.PaymentMethodCatalog
                    .AsNoTracking()
                    .Where(item => item.IsActive && item.DeletedAtUtc == null)
                    .ToListAsync(cancellationToken);

                var countryPaymentMethods = paymentMethods
                    .Where(item => IsApprovedPosPaymentMethod(item.Code, countryCode) &&
                                   SupportsCountry(item, countryCode))
                    .OrderBy(item => PaymentDisplayOrder(item.Code))
                    .ThenBy(item => item.Code)
                    .ToList();

                if (countryPaymentMethods.Count == 0)
                {
                    throw new InitialSetupConfigurationException(
                        $"No payment methods are configured for country '{countryCode}'.");
                }

                var ownerEmail = NormalizeEmail(command.OwnerEmail);
                var ownerPhone = NormalizeOwnerPhone(command.OwnerPhone, country);

                var salonId = Guid.NewGuid();
                var branchId = Guid.NewGuid();
                var ownerUserId = Guid.NewGuid();
                var ownerRoleId = Guid.NewGuid();

                var salon = new Salon
                {
                    Id = salonId,
                    CountryProfileId = country.Id,
                    Code = NormalizeCode(command.SalonCode),
                    Name = command.SalonName.Trim(),
                    BusinessPhone = NormalizeOptional(command.BusinessPhone),
                    BusinessEmail = NormalizeEmail(command.BusinessEmail),
                    CreatedByUserId = ownerUserId
                };

                var salonSettings = new SalonSettings
                {
                    SalonId = salonId,
                    CountryCode = country.CountryCode,
                    CurrencyCode = country.DefaultCurrencyCode,
                    CurrencySymbol = country.DefaultCurrencySymbol,
                    CurrencyDecimalDigits = country.DefaultCurrencyDecimalDigits,
                    TimeZoneId = country.DefaultTimeZoneId,
                    DefaultLanguageCode = country.DefaultLanguageCode,
                    DateFormat = country.DateFormat,
                    TimeFormat = country.TimeFormat,
                    WeekStartDay = country.WeekStartDay,
                    FiscalYearStartMonth = country.FiscalYearStartMonth,
                    FiscalYearStartDay = country.FiscalYearStartDay,
                    InvoiceRoundingMode = "HALF_UP",
                    InvoiceRoundingDecimalDigits = country.DefaultCurrencyDecimalDigits,
                    IsTaxEnabled = false,
                    PricesIncludeTax = false,
                    CreatedByUserId = ownerUserId
                };

                var branch = new Branch
                {
                    Id = branchId,
                    SalonId = salonId,
                    Code = NormalizeCode(command.BranchCode),
                    Name = command.BranchName.Trim(),
                    Phone = NormalizeOptional(command.BranchPhone),
                    Email = NormalizeEmail(command.BranchEmail),
                    AddressLine1 = NormalizeOptional(command.AddressLine1),
                    AddressLine2 = NormalizeOptional(command.AddressLine2),
                    Locality = NormalizeOptional(command.Locality),
                    AdministrativeArea = NormalizeOptional(command.AdministrativeArea),
                    PostalCode = NormalizeOptional(command.PostalCode),
                    CountryCode = country.CountryCode,
                    TimeZoneId = country.DefaultTimeZoneId,
                    CreatedByUserId = ownerUserId
                };

                var branchSettings = new BranchSettings
                {
                    BranchId = branchId,
                    CreatedByUserId = ownerUserId
                };

                var ownerRole = new Role
                {
                    Id = ownerRoleId,
                    SalonId = salonId,
                    Code = "OWNER",
                    Name = "Owner",
                    Description = "Full salon-level access for the business owner.",
                    CreatedByUserId = ownerUserId
                };

                var ownerUser = new AppUser
                {
                    Id = ownerUserId,
                    SalonId = salonId,
                    FullName = command.OwnerName.Trim(),
                    EmailNormalized = ownerEmail,
                    PhoneNormalized = ownerPhone,
                    PasswordHash = _passwordHasher.Hash(command.Password),
                    UserType = "OWNER",
                    CreatedByUserId = ownerUserId
                };

                _dbContext.Salons.Add(salon);
                _dbContext.SalonSettings.Add(salonSettings);
                _dbContext.Branches.Add(branch);
                _dbContext.BranchSettings.Add(branchSettings);
                _dbContext.Roles.Add(ownerRole);
                _dbContext.AppUsers.Add(ownerUser);

                _dbContext.SalonLanguages.AddRange(
                    enabledLanguages.Select(language => new SalonLanguage
                    {
                        SalonId = salonId,
                        LanguageId = language.Id,
                        IsDefault = string.Equals(
                            language.Code,
                            country.DefaultLanguageCode,
                            StringComparison.OrdinalIgnoreCase),
                        IsRequired = string.Equals(
                            language.Code,
                            country.DefaultLanguageCode,
                            StringComparison.OrdinalIgnoreCase),
                        IsEnabled = true
                    }));

                _dbContext.SalonModuleEntitlements.AddRange(
                    modules.Select(module => new SalonModuleEntitlement
                    {
                        SalonId = salonId,
                        ModuleId = module.Id,
                        IsAllowed = true,
                        CreatedByUserId = ownerUserId
                    }));

                _dbContext.SalonModuleSettings.AddRange(
                    modules.Select(module => new SalonModuleSetting
                    {
                        SalonId = salonId,
                        ModuleId = module.Id,
                        IsEnabled = module.IsCore,
                        CreatedByUserId = ownerUserId
                    }));

                _dbContext.SalonPaymentMethods.AddRange(
                    countryPaymentMethods.Select((paymentMethod, index) => new SalonPaymentMethod
                    {
                        SalonId = salonId,
                        PaymentMethodId = paymentMethod.Id,
                        DisplayName = paymentMethod.Name,
                        DisplayOrder = index + 1,
                        IsEnabled = true,
                        CreatedByUserId = ownerUserId
                    }));

                _dbContext.RolePermissions.AddRange(
                    permissions.Select(permission => new RolePermission
                    {
                        RoleId = ownerRoleId,
                        PermissionId = permission.Id
                    }));

                _dbContext.UserBranchAccess.Add(new UserBranchAccess
                {
                    UserId = ownerUserId,
                    BranchId = branchId,
                    IsDefault = true,
                    IsActive = true
                });

                _dbContext.UserRoleAssignments.Add(new UserRoleAssignment
                {
                    UserId = ownerUserId,
                    RoleId = ownerRoleId,
                    SalonId = salonId,
                    BranchId = null,
                    ScopeType = "SALON",
                    ScopeId = salonId,
                    IsActive = true,
                    CreatedByUserId = ownerUserId
                });

                _dbContext.DocumentSequences.AddRange(
                    CreateDefaultDocumentSequences(salonId, branchId, ownerUserId));

                _dbContext.AuditLogs.Add(new AuditLog
                {
                    SalonId = salonId,
                    BranchId = branchId,
                    UserId = ownerUserId,
                    Action = "INITIAL_SETUP_COMPLETED",
                    EntityName = nameof(Salon),
                    EntityId = salonId.ToString(),
                    MetadataJson = JsonSerializer.Serialize(new
                    {
                        salon.Code,
                        BranchCode = branch.Code,
                        CountryCode = country.CountryCode,
                        EnabledLanguages = enabledLanguages.Select(item => item.Code).ToArray(),
                        EnabledCoreModules = modules.Where(item => item.IsCore).Select(item => item.Code).ToArray()
                    })
                });

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new InitializeSalonResult(
                    SalonId: salonId,
                    BranchId: branchId,
                    OwnerUserId: ownerUserId,
                    SalonCode: salon.Code,
                    BranchCode: branch.Code,
                    CountryCode: country.CountryCode,
                    DefaultLanguageCode: country.DefaultLanguageCode);
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // Preserve the original setup failure. Transaction disposal is the
                    // final cleanup path when rollback itself cannot be completed.
                }

                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private static IReadOnlyCollection<Language> ResolveEnabledLanguages(
        InitializeSalonCommand command,
        CountryProfile country,
        IReadOnlyCollection<Language> availableLanguages)
    {
        var requestedCodes = command.EnabledLanguageCodes is { Count: > 0 }
            ? command.EnabledLanguageCodes
                .Select(item => item.Trim().ToLowerInvariant())
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : DefaultLanguageCodes(country.CountryCode);

        requestedCodes.Add(country.DefaultLanguageCode);

        var availableByCode = availableLanguages.ToDictionary(
            item => item.Code,
            StringComparer.OrdinalIgnoreCase);

        var unknownCodes = requestedCodes
            .Where(code => !availableByCode.ContainsKey(code))
            .OrderBy(code => code)
            .ToArray();

        if (unknownCodes.Length > 0)
        {
            throw new InitialSetupValidationException(
                SingleError(
                    nameof(command.EnabledLanguageCodes),
                    $"Unsupported language code(s): {string.Join(", ", unknownCodes)}."));
        }

        return requestedCodes
            .Select(code => availableByCode[code])
            .OrderByDescending(item => string.Equals(
                item.Code,
                country.DefaultLanguageCode,
                StringComparison.OrdinalIgnoreCase))
            .ThenBy(item => item.Code)
            .ToArray();
    }

    private static HashSet<string> DefaultLanguageCodes(string countryCode) =>
        string.Equals(countryCode, "KW", StringComparison.OrdinalIgnoreCase)
            ? new HashSet<string>(["ar", "en"], StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(["en", "hi"], StringComparer.OrdinalIgnoreCase);

    private static bool SupportsCountry(
        PaymentMethodCatalog paymentMethod,
        string countryCode)
    {
        if (string.IsNullOrWhiteSpace(paymentMethod.SupportedCountryCodesJson))
        {
            return false;
        }

        try
        {
            var supportedCountries = JsonSerializer.Deserialize<string[]>(
                paymentMethod.SupportedCountryCodesJson) ?? [];

            return supportedCountries.Contains(countryCode, StringComparer.OrdinalIgnoreCase);
        }
        catch (JsonException exception)
        {
            throw new InitialSetupConfigurationException(
                $"Payment method '{paymentMethod.Code}' has invalid supported-country JSON: {exception.Message}");
        }
    }

    private static bool IsApprovedPosPaymentMethod(string code, string countryCode)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return countryCode.Trim().ToUpperInvariant() switch
        {
            "IN" => normalizedCode is "CASH" or "CARD" or "UPI",
            "KW" => normalizedCode is "CASH" or "CARD" or "WAMD",
            _ => false
        };
    }

    private static int PaymentDisplayOrder(string code) =>
        code.ToUpperInvariant() switch
        {
            "CASH" => 0,
            "UPI" or "WAMD" => 10,
            "CARD" => 20,
            _ => 100
        };

    private static IEnumerable<DocumentSequence> CreateDefaultDocumentSequences(
        Guid salonId,
        Guid branchId,
        Guid ownerUserId)
    {
        var definitions = new (string DocumentType, string Prefix)[]
        {
            ("CUSTOMER", "CUS"),
            ("EMPLOYEE", "EMP"),
            ("APPOINTMENT", "APT"),
            ("INVOICE", "INV"),
            ("PURCHASE_ORDER", "PO")
        };

        return definitions.Select(definition => new DocumentSequence
        {
            SalonId = salonId,
            BranchId = branchId,
            ScopeType = "BRANCH",
            ScopeId = branchId,
            DocumentType = definition.DocumentType,
            Prefix = definition.Prefix,
            CurrentValue = 0,
            ResetPolicy = "NEVER",
            CreatedByUserId = ownerUserId
        });
    }

    private static string NormalizeCode(string value) =>
        value.Trim().ToUpperInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeEmail(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim().ToLowerInvariant();

    private static string? NormalizeOwnerPhone(
        string? value,
        CountryProfile country)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!CustomerPhoneText.IsPhoneLikeSearch(value))
        {
            throw new InitialSetupValidationException(
                SingleError(
                    nameof(InitializeSalonCommand.OwnerPhone),
                    "Owner phone may contain decimal digits, spaces, one leading +, -, parentheses, periods or slashes only."));
        }

        var minimumLength = country.PhoneMinLength ?? 1;
        var maximumLength = country.PhoneMaxLength ?? 30;
        var countryPrefix = CustomerPhoneText.ExtractAsciiDigits(country.PhoneCountryCode);
        if (countryPrefix.Length == 0 ||
            minimumLength < 1 ||
            maximumLength < minimumLength ||
            maximumLength > 30)
        {
            throw new InitialSetupConfigurationException(
                $"Country '{country.CountryCode}' has invalid phone rules.");
        }

        var digits = CustomerPhoneText.NormalizeSearchDigits(
            value,
            country.PhoneCountryCode,
            maximumLength);

        if (digits.Length < minimumLength || digits.Length > maximumLength)
        {
            throw new InitialSetupValidationException(
                SingleError(
                    nameof(InitializeSalonCommand.OwnerPhone),
                    $"Owner phone must contain {minimumLength} to {maximumLength} local digits for {country.CountryName}."));
        }

        return digits;
    }

    private static IReadOnlyDictionary<string, string[]> SingleError(
        string field,
        string message) =>
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        };
}
