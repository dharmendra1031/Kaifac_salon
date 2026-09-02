using Salon.Application.Abstractions;
using Salon.Application.Features.Customers;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Customers;

public sealed class AppointmentAwareCustomerManagementService(
    CustomerManagementService innerService,
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : ICustomerManagementService
{
    private readonly CustomerManagementService _innerService = innerService;
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public Task<CustomerOptionsResult> GetOptionsAsync(CancellationToken cancellationToken = default) =>
        _innerService.GetOptionsAsync(cancellationToken);

    public Task<CustomerListResult> GetCustomersAsync(
        int page,
        int pageSize,
        bool includeInactive,
        int? birthdayMonth,
        string? search,
        CancellationToken cancellationToken = default) =>
        _innerService.GetCustomersAsync(page, pageSize, includeInactive, birthdayMonth, search, cancellationToken);

    public Task<CustomerResult> GetCustomerAsync(long id, CancellationToken cancellationToken = default) =>
        _innerService.GetCustomerAsync(id, cancellationToken);

    public Task<CustomerResult> CreateCustomerAsync(
        CreateCustomerCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateCustomerAsync(command, cancellationToken);

    public Task<CustomerResult> UpdateCustomerAsync(
        UpdateCustomerCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateCustomerAsync(command, cancellationToken);

    public async Task<CustomerResult> ChangeCustomerStatusAsync(
        ChangeCustomerStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!command.IsActive && _currentUserContext.SalonId is long salonId)
        {
            // Active appointment reh gaya to inactive customer POS me resolve nahi hota; deactivation se pehle lifecycle close karna zaroori hai.
            var hasActiveAppointment = await _dbContext.Appointments.AsNoTracking().AnyAsync(
                item => item.SalonId == salonId &&
                        item.CustomerId == command.Id &&
                        item.DeletedAtUtc == null &&
                        item.Status != AppointmentStatuses.Completed &&
                        item.Status != AppointmentStatuses.Cancelled &&
                        item.Status != AppointmentStatuses.NoShow,
                cancellationToken);

            if (hasActiveAppointment)
            {
                throw new CustomerManagementConflictException(
                    "Customer has an active appointment. Complete, cancel or mark it no-show before deactivating the customer.");
            }
        }

        return await _innerService.ChangeCustomerStatusAsync(command, cancellationToken);
    }
}
