using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosSalePricingService
{
    private async Task<PosCustomerSnapshot?> ResolveCustomerAsync(
        PosScope scope,
        long? customerId,
        CancellationToken cancellationToken)
    {
        if (customerId is null)
            return null;

        return await _dbContext.Customers
            .AsNoTracking()
            .Where(customer =>
                customer.Id == customerId &&
                customer.SalonId == scope.SalonId &&
                customer.IsActive &&
                customer.DeletedAtUtc == null)
            .Select(customer => new PosCustomerSnapshot(
                customer.Id,
                customer.Code,
                customer.FullName,
                customer.MobileNormalized))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PosNotFoundException("POS customer was not found.");
    }

    private async Task<SalonAppointment?> ResolveAppointmentAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PosSaleInput sale,
        PosCustomerSnapshot? customer,
        CancellationToken cancellationToken)
    {
        if (sale.AppointmentId is null)
            return null;

        if (!runtime.Features.AppointmentsEnabled)
            throw new PosConflictException("Appointments are disabled for this branch.");

        var appointment = await _dbContext.Appointments
            .Include(item => item.Services.Where(service => service.DeletedAtUtc == null))
                .ThenInclude(service => service.Employees.Where(employee => employee.DeletedAtUtc == null))
                    .ThenInclude(employee => employee.Employee)
            .SingleOrDefaultAsync(item =>
                item.Id == sale.AppointmentId &&
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new PosNotFoundException("POS appointment was not found.");

        if (appointment.Status is not AppointmentStatuses.CheckedIn and not AppointmentStatuses.InService)
        {
            throw new PosConflictException(
                "Only checked-in or in-service appointments can be billed.");
        }
        if (appointment.LocalAppointmentDate != (sale.LocalBusinessDate ?? runtime.TodayLocalDate))
        {
            throw new PosConflictException(
                "Appointment and invoice business dates must match.");
        }
        if (appointment.CustomerId != customer?.Id)
        {
            throw new PosConflictException(
                "Appointment and POS customer identities do not match.");
        }
        if (appointment.CustomerId is null &&
            !string.Equals(
                appointment.GuestName?.Trim(),
                sale.GuestName?.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new PosConflictException(
                "Appointment and POS guest identities do not match.");
        }

        return appointment;
    }
}
