using Salon.Application.Features.ServicePackages;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.ServicePackages;

/// <summary>Maps package persistence models into stable application contracts.</summary>
public sealed partial class ServicePackageManagementService
{
    private static ServicePackageResult MapPackage(ServicePackage package, DateOnly today)
    {
        var items = package.Items
            .Where(item => item.DeletedAtUtc == null)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Service.NameEnglish)
            .Select(item => new ServicePackageItemResult(
                item.Id,
                item.ServiceId,
                item.Service.Code,
                item.Service.NameEnglish,
                item.Service.NameArabic,
                item.Service.Price,
                item.AllowedQuantity,
                item.ValidityDaysOverride,
                item.DisplayOrder,
                item.IsActive,
                item.Service.IsActive && item.Service.Category.IsActive,
                item.VersionNumber))
            .ToArray();

        var branches = package.BranchAvailability
            .Where(item => item.DeletedAtUtc == null)
            .OrderBy(item => item.Branch.Name)
            .Select(item => new ServicePackageBranchResult(
                item.Id,
                item.BranchId,
                item.Branch.Code,
                item.Branch.Name,
                item.OverridePrice,
                item.AvailableFrom,
                item.AvailableTo,
                item.IsActive,
                item.Branch.IsActive,
                item.VersionNumber))
            .ToArray();

        var blockReason = GetOperationalBlockReason(package, items, branches, today);
        return new ServicePackageResult(
            package.Id,
            package.Code,
            package.NameEnglish,
            package.NameArabic,
            package.BannerImageUrl,
            package.DescriptionEnglish,
            package.DescriptionArabic,
            package.Price,
            package.ValidityDays,
            package.DisplayOrder,
            package.IsActive,
            blockReason is null,
            blockReason,
            package.VersionNumber,
            items,
            branches);
    }

    private static string? GetOperationalBlockReason(
        ServicePackage package,
        IReadOnlyCollection<ServicePackageItemResult> items,
        IReadOnlyCollection<ServicePackageBranchResult> branches,
        DateOnly today)
    {
        if (!package.IsActive) return "Package is inactive.";

        var activeItems = items.Where(item => item.IsActive).ToArray();
        if (activeItems.Length == 0) return "Package has no active services.";
        if (activeItems.Any(item => !item.IsServiceActive))
            return "One or more package services are inactive.";

        var hasAvailableBranch = branches.Any(item =>
            item.IsActive &&
            item.IsBranchActive &&
            (!item.AvailableFrom.HasValue || item.AvailableFrom.Value <= today) &&
            (!item.AvailableTo.HasValue || item.AvailableTo.Value >= today));

        return hasAvailableBranch ? null : "Package is not currently available in an active branch.";
    }

    private static BranchServicePriceOverrideResult MapBranchPriceOverride(BranchServicePriceOverride item) =>
        new(
            item.Id,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.ServiceId,
            item.Service.Code,
            item.Service.NameEnglish,
            item.Service.NameArabic,
            item.Service.Price,
            item.Price,
            item.EffectiveFrom,
            item.EffectiveTo,
            item.IsActive,
            item.VersionNumber);

    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();

    private static string NormalizeRequired(string value) => value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
