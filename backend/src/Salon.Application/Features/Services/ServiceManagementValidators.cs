using System.Text.RegularExpressions;

namespace Salon.Application.Features.Services;

public static partial class ServiceManagementValidators
{
    private const int MaximumNameLength = 160;
    private const int MaximumDescriptionLength = 1000;

    //public static void ValidateAndThrow(CreateServiceCategoryCommand command) =>
    //    ThrowIfInvalid(ValidateCategory(
    //        command.Code,
    //        command.NameEnglish,
    //        command.NameArabic,
    //        command.DisplayOrder,
    //        versionNumber: null));

    public static void ValidateAndThrow(
    CreateServiceCategoryCommand command)
    {
        var errors =
            new Dictionary<string, string[]>(
                StringComparer.OrdinalIgnoreCase);

        ValidateRequiredText(
            command.NameEnglish,
            nameof(command.NameEnglish),
            "English name",
            MaximumNameLength,
            errors);

        ValidateRequiredText(
            command.NameArabic,
            nameof(command.NameArabic),
            "Arabic name",
            MaximumNameLength,
            errors);

        ValidateDisplayOrder(
            command.DisplayOrder,
            errors);

        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(UpdateServiceCategoryCommand command) =>
        ThrowIfInvalid(ValidateCategory(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.DisplayOrder,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeServiceCategoryStatusCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateVersion(command.VersionNumber, errors);
        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(CreateSalonServiceCommand command) =>
        ThrowIfInvalid(ValidateService(
            command.CategoryId,
           "1",
            command.NameEnglish,
            command.NameArabic,
            command.DescriptionEnglish,
            command.DescriptionArabic,
            command.DurationMinutes,
            command.Price,
            command.DisplayOrder,
            command.BranchIds,
            command.BranchPrices,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateSalonServiceCommand command) =>
        ThrowIfInvalid(ValidateService(
            command.CategoryId,
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.DescriptionEnglish,
            command.DescriptionArabic,
            command.DurationMinutes,
            command.Price,
            command.DisplayOrder,
            command.BranchIds,
            command.BranchPrices,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeSalonServiceStatusCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateVersion(command.VersionNumber, errors);
        ThrowIfInvalid(errors);
    }

    private static Dictionary<string, string[]> ValidateCategory(
        string code,
        string nameEnglish,
        string nameArabic,
        int displayOrder,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateCategoryCode(code, errors);
        ValidateRequiredText(nameEnglish, nameof(nameEnglish), "English name", MaximumNameLength, errors);
        ValidateRequiredText(nameArabic, nameof(nameArabic), "Arabic name", MaximumNameLength, errors);
        ValidateDisplayOrder(displayOrder, errors);
        if (versionNumber is long version)
        {
            ValidateVersion(version, errors);
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateService(
        long categoryId,
        string code,
        string nameEnglish,
        string nameArabic,
        string? descriptionEnglish,
        string? descriptionArabic,
        int durationMinutes,
        decimal price,
        int displayOrder,
        IReadOnlyCollection<long>? branchIds,
        IReadOnlyCollection<ServiceBranchPrice>? branchPrices,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (categoryId == 0)
        {
            errors[nameof(categoryId)] = ["Category is required."];
        }

        ValidateServiceCode(code, errors);
        ValidateRequiredText(nameEnglish, nameof(nameEnglish), "English name", MaximumNameLength, errors);
        ValidateRequiredText(nameArabic, nameof(nameArabic), "Arabic name", MaximumNameLength, errors);
        ValidateOptionalText(descriptionEnglish, nameof(descriptionEnglish), "English description", MaximumDescriptionLength, errors);
        ValidateOptionalText(descriptionArabic, nameof(descriptionArabic), "Arabic description", MaximumDescriptionLength, errors);

        if (durationMinutes is < 5 or > 720)
        {
            errors[nameof(durationMinutes)] = ["Duration must be between 5 and 720 minutes."];
        }


        if (price is < 0 or > 999999999999999m)
        {
            errors[nameof(price)] = ["Price must be zero or a positive supported amount."];
        }
        else if (decimal.Round(price, 4) != price)
        {
            errors[nameof(price)] = ["Price can contain a maximum of 4 decimal places."];
        }

        ValidateDisplayOrder(displayOrder, errors);
        ValidateBranchIds(branchIds, errors);
        if (branchPrices is not null && branchIds is not null &&
            (branchPrices.Any(item => !branchIds.Contains(item.BranchId) || item.Price is < 0 or > 999999999999999m) ||
             branchPrices.Select(item => item.BranchId).Distinct().Count() != branchPrices.Count))
        {
            errors[nameof(branchPrices)] = ["Choose valid custom prices only for active service branches."];
        }
        if (versionNumber is long version)
        {
            ValidateVersion(version, errors);
        }

        return errors;
    }

    private static void ValidateCategoryCode(
        string code,
        IDictionary<string, string[]> errors)
    {
        var normalized = code?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
        {
            errors[nameof(code)] = ["Category code is required."];
        }
        else if (normalized.Length > 50)
        {
            errors[nameof(code)] = ["Category code cannot exceed 50 characters."];
        }
        else if (!NumericCodePattern().IsMatch(normalized))
        {
            errors[nameof(code)] = ["Category code must contain digits only."];
        }
    }

    private static void ValidateServiceCode(
      string code,
      IDictionary<string, string[]> errors)
    {
        var normalized = code?.Trim() ?? string.Empty;

        if (normalized.Length == 0)
        {
            errors[nameof(code)] = ["Service Code is required."];
        }
        else if (normalized.Length > 50)
        {
            errors[nameof(code)] = ["Service Code cannot exceed 50 characters."];
        }
        else if (!ServiceCodePattern().IsMatch(normalized))
        {
            errors[nameof(code)] = ["Service code contains invalid characters."];
        }
    }

    private static void ValidateBranchIds(
        IReadOnlyCollection<long>? branchIds,
        IDictionary<string, string[]> errors)
    {
        if (branchIds is null || branchIds.Count == 0)
        {
            errors[nameof(branchIds)] = ["Select at least one branch for this service."];
            return;
        }

        if (branchIds.Any(id => id <= 0) || branchIds.Distinct().Count() != branchIds.Count)
        {
            errors[nameof(branchIds)] = ["Service branches must be unique valid identifiers."];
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

    private static void ValidateDisplayOrder(
        int displayOrder,
        IDictionary<string, string[]> errors)
    {
        if (displayOrder is < 0 or > 9999)
        {
            errors[nameof(displayOrder)] = ["Display order must be between 0 and 9999."];
        }
    }

    private static void ValidateVersion(
        long versionNumber,
        IDictionary<string, string[]> errors)
    {
        if (versionNumber < 1)
        {
            errors[nameof(versionNumber)] = ["A valid record version is required."];
        }
    }

    private static void ThrowIfInvalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0)
        {
            throw new ServiceManagementValidationException(errors);
        }
    }

    [GeneratedRegex("^[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex NumericCodePattern();

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex ServiceCodePattern();
}
