namespace KaifacSalon.Application.Features.Loyalty;

public static class LoyaltyValidators
{
    public const int MaximumSearchLength = 100;
    public const int MinimumCustomerSearchLength = 2;
    public const int MaximumCustomerSearchResults = 50;
    public const int MaximumPageSize = 100;
    public const int MaximumPage = 1_000_000;
    public const long MaximumPointsPerTransaction = 1_000_000_000;

    public static void ValidateAndThrow(EarnLoyaltyPointsCommand command) =>
        ThrowIfInvalid(ValidateMovement(
            command.CustomerId,
            command.BranchId,
            command.Points,
            command.Reason,
            command.IdempotencyKey,
            command.ReferenceType,
            command.ReferenceId,
            pointsMustBePositive: true));

    public static void ValidateAndThrow(RedeemLoyaltyPointsCommand command) =>
        ThrowIfInvalid(ValidateMovement(
            command.CustomerId,
            command.BranchId,
            command.Points,
            command.Reason,
            command.IdempotencyKey,
            command.ReferenceType,
            command.ReferenceId,
            pointsMustBePositive: true));

    public static void ValidateAndThrow(ExpireLoyaltyPointsCommand command) =>
        ThrowIfInvalid(ValidateMovement(
            command.CustomerId,
            command.BranchId,
            command.Points,
            command.Reason,
            command.IdempotencyKey,
            command.ReferenceType,
            command.ReferenceId,
            pointsMustBePositive: true));

    public static void ValidateAndThrow(AdjustLoyaltyPointsCommand command)
    {
        var errors = ValidateMovement(
            command.CustomerId,
            command.BranchId,
            command.PointsDelta,
            command.Reason,
            command.IdempotencyKey,
            command.ReferenceType,
            command.ReferenceId,
            pointsMustBePositive: false);

        if (command.PointsDelta == 0 ||
            command.PointsDelta < -MaximumPointsPerTransaction ||
            command.PointsDelta > MaximumPointsPerTransaction)
        {
            errors["pointsDelta"] =
                [$"Adjustment must be between -{MaximumPointsPerTransaction:N0} and {MaximumPointsPerTransaction:N0}, excluding zero."];
        }

        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(ReverseLoyaltyTransactionCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredId(command.TransactionId, "transactionId", "Transaction", errors);
        ValidateRequiredId(command.BranchId, "branchId", "Branch", errors);
        ValidateReason(command.Reason, errors);
        ValidateIdempotencyKey(command.IdempotencyKey, errors);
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
            errors["search"] = [$"Search cannot exceed {MaximumSearchLength} characters."];
        }

        if (limit is < 1 or > MaximumCustomerSearchResults)
        {
            errors["limit"] =
                [$"Customer result limit must be between 1 and {MaximumCustomerSearchResults}."];
        }

        ThrowIfInvalid(errors);
    }

    public static void ValidateAccountRequestAndThrow(
        Guid customerId,
        int page,
        int pageSize)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredId(customerId, "customerId", "Customer", errors);
        ValidatePagination(page, pageSize, errors);
        ThrowIfInvalid(errors);
    }

    public static void ValidateTransactionListAndThrow(
        int page,
        int pageSize,
        string? transactionType,
        string? search)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidatePagination(page, pageSize, errors);

        if (!string.IsNullOrWhiteSpace(transactionType) &&
            !LoyaltyTransactionTypeCodes.All.Contains(transactionType.Trim()))
        {
            errors["transactionType"] = ["Select a valid loyalty transaction type."];
        }

        if (!string.IsNullOrWhiteSpace(search) &&
            search.Trim().Length > MaximumSearchLength)
        {
            errors["search"] = [$"Search cannot exceed {MaximumSearchLength} characters."];
        }

        ThrowIfInvalid(errors);
    }

    private static Dictionary<string, string[]> ValidateMovement(
        Guid customerId,
        Guid branchId,
        long points,
        string reason,
        string idempotencyKey,
        string? referenceType,
        string? referenceId,
        bool pointsMustBePositive)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredId(customerId, "customerId", "Customer", errors);
        ValidateRequiredId(branchId, "branchId", "Branch", errors);

        if (pointsMustBePositive && (points < 1 || points > MaximumPointsPerTransaction))
        {
            errors["points"] =
                [$"Points must be between 1 and {MaximumPointsPerTransaction:N0}."];
        }

        ValidateReason(reason, errors);
        ValidateIdempotencyKey(idempotencyKey, errors);
        ValidateOptionalText(referenceType, "referenceType", "Reference type", 80, errors);
        ValidateOptionalText(referenceId, "referenceId", "Reference ID", 160, errors);
        return errors;
    }

    private static void ValidatePagination(
        int page,
        int pageSize,
        IDictionary<string, string[]> errors)
    {
        if (page is < 1 or > MaximumPage)
        {
            errors["page"] = [$"Page must be between 1 and {MaximumPage:N0}."];
        }

        if (pageSize is < 1 or > MaximumPageSize)
        {
            errors["pageSize"] =
                [$"Page size must be between 1 and {MaximumPageSize}."];
        }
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

    private static void ValidateReason(
        string reason,
        IDictionary<string, string[]> errors)
    {
        var normalized = reason?.Trim() ?? string.Empty;
        if (normalized.Length < 3)
        {
            errors["reason"] = ["Reason must contain at least 3 characters."];
        }
        else if (normalized.Length > 500)
        {
            errors["reason"] = ["Reason cannot exceed 500 characters."];
        }
    }

    private static void ValidateIdempotencyKey(
        string idempotencyKey,
        IDictionary<string, string[]> errors)
    {
        var normalized = idempotencyKey?.Trim() ?? string.Empty;
        if (normalized.Length < 8)
        {
            errors["idempotencyKey"] =
                ["Idempotency key must contain at least 8 characters."];
        }
        else if (normalized.Length > 100)
        {
            errors["idempotencyKey"] =
                ["Idempotency key cannot exceed 100 characters."];
        }
        else if (normalized.Any(character =>
                     !char.IsLetterOrDigit(character) &&
                     character is not '-' and not '_' and not '.' and not ':' and not '/'))
        {
            errors["idempotencyKey"] =
                ["Idempotency key can contain letters, numbers, hyphens, underscores, periods, colons and slashes only."];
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

    private static void ThrowIfInvalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0)
        {
            throw new LoyaltyValidationException(errors);
        }
    }
}
