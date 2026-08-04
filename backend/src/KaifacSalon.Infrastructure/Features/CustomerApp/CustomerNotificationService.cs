using KaifacSalon.Application.Features.CustomerApp;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerApp;

public sealed class CustomerNotificationService(
    KaifacSalonDbContext dbContext,
    ICustomerIdentityResolver identityResolver) : ICustomerNotificationService
{
    public async Task<CustomerNotificationPageResult> GetNotificationsAsync(
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        CustomerNotificationValidators.ValidatePage(page, pageSize);
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var query = OwnedQuery(identity);
        var total = await query.CountAsync(cancellationToken);
        var unread = await query.CountAsync(item => item.ReadAtUtc == null, cancellationToken);
        var items = await query.OrderByDescending(item => item.OccurredAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new CustomerNotificationResult(
                item.Id, item.Type, item.Title, item.Message, item.ActionType,
                item.ActionReferenceId, item.OccurredAtUtc, item.ReadAtUtc))
            .ToArrayAsync(cancellationToken);
        return new CustomerNotificationPageResult(
            items, page, pageSize, total,
            total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize), unread);
    }

    public async Task MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        if (notificationId == Guid.Empty)
            throw new CustomerBookingNotFoundException("Notification was not found.");
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var item = await OwnedQuery(identity, tracking: true)
            .SingleOrDefaultAsync(value => value.Id == notificationId, cancellationToken)
            ?? throw new CustomerBookingNotFoundException("Notification was not found.");
        if (item.ReadAtUtc is null)
        {
            item.ReadAtUtc = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var now = DateTime.UtcNow;
        await OwnedQuery(identity).Where(item => item.ReadAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.ReadAtUtc, now)
                .SetProperty(item => item.UpdatedAtUtc, now), cancellationToken);
    }

    public async Task RegisterDeviceAsync(
        RegisterCustomerDeviceCommand command,
        CancellationToken cancellationToken = default)
    {
        command = CustomerNotificationValidators.Normalize(command);
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var item = await dbContext.CustomerDeviceRegistrations
            .SingleOrDefaultAsync(value => value.SalonId == identity.SalonId &&
                value.CustomerId == identity.CustomerId &&
                value.InstallationId == command.InstallationId, cancellationToken);
        if (item is null)
        {
            item = new CustomerDeviceRegistration
            {
                SalonId = identity.SalonId,
                CustomerId = identity.CustomerId,
                InstallationId = command.InstallationId,
                Platform = command.Platform,
                PushToken = command.PushToken,
                AppVersion = command.AppVersion,
                LastSeenAtUtc = DateTime.UtcNow
            };
            dbContext.CustomerDeviceRegistrations.Add(item);
        }
        else
        {
            item.Platform = command.Platform;
            item.PushToken = command.PushToken;
            item.AppVersion = command.AppVersion;
            item.LastSeenAtUtc = DateTime.UtcNow;
            item.IsActive = true;
            item.DeletedAtUtc = null;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveDeviceAsync(string installationId, CancellationToken cancellationToken = default)
    {
        var normalized = installationId.Trim();
        if (normalized.Length is < 8 or > 160)
            throw new CustomerBookingValidationException(
                new Dictionary<string, string[]> { ["installationId"] = ["Installation id is invalid."] });
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var item = await dbContext.CustomerDeviceRegistrations.SingleOrDefaultAsync(
            value => value.SalonId == identity.SalonId &&
                     value.CustomerId == identity.CustomerId &&
                     value.InstallationId == normalized, cancellationToken);
        if (item is null || item.DeletedAtUtc is not null) return;
        item.IsActive = false;
        item.DeletedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<CustomerNotification> OwnedQuery(
        CustomerAppIdentity identity, bool tracking = false)
    {
        IQueryable<CustomerNotification> query = dbContext.CustomerNotifications;
        if (!tracking) query = query.AsNoTracking();
        return query.Where(item => item.SalonId == identity.SalonId &&
                                   item.CustomerId == identity.CustomerId);
    }
}
