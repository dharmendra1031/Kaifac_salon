using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.CustomerApp;
using KaifacSalon.Application.Features.Customers;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerApp;

public sealed class CustomerProfileService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    ICustomerManagementService customerManagementService) : ICustomerProfileService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly ICustomerManagementService _customerManagementService = customerManagementService;

    public async Task<CustomerProfileResult> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var (_, _, customerId) = await GetCustomerIdentityAsync(cancellationToken);
        var customer = await _dbContext.Customers.AsNoTracking()
            .SingleAsync(item => item.Id == customerId, cancellationToken);
        return Map(customer);
    }

    public async Task<CustomerProfileResult> UpdateAsync(
        UpdateCustomerProfileCommand command,
        CancellationToken cancellationToken = default)
    {
        var (userId, salonId, customerId) = await GetCustomerIdentityAsync(cancellationToken);
        var customer = await _dbContext.Customers.AsNoTracking()
            .SingleAsync(item => item.Id == customerId, cancellationToken);
        var normalizedEmail = NormalizeOptional(command.Email)?.ToLowerInvariant();

        if (normalizedEmail is not null && await _dbContext.AppUsers.AsNoTracking().AnyAsync(
            item => item.SalonId == salonId &&
                    item.Id != userId &&
                    item.EmailNormalized == normalizedEmail &&
                    item.DeletedAtUtc == null,
            cancellationToken))
            throw new CustomerProfileConflictException(
                "This email address is already used by another account.");

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);
            try
            {
                var updated = await _customerManagementService.UpdateCustomerAsync(
                    new UpdateCustomerCommand(
                        customerId, command.FullName, customer.PhotoUrl,
                        customer.MobileNormalized, customer.WhatsAppNormalized,
                        command.Email, command.Gender, command.DateOfBirth,
                        command.PreferredLanguageCode, command.AddressLine1,
                        command.AddressLine2, command.Locality,
                        command.AdministrativeArea, command.PostalCode,
                        customer.Notes, command.VersionNumber),
                    cancellationToken);

                var user = await _dbContext.AppUsers.SingleAsync(
                    item => item.Id == userId, cancellationToken);
                user.FullName = updated.FullName;
                user.EmailNormalized = updated.Email;
                user.AvatarUrl = updated.PhotoUrl;
                user.UpdatedByUserId = userId;
                user.UpdatedAtUtc = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new CustomerProfileResult(
                    updated.Id, updated.Code, updated.FullName, updated.PhotoUrl,
                    updated.Mobile, updated.Email, updated.Gender, updated.DateOfBirth,
                    updated.PreferredLanguageCode, updated.AddressLine1,
                    updated.AddressLine2, updated.Locality,
                    updated.AdministrativeArea, updated.PostalCode,
                    updated.VersionNumber);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private async Task<(Guid UserId, Guid SalonId, Guid CustomerId)> GetCustomerIdentityAsync(
        CancellationToken cancellationToken)
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
            throw new CustomerProfileUnavailableException("Customer authentication is required.");

        var identity = await _dbContext.AppUsers.AsNoTracking()
            .Where(item => item.Id == userId &&
                           item.SalonId == salonId &&
                           item.UserType == "CUSTOMER" &&
                           item.CustomerId != null &&
                           item.IsActive &&
                           item.DeletedAtUtc == null)
            .Select(item => new { CustomerId = item.CustomerId!.Value })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new CustomerProfileUnavailableException(
                "The authenticated account is not a customer account.");

        var customerIsActive = await _dbContext.Customers.AsNoTracking().AnyAsync(item =>
            item.Id == identity.CustomerId && item.SalonId == salonId &&
            item.IsActive && item.DeletedAtUtc == null,
            cancellationToken);
        if (!customerIsActive)
            throw new CustomerProfileUnavailableException("The customer profile is inactive.");

        return (userId, salonId, identity.CustomerId);
    }

    private static CustomerProfileResult Map(Customer item) => new(
        item.Id, item.Code, item.FullName, item.PhotoUrl, item.MobileNormalized,
        item.EmailNormalized, item.Gender, item.DateOfBirth, item.PreferredLanguageCode,
        item.AddressLine1, item.AddressLine2, item.Locality, item.AdministrativeArea,
        item.PostalCode, item.VersionNumber);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
