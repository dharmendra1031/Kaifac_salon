namespace KaifacSalon.Application.Features.CustomerBenefits;

public static class MembershipSubscriptionValidators
{
    public const int MaximumSearchLength = 100;
    public const int MinimumCustomerSearchLength = 2;
    public const int MaximumCustomerSearchResults = 50;
    public const int MaximumPageSize = 100;
    public const int MaximumPage = 1_000_000;

    public static void ValidateAndThrow(CreateMembershipSubscriptionCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredId(command.CustomerId, "customerId", "Customer", errors);
        ValidateRequiredId(
            command.MembershipPlanId,
            "membershipPlanId",
            "Membership plan",
            errors);
        ValidateRequiredId(
            command.PurchaseBranchId,
            "purchaseBranchId",
            "Purchase branch",
            errors);
        ValidatePaidAmount(command.PaidAmount, errors);
        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(RenewMembershipSubscriptionCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredId(command.Id, "id", "Subscription", errors);
        ValidateRequiredId(
            command.PurchaseBranchId,
            "purchaseBranchId",
            "Purchase branch",
            errors);
        ValidatePaidAmount(command.PaidAmount, errors);
        ValidateVersion(command.VersionNumber, errors);
        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(CancelMembershipSubscriptionCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredId(command.Id, "id", "Subscription", errors);
        ValidateVersion(command.VersionNumber, errors);

        var reason = command.Reason?.Trim() ?? string.Empty;
        if (reason.Length < 3)
        {
            errors["reason"] = ["Cancellation reason must contain at least 3 characters."];
        }
        else if (reason.Length > 500)
        {
            errors["reason"] = ["Cancellation reason cannot exceed 500 characters."];
        }

        ThrowIfInvalid(errors);
    }

    public static void ValidateListAndThrow(
        int page,
        int pageSize,
        string? status,
        string? search)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (page is < 1 or > MaximumPage)
        {
            errors["page"] = [$"Page must be between 1 and {MaximumPage:N0}."];
        }

        if (pageSize is < 1 or > MaximumPageSize)
        {
            errors["pageSize"] =
                [$"Page size must be between 1 and {MaximumPageSize}."];
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            !MembershipSubscriptionStatusCodes.All.Contains(status.Trim()))
        {
            errors["status"] = ["Select a valid membership subscription status."];
        }

        if (!string.IsNullOrWhiteSpace(search) &&
            search.Trim().Length > MaximumSearchLength)
        {
            errors["search"] =
                [$"Search cannot exceed {MaximumSearchLength} characters."];
        }

        ThrowIfInvalid(errors);
    }

    public static void ValidateCustomerSearchAndThrow(string search, int limit)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var normalized = search?.Trim() ?? string.Empty;
        if (normalized.Length < MinimumCustomerSearchLength)
        {
            errors["search"] =
                [$"Enter at least {MinimumCustomerSearchLength} characters to search customers."];
        }
        else if (normalized.Length > MaximumSearchLength)
        {
            errors["search"] =
                [$"Search cannot exceed {MaximumSearchLength} characters."];
        }

        if (limit is < 1 or > MaximumCustomerSearchResults)
        {
            errors["limit"] =
                [$"Customer result limit must be between 1 and {MaximumCustomerSearchResults}."];
        }

        ThrowIfInvalid(errors);
    }

    public static void ValidateStartDateAndThrow(
        DateOnly startDate,
        DateOnly todayLocalDate)
    {
        if (startDate >= todayLocalDate)
        {
            return;
        }

        ThrowIfInvalid(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["startDate"] = ["Membership start date cannot be before the salon's current date."]
        });
    }

    private static void ValidateRequiredId(
        Guid id,
        string fieldName,
        string displayName,
        IDictionary<string, string[]> errors)
    {
        if (id == Guid.Empty)
        {
            errors[fieldName] = [$"{displayName} is required."];
        }
    }

    private static void ValidatePaidAmount(
        decimal paidAmount,
        IDictionary<string, string[]> errors)
    {
        if (paidAmount < 0)
        {
            errors["paidAmount"] = ["Paid amount cannot be negative."];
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
            throw new MembershipSubscriptionValidationException(errors);
        }
    }
}
