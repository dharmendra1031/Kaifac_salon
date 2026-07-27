using KaifacSalon.Application.Features.CustomerBenefits;

namespace KaifacSalon.Api.Endpoints.CustomerBenefits;

public sealed record MembershipPlanBranchRequest(
    Guid BranchId,
    decimal? OverridePrice,
    bool IsActive)
{
    public MembershipPlanBranchInput ToInput() =>
        new(BranchId, OverridePrice, IsActive);
}

public sealed record CreateMembershipPlanRequest(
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
    IReadOnlyCollection<MembershipPlanBranchRequest> Branches)
{
    public CreateMembershipPlanCommand ToCommand() =>
        new(
            Code,
            NameEnglish,
            NameArabic,
            ArtworkUrl,
            DescriptionEnglish,
            DescriptionArabic,
            Price,
            ValidityDays,
            DiscountPercentage,
            DisplayOrder,
            (Branches ?? []).Select(item => item.ToInput()).ToArray());
}

public sealed record UpdateMembershipPlanRequest(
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
    IReadOnlyCollection<MembershipPlanBranchRequest> Branches)
{
    public UpdateMembershipPlanCommand ToCommand(Guid id) =>
        new(
            id,
            Code,
            NameEnglish,
            NameArabic,
            ArtworkUrl,
            DescriptionEnglish,
            DescriptionArabic,
            Price,
            ValidityDays,
            DiscountPercentage,
            DisplayOrder,
            VersionNumber,
            (Branches ?? []).Select(item => item.ToInput()).ToArray());
}

public sealed record ChangeMembershipPlanStatusRequest(
    bool IsActive,
    long VersionNumber);

public sealed record MembershipPlanBranchOptionResponse(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    bool CanManage)
{
    public static MembershipPlanBranchOptionResponse FromResult(
        MembershipPlanBranchOptionResult result) =>
        new(result.Id, result.Code, result.Name, result.IsActive, result.CanManage);
}

public sealed record MembershipPlanOptionsResponse(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    bool CanManagePlanMaster,
    IReadOnlyCollection<MembershipPlanBranchOptionResponse> Branches)
{
    public static MembershipPlanOptionsResponse FromResult(
        MembershipPlanOptionsResult result) =>
        new(
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.CanManagePlanMaster,
            result.Branches.Select(MembershipPlanBranchOptionResponse.FromResult).ToArray());
}

public sealed record MembershipPlanBranchResponse(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    decimal? OverridePrice,
    bool IsActive,
    bool IsBranchActive,
    long VersionNumber)
{
    public static MembershipPlanBranchResponse FromResult(
        MembershipPlanBranchResult result) =>
        new(
            result.Id,
            result.BranchId,
            result.BranchCode,
            result.BranchName,
            result.OverridePrice,
            result.IsActive,
            result.IsBranchActive,
            result.VersionNumber);
}

public sealed record MembershipPlanResponse(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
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
    IReadOnlyCollection<MembershipPlanBranchResponse> Branches)
{
    public static MembershipPlanResponse FromResult(MembershipPlanResult result) =>
        new(
            result.Id,
            result.Code,
            result.NameEnglish,
            result.NameArabic,
            result.DescriptionEnglish,
            result.DescriptionArabic,
            result.Price,
            result.ValidityDays,
            result.DiscountPercentage,
            result.DisplayOrder,
            result.IsActive,
            result.IsOperational,
            result.OperationalBlockReason,
            result.VersionNumber,
            result.Branches.Select(MembershipPlanBranchResponse.FromResult).ToArray());
}

public sealed record MembershipPlanListResponse(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<MembershipPlanResponse> Items)
{
    public static MembershipPlanListResponse FromResult(MembershipPlanListResult result) =>
        new(
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.Items.Select(MembershipPlanResponse.FromResult).ToArray());
}
