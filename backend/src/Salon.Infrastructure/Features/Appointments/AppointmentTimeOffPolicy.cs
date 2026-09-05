using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Appointments;

/// <summary>
/// Shared appointment-side interpretation of approved employee time off.
/// Full-day requests block the whole local date. When start/end times are present,
/// the same local interval is blocked on every date covered by the request.
/// </summary>
internal static class AppointmentTimeOffPolicy
{
    public static async Task<IReadOnlyCollection<EmployeeTimeOff>> LoadApprovedAsync(
        SalonDbContext dbContext,
        long salonId,
        IReadOnlyCollection<long> employeeIds,
        long branchId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        if (employeeIds.Count == 0)
        {
            return Array.Empty<EmployeeTimeOff>();
        }

        return await dbContext.EmployeeTimeOff
            .AsNoTracking()
            .Where(item =>
                item.SalonId == salonId &&
                employeeIds.Contains(item.EmployeeId) &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Status == EmployeeTimeOffStatuses.Approved &&
                item.StartDate <= to &&
                item.EndDate >= from &&
                (!item.BranchId.HasValue || item.BranchId == branchId))
            .ToListAsync(cancellationToken);
    }

    public static bool Blocks(
        long employeeId,
        long branchId,
        DateOnly date,
        TimeOnly startTime,
        TimeOnly endTime,
        IReadOnlyCollection<EmployeeTimeOff> approvedTimeOff) =>
        approvedTimeOff.Any(item =>
            item.EmployeeId == employeeId &&
            (!item.BranchId.HasValue || item.BranchId == branchId) &&
            item.StartDate <= date &&
            item.EndDate >= date &&
            (!item.StartTime.HasValue ||
             (item.StartTime.Value < endTime && item.EndTime!.Value > startTime)));
}
