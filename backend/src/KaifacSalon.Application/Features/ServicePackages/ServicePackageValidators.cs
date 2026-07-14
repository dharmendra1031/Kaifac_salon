namespace KaifacSalon.Application.Features.ServicePackages;

public static class ServicePackageValidators
{
    public const int MaximumSearchLength = 100;
    public const int MaximumPackageItems = 100;
    public const int MaximumPackageBranches = 100;
    public const decimal MaximumSupportedAmount = 999999999999999m;

    public static void ValidateAndThrow(CreateServicePackageCommand command) =>
        ThrowIfInvalid(ValidatePackage(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.DescriptionEnglish,
            command.DescriptionArabic,
            command.Price,
            command.ValidityDays,
            command.DisplayOrder,
            command.Items,
            command.Branches,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateServicePackageCommand command) =>
        ThrowIfInvalid(ValidatePackage(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.DescriptionEnglish,
            command.DescriptionArabic,
            command.Price,
            command.ValidityDays,
            command.DisplayOrder,
            command.Items,
            command.Branches,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeServicePackageStatusCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateVersion(command.VersionNumber, errors);
        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(CreateBranchServicePriceOverrideCommand command) =>
        ThrowIfInvalid(ValidateBranchPriceOverride(
            command.BranchId,
            command.ServiceId,
            command.Price,
            command.EffectiveFrom,
            command.EffectiveTo,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateBranchServicePriceOverrideCommand command) =>
        ThrowIfInvalid(ValidateBranchPriceOverride(
            command.BranchId,
            command.ServiceId,
            command.Price,
            command.EffectiveFrom,
            command.EffectiveTo,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeBranchServicePriceOverrideStatusCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateVersion(command.VersionNumber, errors);
        ThrowIfInvalid(errors);
    }

    public static void ValidateSearchAndThrow(string? search)
    {
        if (string.IsNullOrWhiteSpace(search) ||
            search.Trim().Length <= MaximumSearchLength)
        {
            return;
        }

        ThrowIfInvalid(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["search"] = [$"Search cannot exceed {MaximumSearchLength} characters."]
        });
    }

    private static Dictionary<string, string[]> ValidatePackage(
        string code,
        string nameEnglish,
        string nameArabic,
        string? descriptionEnglish,
        string? descriptionArabic,
        decimal price,
        int validityDays,
        int displayOrder,
        IReadOnlyCollection<ServicePackageItemInput>? items,
        IReadOnlyCollection<ServicePackageBranchInput>? branches,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateCode(code, errors);
        ValidateRequiredText(nameEnglish, "nameEnglish", "English name", 160, errors);
        ValidateRequiredText(nameArabic, "nameArabic", "Arabic name", 160, errors);
        ValidateOptionalText(descriptionEnglish, "descriptionEnglish", "English description", 1000, errors);
        ValidateOptionalText(descriptionArabic, "descriptionArabic", "Arabic description", 1000, errors);
        ValidateAmount(price, "price", "Package price", errors);

        if (validityDays is < 1 or > 3650)
        {
            errors["validityDays"] = ["Validity must be between 1 and 3650 days."];
        }

        if (displayOrder is < 0 or > 9999)
        {
            errors["displayOrder"] = ["Display order must be between 0 and 9999."];
        }

        ValidateItems(items, validityDays, errors);
        ValidateBranches(branches, errors);

        if (versionNumber is long version)
        {
            ValidateVersion(version, errors);
        }

        return errors;
    }

    private static void ValidateItems(
        IReadOnlyCollection<ServicePackageItemInput>? items,
        int packageValidityDays,
        IDictionary<string, string[]> errors)
    {
        if (items is null || items.Count == 0)
        {
            errors["items"] = ["Add at least one service to the package."];
            return;
        }

        if (items.Count > MaximumPackageItems)
        {
            errors["items"] = [$"A package cannot contain more than {MaximumPackageItems} services."];
            return;
        }

        if (items.Any(item => item.ServiceId == Guid.Empty))
        {
            errors["items"] = ["Every package item must reference a service."];
        }

        if (items.GroupBy(item => item.ServiceId).Any(group => group.Count() > 1))
        {
            errors["items"] = ["The same service cannot be added to a package more than once."];
        }

        if (items.Any(item => item.AllowedQuantity is < 1 or > 999))
        {
            errors["items"] = ["Allowed quantity must be between 1 and 999."];
        }

        if (items.Any(item => item.DisplayOrder is < 0 or > 9999))
        {
            errors["items"] = ["Package item display order must be between 0 and 9999."];
        }

        if (items.Any(item =>
                item.ValidityDaysOverride is int validity &&
                (validity < 1 || validity > 3650 || validity > packageValidityDays)))
        {
            errors["items"] =
            [
                "Item validity must be between 1 day and the package validity."
            ];
        }
    }

    private static void ValidateBranches(
        IReadOnlyCollection<ServicePackageBranchInput>? branches,
        IDictionary<string, string[]> errors)
    {
        if (branches is null || branches.Count == 0)
        {
            errors["branches"] = ["Select at least one branch for the package."];
            return;
        }

        if (branches.Count > MaximumPackageBranches)
        {
            errors["branches"] = [$"A package cannot contain more than {MaximumPackageBranches} branch rules."];
            return;
        }

        if (branches.Any(item => item.BranchId == Guid.Empty))
        {
            errors["branches"] = ["Every package branch rule must reference a branch."];
        }

        if (branches.GroupBy(item => item.BranchId).Any(group => group.Count() > 1))
        {
            errors["branches"] = ["The same branch cannot be added more than once."];
        }

        if (!branches.Any(item => item.IsActive))
        {
            errors["branches"] = ["At least one package branch must be active."];
        }

        if (branches.Any(item =>
                item.OverridePrice is decimal amount &&
                !IsSupportedAmount(amount)))
        {
            errors["branches"] =
                ["Every branch package price must be a supported non-negative amount with at most 4 decimal places."];
        }

        if (branches.Any(item =>
                item.AvailableFrom.HasValue &&
                item.AvailableTo.HasValue &&
                item.AvailableTo < item.AvailableFrom))
        {
            errors["branches"] = ["Branch availability end date cannot be before the start date."];
        }
    }

    private static Dictionary<string, string[]> ValidateBranchPriceOverride(
        Guid branchId,
        Guid serviceId,
        decimal price,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (branchId == Guid.Empty)
        {
            errors["branchId"] = ["Select a branch."];
        }

        if (serviceId == Guid.Empty)
        {
            errors["serviceId"] = ["Select a service."];
        }

        ValidateAmount(price, "price", "Branch service price", errors);

        if (effectiveFrom == default)
        {
            errors["effectiveFrom"] = ["Effective start date is required."];
        }

        if (effectiveTo.HasValue && effectiveTo < effectiveFrom)
        {
            errors["effectiveTo"] = ["Effective end date cannot be before the start date."];
        }

        if (versionNumber is long version)
        {
            ValidateVersion(version, errors);
        }

        return errors;
    }

    private static void ValidateAmount(
        decimal amount,
        string fieldName,
        string displayName,
        IDictionary<string, string[]> errors)
    {
        if (!IsSupportedAmount(amount))
        {
            errors[fieldName] =
                [$"{displayName} must be between 0 and {MaximumSupportedAmount} with at most 4 decimal places."];
        }
    }

    private static bool IsSupportedAmount(decimal amount) =>
        amount is >= 0 and <= MaximumSupportedAmount &&
        decimal.Round(amount, 4) == amount;

    private static void ValidateCode(
        string value,
        IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
        {
            errors["code"] = ["Package code is required."];
            return;
        }

        if (normalized.Length > 50)
        {
            errors["code"] = ["Package code cannot exceed 50 characters."];
            return;
        }

        if (normalized.Any(character =>
                !char.IsLetterOrDigit(character) && character is not '-' and not '_'))
        {
            errors["code"] = ["Package code can contain letters, numbers, hyphens and underscores only."];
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
            errors["versionNumber"] = ["A valid record version is required."];
        }
    }

    private static void ThrowIfInvalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0)
        {
            throw new ServicePackageValidationException(errors);
        }
    }
}
