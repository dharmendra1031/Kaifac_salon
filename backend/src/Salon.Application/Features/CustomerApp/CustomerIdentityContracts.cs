namespace Salon.Application.Features.CustomerApp;

public sealed record CustomerAppIdentity(long UserId, long SalonId, long CustomerId);

public interface ICustomerIdentityResolver
{
    Task<CustomerAppIdentity> ResolveAsync(CancellationToken cancellationToken = default);
}
