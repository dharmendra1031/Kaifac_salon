using System.Net.Mail;
using System.Text.RegularExpressions;
using Salon.Application.Features.Customers;

namespace Salon.Application.Features.Administration;

public static partial class AdministrationValidators
{
    private static readonly IReadOnlySet<string> UserTypes = new HashSet<string>(
        ["BRANCH_MANAGER", "RECEPTIONIST", "EMPLOYEE", "ADMIN"],
        StringComparer.OrdinalIgnoreCase);

    public static void ValidateAndThrow(CreateAdministrationBranchCommand command) =>
        ThrowIfInvalid(ValidateBranch(command.Code, command.Name, command.PosNo, command.Phone, command.Email,
            command.AddressLine1, command.AddressLine2, command.Locality,
            command.AdministrativeArea, command.PostalCode, command.TimeZoneId, command.MonthlySalesTarget, null));

    public static void ValidateAndThrow(UpdateAdministrationBranchCommand command) =>
        ThrowIfInvalid(ValidateBranch(command.Code, command.Name, command.PosNo, command.Phone, command.Email,
            command.AddressLine1, command.AddressLine2, command.Locality,
            command.AdministrativeArea, command.PostalCode, command.TimeZoneId, command.MonthlySalesTarget, command.VersionNumber));

    public static void ValidateAndThrow(ChangeAdministrationBranchStatusCommand command) =>
        ThrowIfInvalid(ValidateVersion(command.VersionNumber));

    public static void ValidateAndThrow(CreateAdministrationRoleCommand command) =>
        ThrowIfInvalid(ValidateRole(command.Code, command.Name, command.Description, command.PermissionIds, null));

    public static void ValidateAndThrow(UpdateAdministrationRoleCommand command) =>
        ThrowIfInvalid(ValidateRole("UPDATE", command.Name, command.Description, command.PermissionIds, command.VersionNumber));

    public static void ValidateAndThrow(ChangeAdministrationRoleStatusCommand command) =>
        ThrowIfInvalid(ValidateVersion(command.VersionNumber));

    public static void ValidateAndThrow(CreateAdministrationUserCommand command) =>
        ThrowIfInvalid(ValidateUser(command.FullName, command.Email, command.Phone, command.UserType,
            command.Password, true, command.Branches, command.Roles, null));

    public static void ValidateAndThrow(UpdateAdministrationUserCommand command) =>
        ThrowIfInvalid(ValidateUser(command.FullName, command.Email, command.Phone, command.UserType,
            command.NewPassword, false, command.Branches, command.Roles, command.VersionNumber));

    public static void ValidateAndThrow(ChangeAdministrationUserStatusCommand command) =>
        ThrowIfInvalid(ValidateVersion(command.VersionNumber));

    public static void ValidateAndThrow(UpdateAdministrationSalonSettingsCommand command)
    {
        var errors = ValidateVersion(command.VersionNumber);
        Required(command.CurrencyCode, nameof(command.CurrencyCode), "Currency code", 3, errors);
        Required(command.CurrencySymbol, nameof(command.CurrencySymbol), "Currency symbol", 12, errors);
        Required(command.TimeZoneId, nameof(command.TimeZoneId), "Timezone", 100, errors);
        Required(command.DefaultLanguageCode, nameof(command.DefaultLanguageCode), "Default language", 10, errors);
        Required(command.DateFormat, nameof(command.DateFormat), "Date format", 40, errors);
        Required(command.TimeFormat, nameof(command.TimeFormat), "Time format", 40, errors);
        Required(command.InvoiceRoundingMode, nameof(command.InvoiceRoundingMode), "Invoice rounding mode", 30, errors);

        if (command.CurrencyDecimalDigits is < 0 or > 4)
            errors[nameof(command.CurrencyDecimalDigits)] = ["Currency decimal digits must be between 0 and 4."];
        if (command.InvoiceRoundingDecimalDigits is < 0 or > 4)
            errors[nameof(command.InvoiceRoundingDecimalDigits)] = ["Rounding decimal digits must be between 0 and 4."];
        if (command.WeekStartDay is < 0 or > 6)
            errors[nameof(command.WeekStartDay)] = ["Week start day must be between 0 and 6."];
        if (command.FiscalYearStartMonth is < 1 or > 12)
            errors[nameof(command.FiscalYearStartMonth)] = ["Fiscal year month must be between 1 and 12."];
        if (command.FiscalYearStartDay is < 1 or > 31)
            errors[nameof(command.FiscalYearStartDay)] = ["Fiscal year day must be between 1 and 31."];
        if (command.PricesIncludeTax && !command.IsTaxEnabled)
            errors[nameof(command.PricesIncludeTax)] = ["Prices cannot include tax when tax is disabled."];

        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(UpdateAdministrationLanguagesCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        Required(command.DefaultLanguageCode, nameof(command.DefaultLanguageCode), "Default language", 10, errors);

        var enabled = (command.EnabledLanguageCodes ?? Array.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim().ToLowerInvariant())
            .ToArray();

        if (enabled.Length == 0)
            errors[nameof(command.EnabledLanguageCodes)] = ["Enable at least one language."];
        else if (enabled.Distinct(StringComparer.OrdinalIgnoreCase).Count() != enabled.Length)
            errors[nameof(command.EnabledLanguageCodes)] = ["Enabled languages cannot contain duplicates."];
        else if (!string.IsNullOrWhiteSpace(command.DefaultLanguageCode) &&
                 !enabled.Contains(command.DefaultLanguageCode.Trim(), StringComparer.OrdinalIgnoreCase))
            errors[nameof(command.DefaultLanguageCode)] = ["The default language must be enabled."];

        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(UpdateAdministrationPaymentMethodsCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var methods = command.PaymentMethods ?? Array.Empty<AdministrationPaymentMethodInput>();

        if (methods.Count == 0)
            errors[nameof(command.PaymentMethods)] = ["At least one payment method is required."];

        var nonNullMethods = methods.Where(item => item is not null).ToArray();
        if (nonNullMethods.Length != methods.Count)
            errors[nameof(command.PaymentMethods)] = ["Payment methods cannot contain null entries."];
        else if (nonNullMethods.Select(item => item.PaymentMethodId).Distinct().Count() != nonNullMethods.Length)
            errors[nameof(command.PaymentMethods)] = ["Payment methods cannot contain duplicates."];

        foreach (var item in nonNullMethods)
        {
            if (item.PaymentMethodId == 0)
                errors[nameof(item.PaymentMethodId)] = ["A valid payment method is required."];
            Required(item.DisplayName, nameof(item.DisplayName), "Payment display name", 120, errors);
            Optional(item.ProviderCode, nameof(item.ProviderCode), "Provider code", 80, errors);
            Optional(item.SecretReference, nameof(item.SecretReference), "Secret reference", 250, errors);
            if (item.DisplayOrder is < 0 or > 9999)
                errors[nameof(item.DisplayOrder)] = ["Payment display order must be between 0 and 9999."];
            if (item.VersionNumber < 0)
                errors[nameof(item.VersionNumber)] = ["Payment method version cannot be negative."];
        }

        ThrowIfInvalid(errors);
    }

    private static Dictionary<string, string[]> ValidateBranch(
        string? code, string? name, int posNo, string? phone, string? email, string? addressLine1,
        string? addressLine2, string? locality, string? administrativeArea,
        string? postalCode, string? timeZoneId, decimal? monthlySalesTarget, long? version)
    {
        var errors = version.HasValue ? ValidateVersion(version.Value) : new(StringComparer.OrdinalIgnoreCase);
        Required(code, nameof(code), "Branch code", 50, errors);
        if (!string.IsNullOrWhiteSpace(code) && !BusinessCodePattern().IsMatch(code.Trim()))
            errors[nameof(code)] = ["Branch code may contain letters, numbers, hyphens, and underscores only."];
        Required(name, nameof(name), "Branch name", 160, errors);
        if (posNo < 1 || posNo > 999999)
            errors[nameof(posNo)] = ["POS number must be between 1 and 999999."];
        Optional(phone, nameof(phone), "Phone", 40, errors);
        ValidatePhone(phone, nameof(phone), errors);
        ValidateEmail(email, nameof(email), errors);
        Optional(addressLine1, nameof(addressLine1), "Address line 1", 250, errors);
        Optional(addressLine2, nameof(addressLine2), "Address line 2", 250, errors);
        Optional(locality, nameof(locality), "Locality", 120, errors);
        Optional(administrativeArea, nameof(administrativeArea), "Administrative area", 120, errors);
        Optional(postalCode, nameof(postalCode), "Postal code", 20, errors);
        Optional(timeZoneId, nameof(timeZoneId), "Timezone", 100, errors);
        if (monthlySalesTarget.HasValue &&
            (monthlySalesTarget < 0m || monthlySalesTarget > 999999999999999m ||
             decimal.Round(monthlySalesTarget.Value, 3) != monthlySalesTarget.Value))
            errors[nameof(monthlySalesTarget)] = ["Monthly sales target must be a non-negative KWD amount with up to three decimal places."];
        return errors;
    }

    private static Dictionary<string, string[]> ValidateRole(
        string? code, string? name, string? description,
        IReadOnlyCollection<long>? permissionIds, long? version)
    {
        var errors = version.HasValue ? ValidateVersion(version.Value) : new(StringComparer.OrdinalIgnoreCase);
        Required(code, nameof(code), "Role code", 80, errors);
        if (!string.Equals(code, "UPDATE", StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(code) && !NumericCodePattern().IsMatch(code.Trim()))
            errors[nameof(code)] = ["Role code must contain digits only."];
        Required(name, nameof(name), "Role name", 120, errors);
        Optional(description, nameof(description), "Description", 500, errors);

        if (permissionIds is null || permissionIds.Count == 0)
            errors[nameof(permissionIds)] = ["Select at least one permission."];
        else if (permissionIds.Any(id => id == 0) || permissionIds.Distinct().Count() != permissionIds.Count)
            errors[nameof(permissionIds)] = ["Permissions must be unique valid identifiers."];

        return errors;
    }

    private static Dictionary<string, string[]> ValidateUser(
        string? fullName, string? email, string? phone, string? userType,
        string? password, bool passwordRequired,
        IReadOnlyCollection<AdministrationUserBranchInput>? branches,
        IReadOnlyCollection<AdministrationUserRoleInput>? roles,
        long? version)
    {
        var errors = version.HasValue ? ValidateVersion(version.Value) : new(StringComparer.OrdinalIgnoreCase);
        Required(fullName, nameof(fullName), "Full name", 160, errors);
        ValidateEmail(email, nameof(email), errors);
        Optional(phone, nameof(phone), "Phone", 40, errors);
        ValidatePhone(phone, nameof(phone), errors);
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
            errors[nameof(email)] = ["Provide an email address or phone number."];
        if (string.IsNullOrWhiteSpace(userType) || !UserTypes.Contains(userType.Trim()))
            errors[nameof(userType)] = ["User type must be ADMIN, BRANCH_MANAGER, RECEPTIONIST or EMPLOYEE."];

        if (passwordRequired || !string.IsNullOrEmpty(password))
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length is < 10 or > 200)
                errors[nameof(password)] = ["Password must contain between 10 and 200 characters."];
        }

        var branchItems = branches?.Where(item => item is not null).ToArray()
            ?? Array.Empty<AdministrationUserBranchInput>();
        if (branches is null || branchItems.Length == 0)
            errors[nameof(branches)] = ["Assign at least one branch."];
        else if (branchItems.Length != branches.Count)
            errors[nameof(branches)] = ["Branch assignments cannot contain null entries."];
        else if (branchItems.Any(item => item.BranchId == 0) ||
                 branchItems.Select(item => item.BranchId).Distinct().Count() != branchItems.Length)
            errors[nameof(branches)] = ["Branch assignments must be unique valid identifiers."];
        else if (branchItems.Count(item => item.IsDefault) != 1)
            errors[nameof(branches)] = ["Exactly one active default branch is required."];

        var roleItems = roles?.Where(item => item is not null).ToArray()
            ?? Array.Empty<AdministrationUserRoleInput>();
        if (roles is null || roleItems.Length == 0)
        {
            errors[nameof(roles)] = ["Assign at least one role."];
        }
        else if (roleItems.Length != roles.Count)
        {
            errors[nameof(roles)] = ["Role assignments cannot contain null entries."];
        }
        else
        {
            var hasInvalidScope = roleItems.Any(item =>
                string.IsNullOrWhiteSpace(item.ScopeType) ||
                !string.Equals(item.ScopeType, AdministrationScopeTypes.Salon, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(item.ScopeType, AdministrationScopeTypes.Branch, StringComparison.OrdinalIgnoreCase));
            if (hasInvalidScope)
                errors[nameof(roles)] = ["Role scope must be SALON or BRANCH."];

            var keys = roleItems.Select(item =>
                $"{item.RoleId}|{item.ScopeType?.Trim().ToUpperInvariant() ?? string.Empty}|{item.BranchId}").ToArray();
            if (roleItems.Any(item => item.RoleId == 0) ||
                keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() != keys.Length)
                errors[nameof(roles)] = ["Role assignments must be unique valid identifiers."];

            if (roleItems.Any(item =>
                    string.Equals(item.ScopeType, AdministrationScopeTypes.Salon, StringComparison.OrdinalIgnoreCase) && item.BranchId.HasValue ||
                    string.Equals(item.ScopeType, AdministrationScopeTypes.Branch, StringComparison.OrdinalIgnoreCase) && !item.BranchId.HasValue))
                errors[nameof(roles)] = ["SALON roles cannot have a branch and BRANCH roles require one."];
        }

        if (!errors.ContainsKey(nameof(branches)) && !errors.ContainsKey(nameof(roles)))
        {
            var hasSalonRole = roleItems.Any(item =>
                string.Equals(item.ScopeType, AdministrationScopeTypes.Salon, StringComparison.OrdinalIgnoreCase));
            if (!hasSalonRole)
            {
                var coveredBranchIds = roleItems
                    .Where(item =>
                        string.Equals(item.ScopeType, AdministrationScopeTypes.Branch, StringComparison.OrdinalIgnoreCase) &&
                        item.BranchId.HasValue)
                    .Select(item => item.BranchId!.Value)
                    .ToHashSet();
                var hasUncoveredBranch = branchItems.Any(item => !coveredBranchIds.Contains(item.BranchId));
                if (hasUncoveredBranch)
                {
                    errors[nameof(CreateAdministrationUserCommand.Roles)] =
                        ["Assign a branch-scoped role for every selected branch or use a salon-scoped role."];
                }
            }
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateVersion(long version)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (version < 1) errors[nameof(version)] = ["A valid record version is required."];
        return errors;
    }

    private static void Required(string? value, string field, string display, int max, IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0) errors[field] = [$"{display} is required."];
        else if (normalized.Length > max) errors[field] = [$"{display} cannot exceed {max} characters."];
    }

    private static void Optional(string? value, string field, string display, int max, IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > max)
            errors[field] = [$"{display} cannot exceed {max} characters."];
    }

    private static void ValidatePhone(string? value, string field, IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && !CustomerPhoneText.IsPhoneLikeSearch(value))
            errors[field] = ["Enter a valid phone number."];
    }

    private static void ValidateEmail(string? value, string field, IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var normalized = value.Trim();
        if (normalized.Length > 254 || !MailAddress.TryCreate(normalized, out var parsed) ||
            !string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase))
            errors[field] = ["Enter a valid email address."];
    }

    private static void ThrowIfInvalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new AdministrationValidationException(errors);
    }

    [GeneratedRegex("^[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex NumericCodePattern();

    [GeneratedRegex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex BusinessCodePattern();
}
