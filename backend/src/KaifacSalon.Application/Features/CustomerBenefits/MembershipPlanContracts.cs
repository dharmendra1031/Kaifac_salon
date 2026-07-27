namespace KaifacSalon.Application.Features.CustomerBenefits;

public static class MembershipPermissionCodes
{
    public const string View = "membership.view";
    public const string Manage = "membership.manage";
}

public sealed record MembershipPlanBranchInput(
    Guid BranchId,
    decimal? OverridePrice,
    bool IsActive);

public sealed record MembershipPlanBranchOptionResult(
    Guid Id,
    string Code,
    string Name,
    bool IsActive)
{
    public bool CanManage { get; init; }
}

public sealed record MembershipPlanOptionsResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<MembershipPlanBranchOptionResult> Branches)
{
    public bool CanManagePlanMaster { get; init; }
}

public sealed record MembershipPlanBranchResult(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    decimal? OverridePrice,
    bool IsActive,
    bool IsBranchActive,
    long VersionNumber);

public sealed record MembershipPlanResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ArtworkUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    decimal Price,
    int ValidityDays,
    decimal DiscountPercentage,
    int DisplayOrder,
    bool IsActive,
    bool IsOperational,
    string? OperationalBlockReason,
    long VersionNumber,
    IReadOnlyCollection<MembershipPlanBranchResult> Branches);

public sealed record MembershipPlanListResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<MembershipPlanResult> Items);

public sealed record CreateMembershipPlanCommand(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ArtworkUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    decimal Price,
    int ValidityDays,
    decimal DiscountPercentage,
    int DisplayOrder,
    IReadOnlyCollection<MembershipPlanBranchInput> Branches);

public sealed record UpdateMembershipPlanCommand(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ArtworkUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    decimal Price,
    int ValidityDays,
    decimal DiscountPercentage,
    int DisplayOrder,
    long VersionNumber,
    IReadOnlyCollection<MembershipPlanBranchInput> Branches);

public sealed record ChangeMembershipPlanStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public interface IMembershipPlanManagementService
{
    Task<MembershipPlanOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default);

    Task<MembershipPlanListResult> GetPlansAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default);

    Task<MembershipPlanResult> GetPlanAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<MembershipPlanResult> CreatePlanAsync(
        CreateMembershipPlanCommand command,
        CancellationToken cancellationToken = default);

    Task<MembershipPlanResult> UpdatePlanAsync(
        UpdateMembershipPlanCommand command,
        CancellationToken cancellationToken = default);

    Task<MembershipPlanResult> ChangePlanStatusAsync(
        ChangeMembershipPlanStatusCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class MembershipPlanValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Membership plan request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class MembershipPlanNotFoundException(string message)
    : KeyNotFoundException(message)
{
}

public sealed class MembershipPlanConflictException(string message)
    : InvalidOperationException(message)
{
}

public sealed class MembershipPlanConcurrencyException()
    : InvalidOperationException(
        "This membership plan was changed by another user. Refresh the page and try again.")
{
}

public sealed class MembershipPlanAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.")
{
}
