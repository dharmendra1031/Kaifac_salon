using System.Net.Mail;

namespace KaifacSalon.Application.Features.Customers;

public static class CustomerManagementValidators
{
    public const int MaximumSearchLength = 100;
    public const int MaximumPageSize = 100;

    public static void ValidateAndThrow(CreateCustomerCommand command) =>
        ThrowIfInvalid(ValidateCustomer(
            command.FullName,
            command.Mobile,
            command.WhatsApp,
            command.Email,
            command.Gender,
            command.DateOfBirth,
            command.PreferredLanguageCode,
            command.AddressLine1,
            command.AddressLine2,
            command.Locality,
            command.AdministrativeArea,
            command.PostalCode,
            command.Notes,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateCustomerCommand command) =>
        ThrowIfInvalid(ValidateCustomer(
            command.FullName,
            command.Mobile,
            command.WhatsApp,
            command.Email,
            command.Gender,
            command.DateOfBirth,
            command.PreferredLanguageCode,
            command.AddressLine1,
            command.AddressLine2,
            command.Locality,
            command.AdministrativeArea,
            command.PostalCode,
            command.Notes,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeCustomerStatusCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateVersion(command.VersionNumber, errors);
        ThrowIfInvalid(errors);
    }

    public static void ValidateListRequestAndThrow(
        int page,
        int pageSize,
        int? birthdayMonth,
        string? search)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (page < 1)
        {
            errors[nameof(page)] = ["Page must be at least 1."];
        }

        if (pageSize is < 1 or > MaximumPageSize)
        {
            errors[nameof(pageSize)] = [$"Page size must be between 1 and {MaximumPageSize}."];
        }

        if (birthdayMonth is < 1 or > 12)
        {
            errors[nameof(birthdayMonth)] = ["Birthday month must be between 1 and 12."];
        }

        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length > MaximumSearchLength)
        {
            errors[nameof(search)] = [$"Search cannot exceed {MaximumSearchLength} characters."];
        }

        ThrowIfInvalid(errors);
    }

    private static Dictionary<string, string[]> ValidateCustomer(
        string fullName,
        string mobile,
        string? whatsApp,
        string? email,
        string? gender,
        DateOnly? dateOfBirth,
        string? preferredLanguageCode,
        string? addressLine1,
        string? addressLine2,
        string? locality,
        string? administrativeArea,
        string? postalCode,
        string? notes,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        ValidateRequiredText(fullName, nameof(fullName), "Full name", 160, errors);
        ValidateRequiredText(mobile, nameof(mobile), "Mobile number", 40, errors);
        ValidateOptionalText(whatsApp, nameof(whatsApp), "WhatsApp number", 40, errors);
        ValidateEmail(email, errors);
        ValidateGender(gender, errors);
        ValidateDateOfBirth(dateOfBirth, errors);
        ValidateOptionalText(preferredLanguageCode, nameof(preferredLanguageCode), "Preferred language", 10, errors);
        ValidateOptionalText(addressLine1, nameof(addressLine1), "Address line 1", 250, errors);
        ValidateOptionalText(addressLine2, nameof(addressLine2), "Address line 2", 250, errors);
        ValidateOptionalText(locality, nameof(locality), "Locality", 120, errors);
        ValidateOptionalText(administrativeArea, nameof(administrativeArea), "Administrative area", 120, errors);
        ValidateOptionalText(postalCode, nameof(postalCode), "Postal code", 30, errors);
        ValidateOptionalText(notes, nameof(notes), "Notes", 2000, errors);

        if (versionNumber is long version)
        {
            ValidateVersion(version, errors);
        }

        return errors;
    }

    private static void ValidateEmail(
        string? email,
        IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        var normalized = email.Trim();
        if (normalized.Length > 254)
        {
            errors[nameof(email)] = ["Email cannot exceed 254 characters."];
            return;
        }

        if (!MailAddress.TryCreate(normalized, out var parsed) ||
            !string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase))
        {
            errors[nameof(email)] = ["Enter a valid email address."];
        }
    }

    private static void ValidateGender(
        string? gender,
        IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(gender))
        {
            return;
        }

        if (!CustomerGenderCodes.All.Contains(gender.Trim()))
        {
            errors[nameof(gender)] =
            [
                "Gender must be MALE, FEMALE, OTHER or PREFER_NOT_TO_SAY."
            ];
        }
    }

    private static void ValidateDateOfBirth(
        DateOnly? dateOfBirth,
        IDictionary<string, string[]> errors)
    {
        if (dateOfBirth is null)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (dateOfBirth > today)
        {
            errors[nameof(dateOfBirth)] = ["Date of birth cannot be in the future."];
        }
        else if (dateOfBirth < today.AddYears(-120))
        {
            errors[nameof(dateOfBirth)] = ["Date of birth cannot be more than 120 years ago."];
        }
    }

    private static void ValidateRequiredText(
        string value,
        string fieldName,
        string displayName,
        int maximumLength,
        IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
        {
            errors[fieldName] = [$"{displayName} is required."];
        }
        else if (normalized.Length > maximumLength)
        {
            errors[fieldName] = [$"{displayName} cannot exceed {maximumLength} characters."];
        }
    }

    private static void ValidateOptionalText(
        string? value,
        string fieldName,
        string displayName,
        int maximumLength,
        IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > maximumLength)
        {
            errors[fieldName] = [$"{displayName} cannot exceed {maximumLength} characters."];
        }
    }

    private static void ValidateVersion(
        long versionNumber,
        IDictionary<string, string[]> errors)
    {
        if (versionNumber < 1)
        {
            errors[nameof(versionNumber)] = ["A valid customer version is required."];
        }
    }

    private static void ThrowIfInvalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0)
        {
            throw new CustomerManagementValidationException(errors);
        }
    }
}
