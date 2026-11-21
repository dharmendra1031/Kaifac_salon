using Salon.Application.Features.Appointments;
using Salon.Application.Features.CustomerApp;
using Salon.Infrastructure.Features.Appointments;
using Salon.Infrastructure.Features.Configuration;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.CustomerApp;

public sealed class CustomerCatalogService(
    SalonDbContext dbContext,
    AppointmentRuntimeResolver runtimeResolver) : ICustomerCatalogService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly AppointmentRuntimeResolver _runtimeResolver = runtimeResolver;

    public async Task<CustomerCatalogResult> GetAsync(
        long? branchId,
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
                item.Settings.CurrencyDecimalDigits ?? item.Salon.Settings.CurrencyDecimalDigits,
                item.Settings.TimeZoneId ?? item.TimeZoneId,
                item.Settings.DateFormat ?? item.Salon.Settings.DateFormat,
                item.Settings.TimeFormat ?? item.Salon.Settings.TimeFormat,
                item.Salon.Settings.WeekStartDay,
                item.Settings.IsTaxEnabled ?? item.Salon.Settings.IsTaxEnabled,
                item.Settings.PricesIncludeTax ?? item.Salon.Settings.PricesIncludeTax))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new CustomerCatalogNotFoundException("No active branch was found.");

        // A public service catalog is available even when appointments are OFF.
        // Only booking eligibility depends on appointment/online-booking settings.
        var branchPolicy = await BranchFeaturePolicyReader.ReadAsync(
            _dbContext, selectedBranch.SalonId, selectedBranch.Id, cancellationToken);
        var runtime = branchPolicy.AppointmentsEnabled
            ? await _runtimeResolver.ResolveBranchAsync(
                selectedBranch.SalonId, selectedBranch.Id, cancellationToken)
            : null;
        var todayLocalDate = runtime?.TodayLocalDate
            ?? AppointmentRuntimeResolver.GetBranchLocalDate(selectedBranch.TimeZoneId);
        var bookingEnabled = runtime?.CustomerBookingPolicy.OnlineBookingEnabled == true;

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
                item.Category.DeletedAtUtc == null &&
                item.BranchAvailability.Any(assignment =>
                    assignment.BranchId == selectedBranch.Id &&
                    assignment.SalonId == selectedBranch.SalonId &&
                    assignment.IsActive &&
                    assignment.DeletedAtUtc == null))
            .OrderBy(item => item.Category.DisplayOrder)
            .ThenBy(item => item.Category.NameEnglish)
            .ThenBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);

        var serviceIds = services.Select(item => item.Id).ToArray();
        var ratings = new Dictionary<long, ServiceRating>();
        var reviewsTableExists = await _dbContext.Database
            .SqlQueryRaw<int>(
                "SELECT COUNT(*) AS [Value] FROM sys.tables " +
                "WHERE [name] = N'customer_appointment_reviews'")
            .SingleAsync(cancellationToken) > 0;
        if (reviewsTableExists)
        {
            ratings = await _dbContext.CustomerAppointmentReviews
                .AsNoTracking()
                .Where(item => item.SalonId == selectedBranch.SalonId)
                .SelectMany(
                    review => review.Appointment.Services.Where(line =>
                        serviceIds.Contains(line.ServiceId) &&
                        line.DeletedAtUtc == null),
                    (review, line) => new { line.ServiceId, review.Rating })
                .GroupBy(item => item.ServiceId)
                .Select(group => new ServiceRating(
                    group.Key,
                    group.Average(item => (decimal)item.Rating),
                    group.Count()))
                .ToDictionaryAsync(item => item.ServiceId, cancellationToken);
        }

        HashSet<long> bookableServiceIds = [];
        if (bookingEnabled && serviceIds.Length > 0)
        {
            bookableServiceIds = (await _dbContext.EmployeeSkills
            .AsNoTracking()
            .Where(skill =>
                serviceIds.Contains(skill.ServiceId) &&
                skill.IsActive &&
                skill.IsBookable &&
                skill.DeletedAtUtc == null &&
                skill.Employee.IsActive &&
                skill.Employee.IsBookable &&
                skill.Employee.DeletedAtUtc == null &&
                skill.Employee.BranchAssignments.Any(assignment =>
                    assignment.BranchId == selectedBranch.Id &&
                    assignment.IsActive &&
                    assignment.DeletedAtUtc == null))
            .Select(skill => skill.ServiceId)
            .Distinct()
            .ToListAsync(cancellationToken)).ToHashSet();
        }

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
                group.Select(item =>
                {
                    ratings.TryGetValue(item.Id, out var rating);
                    return new CustomerCatalogServiceResult(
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
                                overrideItem.EffectiveFrom <= todayLocalDate &&
                                (!overrideItem.EffectiveTo.HasValue ||
                                 overrideItem.EffectiveTo.Value >= todayLocalDate))
                            .OrderByDescending(overrideItem => overrideItem.EffectiveFrom)
                            .ThenByDescending(overrideItem => overrideItem.CreatedAtUtc)
                            .Select(overrideItem => (decimal?)overrideItem.Price)
                            .FirstOrDefault() ?? item.Price,
                        rating?.AverageRating,
                        rating?.ReviewCount ?? 0,
                        bookableServiceIds.Contains(item.Id));
                }).ToArray()))
            .ToArray();

        return new CustomerCatalogResult(
            selectedBranch.SalonId,
            selectedBranch.SalonName,
            selectedBranch.LogoUrl,
            selectedBranch.CurrencyCode,
            selectedBranch.CurrencySymbol,
            selectedBranch.CurrencyDecimalDigits,
            selectedBranch.TimeZoneId,
            selectedBranch.DateFormat,
            selectedBranch.TimeFormat,
            selectedBranch.WeekStartDay,
            selectedBranch.IsTaxEnabled,
            selectedBranch.PricesIncludeTax,
            selectedBranch.Id,
            branches,
            categories);
    }

    private sealed record SelectedBranchProjection(
        long Id,
        long SalonId,
        string SalonName,
        string? LogoUrl,
        string CurrencyCode,
        string CurrencySymbol,
        int CurrencyDecimalDigits,
        string TimeZoneId,
        string DateFormat,
        string TimeFormat,
        int WeekStartDay,
        bool IsTaxEnabled,
        bool PricesIncludeTax);

    private sealed record ServiceRating(
        long ServiceId,
        decimal AverageRating,
        int ReviewCount);
}
