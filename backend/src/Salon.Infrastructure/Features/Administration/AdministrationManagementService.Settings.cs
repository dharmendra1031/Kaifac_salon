using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    public async Task<AdministrationSalonSettingsResult> UpdateSalonSettingsAsync(
        UpdateAdministrationSalonSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await EnsureSalonSettingsPermissionsAsync(scope, cancellationToken);
        ValidateSalonSettingsIntegrity(command);
        ValidateTimeZone(command.TimeZoneId);

        var languageEnabled = await _dbContext.SalonLanguages.AsNoTracking().AnyAsync(
            item => item.SalonId == scope.SalonId &&
                    item.IsEnabled &&
                    item.Language.Code == command.DefaultLanguageCode.Trim().ToLower(),
            cancellationToken);
        if (!languageEnabled)
            throw Validation("defaultLanguageCode", "Select an enabled salon language.");

        var settings = await _dbContext.SalonSettings.SingleOrDefaultAsync(
            item => item.SalonId == scope.SalonId,
            cancellationToken)
            ?? throw new AdministrationConflictException("Salon settings are not configured.");
        var salon = await _dbContext.Salons.SingleAsync(
            item => item.Id == scope.SalonId,
            cancellationToken);

        EnsureVersion(settings.VersionNumber, command.VersionNumber);
        SetOriginalVersion(settings, command.VersionNumber);
        salon.LogoUrl = NormalizeSalonLogoUrl(command.LogoUrl, scope.SalonId);
        settings.CurrencyCode = command.CurrencyCode.Trim().ToUpperInvariant();
        settings.CurrencySymbol = NormalizeRequired(command.CurrencySymbol);
        settings.CurrencyDecimalDigits = command.CurrencyDecimalDigits;
        settings.TimeZoneId = NormalizeRequired(command.TimeZoneId);
        settings.DefaultLanguageCode = command.DefaultLanguageCode.Trim().ToLowerInvariant();
        settings.DateFormat = NormalizeRequired(command.DateFormat);
        settings.TimeFormat = NormalizeRequired(command.TimeFormat);
        settings.WeekStartDay = command.WeekStartDay;
        settings.FiscalYearStartMonth = command.FiscalYearStartMonth;
        settings.FiscalYearStartDay = command.FiscalYearStartDay;
        settings.InvoiceRoundingMode = command.InvoiceRoundingMode.Trim().ToUpperInvariant();
        settings.InvoiceRoundingDecimalDigits = command.InvoiceRoundingDecimalDigits;
        settings.IsTaxEnabled = command.IsTaxEnabled;
        settings.PricesIncludeTax = command.PricesIncludeTax;
        settings.UpdatedByUserId = scope.UserId;

        AddAudit(scope, scope.BranchId, "SALON_SETTINGS_UPDATED", nameof(SalonSettings), settings.Id,
            new { settings.CurrencyCode, settings.TimeZoneId, settings.IsTaxEnabled });
        await SaveWithHandlingAsync(cancellationToken);
        return MapSalonSettings(settings, salon.LogoUrl);
    }

    private static string? NormalizeSalonLogoUrl(string? value, long salonId)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var path = Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri)
            ? uri.AbsolutePath
            : value.Trim();
        path = Uri.UnescapeDataString(path);
        var pattern = $@"^/uploads/{salonId}/salon/[A-Za-z0-9_-]+\.(png|jpe?g)$";
        if (path.Length > 500 ||
            !Regex.IsMatch(path, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            throw Validation("logoUrl", "Upload a PNG or JPEG salon logo for this salon.");

        return path;
    }

    public async Task<IReadOnlyCollection<AdministrationLanguageResult>> UpdateLanguagesAsync(
        UpdateAdministrationLanguagesCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.LanguagesManage, cancellationToken);

        var enabledCodes = command.EnabledLanguageCodes
            .Select(item => item.Trim().ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        await EnsureLanguagesCanBeUpdatedAsync(scope, enabledCodes, cancellationToken);

        var languages = await _dbContext.Languages
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);
        if (!enabledCodes.IsSubsetOf(
                languages.Select(item => item.Code).ToHashSet(StringComparer.OrdinalIgnoreCase)))
        {
            throw Validation("enabledLanguageCodes", "One or more selected languages are not available.");
        }

        var existing = await _dbContext.SalonLanguages
            .Where(item => item.SalonId == scope.SalonId)
            .ToListAsync(cancellationToken);
        if (existing.Any(item => item.IsRequired && !enabledCodes.Contains(
                languages.Single(language => language.Id == item.LanguageId).Code)))
        {
            throw new AdministrationConflictException("Required salon languages cannot be disabled.");
        }

        foreach (var language in languages)
        {
            var item = existing.SingleOrDefault(value => value.LanguageId == language.Id);
            if (item is null)
            {
                item = new SalonLanguage
                {
                    SalonId = scope.SalonId,
                    LanguageId = language.Id
                };
                _dbContext.SalonLanguages.Add(item);
            }
            item.IsEnabled = enabledCodes.Contains(language.Code);
            item.IsDefault = string.Equals(
                language.Code,
                command.DefaultLanguageCode.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        var settings = await _dbContext.SalonSettings.SingleAsync(
            item => item.SalonId == scope.SalonId,
            cancellationToken);
        settings.DefaultLanguageCode = command.DefaultLanguageCode.Trim().ToLowerInvariant();
        settings.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId, "SALON_LANGUAGES_UPDATED", nameof(SalonLanguage), scope.SalonId,
            new { DefaultLanguage = settings.DefaultLanguageCode, EnabledLanguages = enabledCodes.Order().ToArray() });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetLanguagesAsync(scope.SalonId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AdministrationPaymentMethodResult>> UpdatePaymentMethodsAsync(
        UpdateAdministrationPaymentMethodsCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.PaymentsManage, cancellationToken);
        var countryCode = await _dbContext.SalonSettings
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId)
            .Select(item => item.CountryCode)
            .SingleAsync(cancellationToken);
        var methods = await _dbContext.SalonPaymentMethods
            .Include(item => item.PaymentMethod)
            .Where(item => item.SalonId == scope.SalonId)
            .ToListAsync(cancellationToken);
        var byId = methods.ToDictionary(item => item.PaymentMethodId);
        var requestedCatalogIds = command.PaymentMethods
            .Select(item => item.PaymentMethodId)
            .Distinct()
            .ToArray();
        var allowedCatalog = (await _dbContext.PaymentMethodCatalog
                .AsNoTracking()
                .Where(item =>
                    requestedCatalogIds.Contains(item.Id) &&
                    item.IsActive &&
                    item.DeletedAtUtc == null)
                .ToListAsync(cancellationToken))
            .Where(item => PaymentMethodSupportsCountry(item.SupportedCountryCodesJson, countryCode))
            .ToDictionary(item => item.Id);
        if (command.PaymentMethods.Any(item =>
                !byId.ContainsKey(item.PaymentMethodId) &&
                !allowedCatalog.ContainsKey(item.PaymentMethodId)))
        {
            throw Validation(
                "paymentMethods",
                "One or more payment methods are not available for this salon country.");
        }

        // POS workspace refuses to open when no effective salon payment method is enabled.
        // Protect that runtime invariant here so an administrator cannot save an unusable billing setup.
        var requestedById = command.PaymentMethods.ToDictionary(item => item.PaymentMethodId);
        var hasEnabledMethodAfterUpdate =
            methods.Any(method =>
                requestedById.TryGetValue(method.PaymentMethodId, out var input)
                    ? input.IsEnabled
                    : method.IsEnabled) ||
            command.PaymentMethods.Any(input =>
                !byId.ContainsKey(input.PaymentMethodId) && input.IsEnabled);
        if (!hasEnabledMethodAfterUpdate)
        {
            throw Validation(
                "paymentMethods",
                "Enable at least one payment method before saving POS payment settings.");
        }

        foreach (var input in command.PaymentMethods)
        {
            if (!byId.TryGetValue(input.PaymentMethodId, out var method))
            {
                if (input.VersionNumber != 0)
                    throw new AdministrationConcurrencyException();

                method = new SalonPaymentMethod
                {
                    SalonId = scope.SalonId,
                    PaymentMethodId = input.PaymentMethodId,
                    DisplayName = NormalizeRequired(input.DisplayName),
                    DisplayOrder = input.DisplayOrder,
                    IsEnabled = input.IsEnabled,
                    ProviderCode = NormalizeOptional(input.ProviderCode),
                    SecretReference = NormalizeOptional(input.SecretReference),
                    CreatedByUserId = scope.UserId
                };
                _dbContext.SalonPaymentMethods.Add(method);
                byId[input.PaymentMethodId] = method;
                continue;
            }

            if (input.VersionNumber < 1)
                throw new AdministrationConcurrencyException();

            EnsureVersion(method.VersionNumber, input.VersionNumber);
            SetOriginalVersion(method, input.VersionNumber);
            method.DisplayName = NormalizeRequired(input.DisplayName);
            method.DisplayOrder = input.DisplayOrder;
            method.IsEnabled = input.IsEnabled;
            method.ProviderCode = NormalizeOptional(input.ProviderCode);
            method.SecretReference = NormalizeOptional(input.SecretReference);
            method.UpdatedByUserId = scope.UserId;
        }

        AddAudit(scope, scope.BranchId, "PAYMENT_METHODS_UPDATED", nameof(SalonPaymentMethod), scope.SalonId,
            new { Count = command.PaymentMethods.Count, Enabled = command.PaymentMethods.Count(item => item.IsEnabled) });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetPaymentMethodsAsync(scope.SalonId, cancellationToken);
    }
}
