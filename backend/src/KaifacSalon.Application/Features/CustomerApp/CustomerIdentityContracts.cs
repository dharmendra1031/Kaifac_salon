namespace KaifacSalon.Application.Features.CustomerApp;

public sealed record CustomerAppIdentity(Guid UserId, Guid SalonId, Guid CustomerId);

public interface ICustomerIdentityResolver
{
    Task<CustomerAppIdentity> ResolveAsync(CancellationToken cancellationToken = default);
}
