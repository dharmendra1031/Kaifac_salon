using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Salon.Application.Features.InitialSetup;

public static partial class InitializeSalonCommandValidator
{
    public static void ValidateAndThrow(InitializeSalonCommand command)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        ValidateRequired(errors, nameof(command.CountryCode), command.CountryCode, 2);
        ValidateRequired(errors, nameof(command.SalonCode), command.SalonCode, 50);
        ValidateRequired(errors, nameof(command.SalonName), command.SalonName, 160);
        ValidateRequired(errors, nameof(command.BranchCode), command.BranchCode, 50);
        ValidateRequired(errors, nameof(command.BranchName), command.BranchName, 160);
        ValidateRequired(errors, nameof(command.OwnerName), command.OwnerName, 160);
        ValidateRequired(errors, nameof(command.Password), command.Password, 128);

        ValidateOptionalPhone(errors, nameof(command.BusinessPhone), command.BusinessPhone);
        ValidateOptionalEmail(errors, nameof(command.BusinessEmail), command.BusinessEmail);
        ValidateOptionalPhone(errors, nameof(command.BranchPhone), command.BranchPhone);
        ValidateOptionalEmail(errors, nameof(command.BranchEmail), command.BranchEmail);
        ValidateOptionalLength(errors, nameof(command.AddressLine1), command.AddressLine1, 250);
        ValidateOptionalLength(errors, nameof(command.AddressLine2), command.AddressLine2, 250);
        ValidateOptionalLength(errors, nameof(command.Locality), command.Locality, 120);
        ValidateOptionalLength(errors, nameof(command.AdministrativeArea), command.AdministrativeArea, 120);
        ValidateOptionalLength(errors, nameof(command.PostalCode), command.PostalCode, 20);
        ValidateOptionalEmail(errors, nameof(command.OwnerEmail), command.OwnerEmail);
        ValidateOptionalPhone(errors, nameof(command.OwnerPhone), command.OwnerPhone);

        ValidateCountryPhoneLength(errors, nameof(command.BusinessPhone), command.BusinessPhone, command.CountryCode);
        ValidateCountryPhoneLength(errors, nameof(command.BranchPhone), command.BranchPhone, command.CountryCode);
        ValidateCountryPhoneLength(errors, nameof(command.OwnerPhone), command.OwnerPhone, command.CountryCode);

        ValidateCode(errors, nameof(command.CountryCode), command.CountryCode, 2, countryCode: true);
        ValidateCode(errors, nameof(command.SalonCode), command.SalonCode, 50, countryCode: false);
        ValidateCode(errors, nameof(command.BranchCode), command.BranchCode, 50, countryCode: false);
        ValidatePassword(errors, command.Password);

        if (string.IsNullOrWhiteSpace(command.OwnerEmail) &&
            string.IsNullOrWhiteSpace(command.OwnerPhone))
        {
            AddError(
                errors,
                nameof(command.OwnerEmail),
                "Owner email or owner phone is required for login.");
        }

        if (command.EnabledLanguageCodes is not null)
        {
            var duplicateLanguage = command.EnabledLanguageCodes
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .GroupBy(code => code.Trim(), StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(group => group.Count() > 1);

            if (duplicateLanguage is not null)
            {
                AddError(
                    errors,
                    nameof(command.EnabledLanguageCodes),
                    $"Language code '{duplicateLanguage.Key}' is duplicated.");
            }

            foreach (var languageCode in command.EnabledLanguageCodes)
            {
                if (string.IsNullOrWhiteSpace(languageCode) ||
                    languageCode.Trim().Length > 10 ||
                    !LanguageCodePattern().IsMatch(languageCode.Trim()))
                {
                    AddError(
                        errors,
                        nameof(command.EnabledLanguageCodes),
                        "Every enabled language code must contain 2 to 10 letters or hyphens.");
                    break;
                }
            }

            var normalizedCountryCode = command.CountryCode?.Trim().ToUpperInvariant();
            var countryLanguages = normalizedCountryCode switch
            {
                "KW" => new HashSet<string>(["ar", "en"], StringComparer.OrdinalIgnoreCase),
                "IN" => new HashSet<string>(["en", "hi"], StringComparer.OrdinalIgnoreCase),
                _ => null
            };
            if (countryLanguages is not null)
            {
                var unsupportedLanguage = command.EnabledLanguageCodes
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .Select(code => code.Trim())
                    .FirstOrDefault(code => !countryLanguages.Contains(code));
                if (unsupportedLanguage is not null)
                {
                    AddError(
                        errors,
                        nameof(command.EnabledLanguageCodes),
                        $"Language code '{unsupportedLanguage}' is not supported for country '{normalizedCountryCode}'.");
                }
            }
        }

        if (errors.Count == 0)
        {
            return;
        }

        throw new InitialSetupValidationException(
            errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                StringComparer.OrdinalIgnoreCase));
    }

    private static void ValidateRequired(
        IDictionary<string, List<string>> errors,
        string field,
        string? value,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            AddError(errors, field, $"{field} is required.");
            return;
        }

        if (value.Trim().Length > maxLength)
        {
            AddError(errors, field, $"{field} cannot exceed {maxLength} characters.");
        }
    }

    private static void ValidateOptionalLength(
        IDictionary<string, List<string>> errors,
        string field,
        string? value,
        int maxLength)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > maxLength)
        {
            AddError(errors, field, $"{field} cannot exceed {maxLength} characters.");
        }
    }

    private static void ValidateOptionalPhone(
        IDictionary<string, List<string>> errors,
        string field,
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var normalized = value.Trim();
        if (normalized.Length > 30 || !PhonePattern().IsMatch(normalized))
        {
            AddError(
                errors,
                field,
                $"{field} may contain decimal digits, spaces, one leading +, -, parentheses, periods or slashes only.");
        }
    }

    private static void ValidateCountryPhoneLength(
        IDictionary<string, List<string>> errors,
        string field,
        string? value,
        string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(value) || !PhonePattern().IsMatch(value.Trim()))
        {
            return;
        }

        var rules = countryCode?.Trim().ToUpperInvariant() switch
        {
            "KW" => (Prefix: "965", LocalDigits: 8),
            "IN" => (Prefix: "91", LocalDigits: 10),
            _ => (Prefix: string.Empty, LocalDigits: 0)
        };
        if (rules.LocalDigits == 0)
        {
            return;
        }

        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == rules.Prefix.Length + rules.LocalDigits &&
            digits.StartsWith(rules.Prefix, StringComparison.Ordinal))
        {
            digits = digits[rules.Prefix.Length..];
        }

        if (digits.Length != rules.LocalDigits)
        {
            AddError(
                errors,
                field,
                $"{field} must contain {rules.LocalDigits} local digits for country '{countryCode!.Trim().ToUpperInvariant()}'.");
        }
    }

    private static void ValidateOptionalEmail(
        IDictionary<string, List<string>> errors,
        string field,
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (value.Trim().Length > 254 || !MailAddress.TryCreate(value.Trim(), out _))
        {
            AddError(errors, field, $"{field} must be a valid email address.");
        }
    }

    private static void ValidateCode(
        IDictionary<string, List<string>> errors,
        string field,
        string? value,
        int maxLength,
        bool countryCode)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            return;
        }

        var normalized = value.Trim().ToUpperInvariant();
        var isValid = countryCode
            ? CountryCodePattern().IsMatch(normalized)
            : BusinessCodePattern().IsMatch(normalized);

        if (!isValid)
        {
            AddError(
                errors,
                field,
                countryCode
                    ? $"{field} must contain exactly two letters."
                    : $"{field} may contain only letters, numbers, hyphens, and underscores.");
        }
    }

    private static void ValidatePassword(
        IDictionary<string, List<string>> errors,
        string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return;
        }

        if (password.Length < 10)
        {
            AddError(errors, nameof(InitializeSalonCommand.Password), "Password must be at least 10 characters.");
        }

        if (!password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) ||
            password.All(char.IsLetterOrDigit))
        {
            AddError(
                errors,
                nameof(InitializeSalonCommand.Password),
                "Password must include uppercase, lowercase, number, and special characters.");
        }
    }

    private static void AddError(
        IDictionary<string, List<string>> errors,
        string field,
        string message)
    {
        if (!errors.TryGetValue(field, out var fieldErrors))
        {
            fieldErrors = [];
            errors[field] = fieldErrors;
        }

        fieldErrors.Add(message);
    }

    [GeneratedRegex("^[A-Z]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex CountryCodePattern();

    [GeneratedRegex("^[A-Z0-9][A-Z0-9_-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex BusinessCodePattern();

    [GeneratedRegex("^[A-Za-z]{2,8}(?:-[A-Za-z]{2,8})?$", RegexOptions.CultureInvariant)]
    private static partial Regex LanguageCodePattern();

    [GeneratedRegex("^\\+?[0-9\\s().\\-/]+$", RegexOptions.CultureInvariant)]
    private static partial Regex PhonePattern();
}
