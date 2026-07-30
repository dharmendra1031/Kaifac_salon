using KaifacSalon.Application.Features.Appointments;
using KaifacSalon.Application.Features.CustomerApp;
using KaifacSalon.Infrastructure.Features.Appointments;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerApp;

public sealed class CustomerCatalogService(
    KaifacSalonDbContext dbContext,
    AppointmentRuntimeResolver runtimeResolver) : ICustomerCatalogService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly AppointmentRuntimeResolver _runtimeResolver = runtimeResolver;

    public async Task<CustomerCatalogResult> GetAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var selectedBranch = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Salon.IsActive &&
                item.Salon.DeletedAtUtc == null &&
                (!branchId.HasValue || item.Id == branchId.Value))
            .OrderBy(item => item.CreatedAtUtc)
            .Select(item => new SelectedBranchProjection(
                item.Id,
                item.SalonId,
                item.Salon.Name,
                item.Salon.LogoUrl,
                item.Settings.CurrencyCode ?? item.Salon.Settings.CurrencyCode,
                item.Settings.CurrencySymbol ?? item.Salon.Settings.CurrencySymbol,
                item.Settings.CurrencyDecimalDigits ?? item.Salon.Settings.CurrencyDecimalDigits))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new CustomerCatalogNotFoundException("No active branch was found.");

        var runtime = await _runtimeResolver.ResolveBranchAsync(
            selectedBranch.SalonId,
            selectedBranch.Id,
            cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == selectedBranch.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .Select(item => new CustomerCatalogBranchResult(
                item.Id,
                item.Code,
                item.Name,
                item.CoverImageUrl))
            .ToListAsync(cancellationToken);

        var services = await _dbContext.Services
            .AsNoTracking()
            .Include(item => item.Category)
            .Include(item => item.BranchPriceOverrides)
            .Where(item =>
                item.SalonId == selectedBranch.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Category.IsActive &&
                item.Category.DeletedAtUtc == null)
            .OrderBy(item => item.Category.DisplayOrder)
            .ThenBy(item => item.Category.NameEnglish)
            .ThenBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);

        var categories = services
            .GroupBy(item => new
            {
                item.Category.Id,
                item.Category.Code,
                item.Category.NameEnglish,
                item.Category.NameArabic,
            })
            .Select(group => new CustomerCatalogCategoryResult(
                group.Key.Id,
                group.Key.Code,
                group.Key.NameEnglish,
                group.Key.NameArabic,
                group.Select(item => new CustomerCatalogServiceResult(
                    item.Id,
                    item.Code,
                    item.NameEnglish,
                    item.NameArabic,
                    item.DescriptionEnglish,
                    item.DescriptionArabic,
                    item.ImageUrl,
                    item.DurationMinutes,
                    item.BranchPriceOverrides
                        .Where(overrideItem =>
                            overrideItem.BranchId == selectedBranch.Id &&
                            overrideItem.IsActive &&
                            overrideItem.DeletedAtUtc == null &&
                            overrideItem.EffectiveFrom <= runtime.TodayLocalDate &&
                            (!overrideItem.EffectiveTo.HasValue ||
                             overrideItem.EffectiveTo.Value >= runtime.TodayLocalDate))
                        .OrderByDescending(overrideItem => overrideItem.EffectiveFrom)
                        .ThenByDescending(overrideItem => overrideItem.CreatedAtUtc)
                        .Select(overrideItem => (decimal?)overrideItem.Price)
                        .FirstOrDefault() ?? item.Price)).ToArray()))
            .ToArray();

        return new CustomerCatalogResult(
            selectedBranch.SalonId,
            selectedBranch.SalonName,
            selectedBranch.LogoUrl,
            selectedBranch.CurrencyCode,
            selectedBranch.CurrencySymbol,
            selectedBranch.CurrencyDecimalDigits,
            selectedBranch.Id,
            branches,
            categories);
    }

    private sealed record SelectedBranchProjection(
        Guid Id,
        Guid SalonId,
        string SalonName,
        string? LogoUrl,
        string CurrencyCode,
        string CurrencySymbol,
        int CurrencyDecimalDigits);
}
