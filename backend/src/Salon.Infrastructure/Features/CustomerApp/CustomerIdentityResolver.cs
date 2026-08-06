using Salon.Application.Abstractions;
using Salon.Application.Features.CustomerApp;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.CustomerApp;

public sealed class CustomerIdentityResolver(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext) : ICustomerIdentityResolver
{
    public async Task<CustomerAppIdentity> ResolveAsync(
        CancellationToken cancellationToken = default)
    {
        if (!currentUserContext.IsAuthenticated ||
            currentUserContext.UserId is not Guid userId ||
            currentUserContext.SalonId is not Guid salonId)
            throw new CustomerBookingUnavailableException("Customer authentication is required.");

        return await dbContext.AppUsers.AsNoTracking()
            .Where(item => item.Id == userId && item.SalonId == salonId &&
                           item.UserType == "CUSTOMER" && item.CustomerId != null &&
                           item.IsActive && item.DeletedAtUtc == null &&
                           dbContext.Customers.Any(customer =>
                               customer.Id == item.CustomerId &&
                               customer.SalonId == salonId &&
                               customer.IsActive && customer.DeletedAtUtc == null))
            .Select(item => new CustomerAppIdentity(userId, salonId, item.CustomerId!.Value))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new CustomerBookingUnavailableException(
                "The authenticated customer account is unavailable.");
    }
}
