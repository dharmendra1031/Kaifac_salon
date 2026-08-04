using KaifacSalon.Application.Features.Appointments;
using KaifacSalon.Application.Features.CustomerApp;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerApp;

public sealed class CustomerPreferenceService(
    KaifacSalonDbContext dbContext,
    ICustomerIdentityResolver identityResolver) : ICustomerPreferenceService
{
    public async Task<CustomerReviewResult> UpsertReviewAsync(
        UpsertCustomerReviewCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerPreferenceValidators.ValidateReview(command);
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var ownedCompleted = await dbContext.Appointments.AsNoTracking().AnyAsync(
            item => item.Id == command.AppointmentId &&
                    item.SalonId == identity.SalonId &&
                    item.CustomerId == identity.CustomerId &&
                    item.Status == AppointmentStatuses.Completed,
            cancellationToken);
        if (!ownedCompleted)
            throw new CustomerBookingNotFoundException("Completed booking was not found.");
        var review = await dbContext.CustomerAppointmentReviews.SingleOrDefaultAsync(
            item => item.SalonId == identity.SalonId &&
                    item.CustomerId == identity.CustomerId &&
                    item.AppointmentId == command.AppointmentId,
            cancellationToken);
        if (review is null)
        {
            review = new CustomerAppointmentReview
            {
                SalonId = identity.SalonId,
                CustomerId = identity.CustomerId,
                AppointmentId = command.AppointmentId,
                Rating = command.Rating,
                Comment = NormalizeComment(command.Comment)
            };
            dbContext.CustomerAppointmentReviews.Add(review);
        }
        else
        {
            review.Rating = command.Rating;
            review.Comment = NormalizeComment(command.Comment);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return new CustomerReviewResult(
            review.Id, review.AppointmentId, review.Rating, review.Comment,
            review.UpdatedAtUtc ?? review.CreatedAtUtc);
    }

    public async Task<IReadOnlyCollection<CustomerFavouriteResult>> GetFavouritesAsync(
        string? targetType,
        CancellationToken cancellationToken = default)
    {
        var type = string.IsNullOrWhiteSpace(targetType)
            ? null : CustomerPreferenceValidators.NormalizeTargetType(targetType);
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var favourites = await dbContext.CustomerFavourites.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId &&
                           item.CustomerId == identity.CustomerId &&
                           (type == null || item.TargetType == type))
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var serviceIds = favourites.Where(item => item.TargetType == CustomerFavouriteTargetTypes.Service)
            .Select(item => item.TargetId).ToArray();
        var employeeIds = favourites.Where(item => item.TargetType == CustomerFavouriteTargetTypes.Employee)
            .Select(item => item.TargetId).ToArray();
        var services = await dbContext.Services.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId && serviceIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var employees = await dbContext.Employees.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId && employeeIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        return favourites.Select(item =>
        {
            var names = item.TargetType == CustomerFavouriteTargetTypes.Service && services.TryGetValue(item.TargetId, out var service)
                ? (service.NameEnglish, service.NameArabic)
                : item.TargetType == CustomerFavouriteTargetTypes.Employee && employees.TryGetValue(item.TargetId, out var employee)
                    ? (employee.NameEnglish, employee.NameArabic)
                    : (string.Empty, string.Empty);
            return new CustomerFavouriteResult(
                item.Id, item.TargetType, item.TargetId, names.Item1, names.Item2);
        }).Where(item => item.NameEnglish.Length > 0 || item.NameArabic.Length > 0).ToArray();
    }

    public async Task<CustomerFavouriteResult> AddFavouriteAsync(
        string targetType, Guid targetId, CancellationToken cancellationToken = default)
    {
        var type = CustomerPreferenceValidators.NormalizeTargetType(targetType);
        if (targetId == Guid.Empty)
            throw new CustomerBookingValidationException(
                new Dictionary<string, string[]> { ["targetId"] = ["Favourite target is required."] });
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var names = await ResolveTargetAsync(identity.SalonId, type, targetId, cancellationToken);
        var favourite = await dbContext.CustomerFavourites.SingleOrDefaultAsync(
            item => item.SalonId == identity.SalonId &&
                    item.CustomerId == identity.CustomerId &&
                    item.TargetType == type && item.TargetId == targetId,
            cancellationToken);
        if (favourite is null)
        {
            favourite = new CustomerFavourite
            {
                SalonId = identity.SalonId,
                CustomerId = identity.CustomerId,
                TargetType = type,
                TargetId = targetId
            };
            dbContext.CustomerFavourites.Add(favourite);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return new CustomerFavouriteResult(favourite.Id, type, targetId, names.English, names.Arabic);
    }

    public async Task RemoveFavouriteAsync(
        string targetType, Guid targetId, CancellationToken cancellationToken = default)
    {
        var type = CustomerPreferenceValidators.NormalizeTargetType(targetType);
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var favourite = await dbContext.CustomerFavourites.SingleOrDefaultAsync(
            item => item.SalonId == identity.SalonId &&
                    item.CustomerId == identity.CustomerId &&
                    item.TargetType == type && item.TargetId == targetId,
            cancellationToken);
        if (favourite is null) return;
        dbContext.CustomerFavourites.Remove(favourite);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<(string English, string Arabic)> ResolveTargetAsync(
        Guid salonId, string type, Guid targetId, CancellationToken token)
    {
        if (type == CustomerFavouriteTargetTypes.Service)
        {
            var item = await dbContext.Services.AsNoTracking().Where(value =>
                    value.Id == targetId && value.SalonId == salonId &&
                    value.IsActive && value.DeletedAtUtc == null)
                .Select(value => new { value.NameEnglish, value.NameArabic })
                .SingleOrDefaultAsync(token)
                ?? throw new CustomerBookingNotFoundException("Favourite service was not found.");
            return (item.NameEnglish, item.NameArabic);
        }
        var employee = await dbContext.Employees.AsNoTracking().Where(value =>
                value.Id == targetId && value.SalonId == salonId &&
                value.IsActive && value.DeletedAtUtc == null)
            .Select(value => new { value.NameEnglish, value.NameArabic })
            .SingleOrDefaultAsync(token)
            ?? throw new CustomerBookingNotFoundException("Favourite employee was not found.");
        return (employee.NameEnglish, employee.NameArabic);
    }

    private static string? NormalizeComment(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
