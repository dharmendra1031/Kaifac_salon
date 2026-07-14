namespace KaifacSalon.Application.Features.CustomerBenefits;

public static class MembershipPlanValidators
{
    public const int MaximumSearchLength = 100;
    public const int MaximumBranches = 100;
    public const int MaximumDiscountDecimalPlaces = 4;
    public const decimal MaximumSupportedAmount = 999999999999999m;

    public static void ValidateAndThrow(CreateMembershipPlanCommand command) =>
        ThrowIfInvalid(ValidatePlan(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.DescriptionEnglish,
            command.DescriptionArabic,
            command.Price,
            command.ValidityDays,
            command.DiscountPercentage,
            command.DisplayOrder,
            command.Branches,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateMembershipPlanCommand command) =>
        ThrowIfInvalid(ValidatePlan(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.DescriptionEnglish,
            command.DescriptionArabic,
            command.Price,
            command.ValidityDays,
            command.DiscountPercentage,
            command.DisplayOrder,
            command.Branches,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeMembershipPlanStatusCommand command)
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

    private static Dictionary<string, string[]> ValidatePlan(
        string code,
        string nameEnglish,
        string nameArabic,
        string? descriptionEnglish,
        string? descriptionArabic,
        decimal price,
        int validityDays,
        decimal discountPercentage,
        int displayOrder,
        IReadOnlyCollection<MembershipPlanBranchInput>? branches,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateCode(code, errors);
        ValidateRequiredText(nameEnglish, "nameEnglish", "English name", 160, errors);
        ValidateRequiredText(nameArabic, "nameArabic", "Arabic name", 160, errors);
        ValidateOptionalText(
            descriptionEnglish,
            "descriptionEnglish",
            "English description",
            1000,
            errors);
        ValidateOptionalText(
            descriptionArabic,
            "descriptionArabic",
            "Arabic description",
            1000,
            errors);

        ValidateAmount(price, "price", "Membership price", errors);

        if (validityDays is < 1 or > 3650)
        {
            errors["validityDays"] = ["Validity must be between 1 and 3650 days."];
        }

        if (discountPercentage is < 0 or > 100)
        {
            errors["discountPercentage"] =
                ["Discount percentage must be between 0 and 100."];
        }
        else if (decimal.Round(
                     discountPercentage,
                     MaximumDiscountDecimalPlaces) != discountPercentage)
        {
            errors["discountPercentage"] =
                [$"Discount percentage can contain at most {MaximumDiscountDecimalPlaces} decimal places."];
        }

        if (displayOrder is < 0 or > 9999)
        {
            errors["displayOrder"] = ["Display order must be between 0 and 9999."];
        }

        ValidateBranches(branches, errors);
        if (versionNumber is long version)
        {
            ValidateVersion(version, errors);
        }

        return errors;
    }

    private static void ValidateBranches(
        IReadOnlyCollection<MembershipPlanBranchInput>? branches,
        IDictionary<string, string[]> errors)
    {
        if (branches is null || branches.Count == 0)
        {
            errors["branches"] = ["Select at least one branch for the membership plan."];
            return;
        }

        if (branches.Count > MaximumBranches)
        {
            errors["branches"] =
                [$"A membership plan cannot contain more than {MaximumBranches} branch rules."];
            return;
        }

        if (branches.Any(item => item.BranchId == Guid.Empty))
        {
            errors["branches"] = ["Every branch rule must reference a branch."];
        }

        if (branches.GroupBy(item => item.BranchId).Any(group => group.Count() > 1))
        {
            errors["branches"] = ["The same branch cannot be added more than once."];
        }

        if (!branches.Any(item => item.IsActive))
        {
            errors["branches"] = ["At least one membership plan branch must be active."];
        }

        if (branches.Any(item =>
                item.OverridePrice is decimal amount &&
                !IsSupportedAmount(amount)))
        {
            errors["branches"] =
                ["Every branch membership price must be a supported non-negative amount with at most 4 decimal places."];
        }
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
            errors["code"] = ["Membership plan code is required."];
            return;
        }

        if (normalized.Length > 50)
        {
            errors["code"] = ["Membership plan code cannot exceed 50 characters."];
            return;
        }

        if (normalized.Any(character =>
                !char.IsLetterOrDigit(character) && character is not '-' and not '_'))
        {
            errors["code"] =
                ["Membership plan code can contain letters, numbers, hyphens and underscores only."];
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
            throw new MembershipPlanValidationException(errors);
        }
    }
}
