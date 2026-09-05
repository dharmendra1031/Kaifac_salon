using Salon.Application.Features.Appointments;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Appointments;

/// <summary>Maps appointment aggregates into list and detail application contracts.</summary>
public sealed partial class AppointmentManagementService
{
    private static AppointmentSummaryResult MapSummary(SalonAppointment appointment)
    {
        var services = appointment.Services
            .Where(item => item.DeletedAtUtc == null)
            .OrderBy(item => item.DisplayOrder)
            .ToArray();

        return new AppointmentSummaryResult(
            appointment.Id,
            appointment.AppointmentNumber,
            appointment.BranchId,
            appointment.Branch.Code,
            appointment.Branch.Name,
            appointment.CustomerId,
            CustomerDisplayName(appointment),
            appointment.Customer?.MobileNormalized ?? appointment.GuestMobileNormalized,
            appointment.Source,
            appointment.Status,
            appointment.LocalAppointmentDate,
            appointment.LocalStartTimeSnapshot,
            appointment.LocalEndTimeSnapshot,
            appointment.StartAtUtc,
            appointment.EndAtUtc,
            services.Length,
            services
                .SelectMany(item => item.Employees)
                .Where(item => item.DeletedAtUtc == null)
                .Select(item => item.Employee.NameEnglish)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(item => item)
                .ToArray(),
            appointment.VersionNumber);
    }

    private static AppointmentDetailsResult MapDetails(SalonAppointment appointment) =>
        new(
            appointment.Id,
            appointment.AppointmentNumber,
            appointment.BranchId,
            appointment.Branch.Code,
            appointment.Branch.Name,
            appointment.CustomerId,
            appointment.Customer?.Code,
            CustomerDisplayName(appointment),
            appointment.Customer?.MobileNormalized ?? appointment.GuestMobileNormalized,
            appointment.GuestName,
            appointment.GuestMobileNormalized,
            appointment.Source,
            appointment.Status,
            appointment.LocalAppointmentDate,
            appointment.LocalStartTimeSnapshot,
            appointment.LocalEndTimeSnapshot,
            appointment.TimeZoneIdSnapshot,
            appointment.StartAtUtc,
            appointment.EndAtUtc,
            appointment.Notes,
            appointment.CustomerNotesSnapshot,
            appointment.CancellationReason,
            appointment.NoShowReason,
            appointment.CheckedInAtUtc,
            appointment.StartedAtUtc,
            appointment.CompletedAtUtc,
            appointment.CancelledAtUtc,
            appointment.Services
                .Where(item => item.DeletedAtUtc == null)
                .OrderBy(item => item.DisplayOrder)
                .Select(MapService)
                .ToArray(),
            appointment.StatusHistory
                .OrderBy(item => item.ChangedAtUtc)
                .ThenBy(item => item.CreatedAtUtc)
                .Select(item => new AppointmentStatusHistoryResult(
                    item.Id,
                    item.FromStatus,
                    item.ToStatus,
                    item.Reason,
                    item.ChangedAtUtc,
                    item.ChangedByUserId,
                    item.BranchIdSnapshot,
                    item.MetadataJson))
                .ToArray(),
            appointment.VersionNumber);

    private static AppointmentServiceResult MapService(AppointmentService item) =>
        new(
            item.Id,
            item.ServiceId,
            item.ServiceCodeSnapshot,
            item.ServiceNameEnglishSnapshot,
            item.ServiceNameArabicSnapshot,
            item.DurationMinutesSnapshot,
            item.UnitPriceSnapshot,
            item.Quantity,
            item.LineStartAtUtc,
            item.LineEndAtUtc,
            item.Status,
            item.DisplayOrder,
            item.Notes,
            item.Employees
                .Where(employee => employee.DeletedAtUtc == null)
                .OrderByDescending(employee => employee.IsPrimary)
                .ThenBy(employee => employee.Employee.NameEnglish)
                .Select(employee => new AppointmentServiceEmployeeResult(
                    employee.Id,
                    employee.EmployeeId,
                    employee.Employee.Code,
                    employee.Employee.NameEnglish,
                    employee.Employee.NameArabic,
                    employee.IsPrimary,
                    employee.RoleCode,
                    employee.ContributionMethod,
                    employee.ContributionValue,
                    employee.AssignedStartAtUtc,
                    employee.AssignedEndAtUtc,
                    employee.VersionNumber))
                .ToArray(),
            item.VersionNumber);

    private static string CustomerDisplayName(SalonAppointment appointment) =>
        appointment.Customer?.FullName ?? appointment.GuestName ?? "Walk-in guest";
}
