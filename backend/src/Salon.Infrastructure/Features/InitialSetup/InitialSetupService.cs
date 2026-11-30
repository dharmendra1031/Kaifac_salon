using System.Data;
using System.Text.Json;
using Salon.Application.Common.Security;
using Salon.Application.Features.Customers;
using Salon.Application.Features.InitialSetup;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Features.Pos;

namespace Salon.Infrastructure.Features.InitialSetup;

public sealed class InitialSetupService(
    SalonDbContext dbContext,
    IPasswordHasher passwordHasher)
    : IInitialSetupService
{
    private readonly SalonDbContext _dbContext = dbContext;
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

                var permissionRows = await _dbContext.Permissions
                    .AsNoTracking()
                    .Where(item => item.IsActive && item.DeletedAtUtc == null)
                    .OrderBy(item => item.Code)
                    .ToListAsync(cancellationToken);
                var permissions = permissionRows
                    .Where(item => !DeveloperPermissionBoundary.IsReserved(item.Code))
                    .ToList();

                if (permissions.Count == 0)
                {
                    throw new InitialSetupConfigurationException(
                        "Permission catalog is empty. Run the foundation seed before initial setup.");
                }

                var permissionsByCode = permissions.ToDictionary(
                    item => item.Code,
                    StringComparer.OrdinalIgnoreCase);
                var cashierPermissionCodes = new[] { "pos.view", "pos.create_sale", "pos.day_closing_report" };
                var missingCashierPermissions = cashierPermissionCodes
                    .Where(code => !permissionsByCode.ContainsKey(code))
                    .ToArray();
                if (missingCashierPermissions.Length > 0)
                {
                    throw new InitialSetupConfigurationException(
                        $"Required cashier permission(s) are missing: {string.Join(", ", missingCashierPermissions)}. Run the foundation seed before initial setup.");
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

                // SQL Server BIGINT IDENTITY values are created in dependency order.
                var salon = new global::Salon.Domain.Entities.Salon
                {
                    CountryProfileId = country.Id,
                    Code = NormalizeCode(command.SalonCode),
                    Name = command.SalonName.Trim(),
                    BusinessPhone = NormalizeOptional(command.BusinessPhone),
                    BusinessEmail = NormalizeEmail(command.BusinessEmail)
                };
                _dbContext.Salons.Add(salon);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var ownerUser = new AppUser
                {
                    SalonId = salon.Id,
                    FullName = command.OwnerName.Trim(),
                    EmailNormalized = ownerEmail,
                    PhoneNormalized = ownerPhone,
                    PasswordHash = _passwordHasher.Hash(command.Password),
                    UserType = "OWNER"
                };
                _dbContext.AppUsers.Add(ownerUser);
                await _dbContext.SaveChangesAsync(cancellationToken);
                salon.CreatedByUserId = ownerUser.Id;
                ownerUser.CreatedByUserId = ownerUser.Id;

                var salonSettings = new SalonSettings
                {
                    SalonId = salon.Id,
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
                    CreatedByUserId = ownerUser.Id
                };

                var branch = new Branch
                {
                    SalonId = salon.Id,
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
                    CreatedByUserId = ownerUser.Id
                };
                _dbContext.Branches.Add(branch);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var branchSettings = new BranchSettings
                {
                    BranchId = branch.Id,
                    CreatedByUserId = ownerUser.Id
                };

                var ownerRole = new Role
                {
                    SalonId = salon.Id,
                    Code = "OWNER",
                    Name = "Owner",
                    Description = "Full salon-level access for the business owner.",
                    CreatedByUserId = ownerUser.Id
                };
                var cashierRole = new Role
                {
                    SalonId = salon.Id,
                    Code = "CASHIER",
                    Name = "Cashier",
                    Description = "Safe starter role for branch POS billing. Refund, void and manual discount permissions are not included by default.",
                    CreatedByUserId = ownerUser.Id
                };
                _dbContext.Roles.AddRange(ownerRole, cashierRole);
                await _dbContext.SaveChangesAsync(cancellationToken);

                // Every new salon gets the complete standard role catalog.
                var additionalRoles = SetupRoleTemplates.Create(salon.Id, ownerUser.Id, permissionsByCode);
                _dbContext.Roles.AddRange(additionalRoles);

                _dbContext.SalonSettings.Add(salonSettings);
                _dbContext.BranchSettings.Add(branchSettings);

                _dbContext.SalonLanguages.AddRange(
                    enabledLanguages.Select(language => new SalonLanguage
                    {
                        SalonId = salon.Id,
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
                        SalonId = salon.Id,
                        ModuleId = module.Id,
                        IsAllowed = true,
                        CreatedByUserId = ownerUser.Id
                    }));

                _dbContext.SalonModuleSettings.AddRange(
                    modules.Select(module => new SalonModuleSetting
                    {
                        SalonId = salon.Id,
                        ModuleId = module.Id,
                        IsEnabled = module.IsCore,
                        CreatedByUserId = ownerUser.Id
                    }));

                _dbContext.SalonPaymentMethods.AddRange(
                    countryPaymentMethods.Select((paymentMethod, index) => new SalonPaymentMethod
                    {
                        SalonId = salon.Id,
                        PaymentMethodId = paymentMethod.Id,
                        DisplayName = paymentMethod.Name,
                        DisplayOrder = index + 1,
                        IsEnabled = true,
                        CreatedByUserId = ownerUser.Id
                    }));

                _dbContext.RolePermissions.AddRange(
                    permissions.Select(permission => new RolePermission
                    {
                        RoleId = ownerRole.Id,
                        PermissionId = permission.Id
                    }));
                _dbContext.RolePermissions.AddRange(
                    cashierPermissionCodes.Select(code => new RolePermission
                    {
                        RoleId = cashierRole.Id,
                        PermissionId = permissionsByCode[code].Id
                    }));

                _dbContext.UserBranchAccess.Add(new UserBranchAccess
                {
                    UserId = ownerUser.Id,
                    BranchId = branch.Id,
                    IsDefault = true,
                    IsActive = true
                });

                _dbContext.UserRoleAssignments.Add(new UserRoleAssignment
                {
                    UserId = ownerUser.Id,
                    RoleId = ownerRole.Id,
                    SalonId = salon.Id,
                    BranchId = null,
                    ScopeType = "SALON",
                    ScopeId = salon.Id,
                    IsActive = true,
                    CreatedByUserId = ownerUser.Id
                });

                _dbContext.DocumentSequences.AddRange(
                    CreateDefaultDocumentSequences(salon.Id, branch.Id, ownerUser.Id));

                _dbContext.AuditLogs.Add(new AuditLog
                {
                    SalonId = salon.Id,
                    BranchId = branch.Id,
                    UserId = ownerUser.Id,
                    Action = "INITIAL_SETUP_COMPLETED",
                    EntityName = nameof(Salon),
                    EntityId = salon.Id.ToString(),
                    MetadataJson = JsonSerializer.Serialize(new
                    {
                        salon.Code,
                        BranchCode = branch.Code,
                        CountryCode = country.CountryCode,
                        EnabledLanguages = enabledLanguages.Select(item => item.Code).ToArray(),
                        EnabledCoreModules = modules.Where(item => item.IsCore).Select(item => item.Code).ToArray(),
                        StarterRoles = new[] { ownerRole.Code, cashierRole.Code }
                            .Concat(additionalRoles.Select(item => item.Code)).ToArray()
                    })
                });

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new InitializeSalonResult(
                    SalonId: salon.Id,
                    BranchId: branch.Id,
                    OwnerUserId: ownerUser.Id,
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
        var normalizedCountry = countryCode.Trim().ToUpperInvariant();
        if (normalizedCountry is not ("IN" or "KW"))
            return false;

        return PosPaymentMethodPolicy
            .AllowedCodes(normalizedCountry)
            .Contains(code.Trim().ToUpperInvariant());
    }

    private static int PaymentDisplayOrder(string code) =>
        code.ToUpperInvariant() switch
        {
            "CASH" => 0,
            "UPI" or "KNET" => 10,
            "WAMD" => 20,
            "CARD" => 30,
            "VISA" => 40,
            "MASTERCARD" => 50,
            "APPLE_PAY" => 60,
            "NET_BANKING" => 70,
            "WALLET" => 80,
            _ => 100
        };

    private static IEnumerable<DocumentSequence> CreateDefaultDocumentSequences(
        long salonId,
        long branchId,
        long ownerUserId)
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
