using System.Data;
using Salon.Application.Features.EmployeeOperations;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Appointments;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.EmployeeOperations;

public sealed class AttendanceManagementService(
    SalonDbContext db,
    AttendanceAccessService accessService
) : IAttendanceManagementService
{
    public async Task<AttendanceOptionsResult> GetOptionsAsync(CancellationToken token = default)
    {
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        var branches = await db
            .Branches.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.IsActive
                && x.DeletedAtUtc == null
                && access.ReadableBranchIds.Contains(x.Id)
            )
            .OrderBy(x => x.Name)
            .Select(x => new AttendanceBranchOption(
                x.Id,
                x.Code,
                x.Name,
                access.ManageableBranchIds.Contains(x.Id)
            ))
            .ToListAsync(token);
        var employees = await db
            .Employees.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.IsActive
                && x.DeletedAtUtc == null
                && x.BranchAssignments.Any(a =>
                    a.IsActive
                    && a.DeletedAtUtc == null
                    && access.ReadableBranchIds.Contains(a.BranchId)
                )
            )
            .OrderBy(x => x.NameEnglish)
            .ThenBy(x => x.Code)
            .Select(x => new AttendanceEmployeeOption(
                x.Id,
                x.Code,
                x.NameEnglish,
                x.BranchAssignments.Where(a =>
                        a.IsActive
                        && a.DeletedAtUtc == null
                        && access.ReadableBranchIds.Contains(a.BranchId)
                    )
                    .Select(a => a.BranchId)
                    .ToArray()
            ))
            .ToListAsync(token);
        var today = await db
            .SalonSettings.AsNoTracking()
            .Where(x => x.SalonId == scope.SalonId)
            .Select(x => x.TimeZoneId)
            .SingleAsync(token);
        var localDate = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                TimeZoneInfo.FindSystemTimeZoneById(today)
            )
        );
        return new(localDate, branches, employees);
    }

    public async Task<IReadOnlyCollection<AttendanceResult>> GetAttendanceAsync(
        long? branchId,
        long? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    )
    {
        ValidateRange(from, to);
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        if (branchId is long branch)
            AttendanceAccessService.EnsureReadable(access, branch);
        var query = db
            .AttendanceRecords.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && access.ReadableBranchIds.Contains(x.BranchId)
                && x.LocalAttendanceDate >= from
                && x.LocalAttendanceDate <= to
            );
        if (branchId.HasValue)
            query = query.Where(x => x.BranchId == branchId.Value);
        if (employeeId.HasValue)
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        return await query
            .OrderByDescending(x => x.LocalAttendanceDate)
            .ThenBy(x => x.Employee.NameEnglish)
            .ThenBy(x => x.Id)
            .Select(x => new AttendanceResult(
                x.Id,
                x.BranchId,
                x.EmployeeId,
                x.Employee.Code,
                x.Employee.NameEnglish,
                x.LocalAttendanceDate,
                x.Status,
                x.CheckInAtUtc,
                x.CheckOutAtUtc,
                x.ScheduledMinutes,
                x.WorkedMinutes,
                x.BreakMinutes,
                x.LateMinutes,
                x.OvertimeMinutes,
                x.Source,
                x.Notes,
                x.VersionNumber
            ))
            .ToListAsync(token);
    }

    public async Task<AttendanceResult> SaveAttendanceAsync(
        SaveAttendanceCommand c,
        CancellationToken token = default
    )
    {
        ValidateAttendance(c);
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        AttendanceAccessService.EnsureManageable(access, c.BranchId);
        if (!await ActiveAssignment(scope.SalonId, c.EmployeeId, c.BranchId).AnyAsync(token))
            throw new AttendanceNotFoundException("Employee or branch assignment was not found.");
        var entity = await db
            .AttendanceRecords.Include(x => x.Employee)
            .SingleOrDefaultAsync(
                x =>
                    x.SalonId == scope.SalonId
                    && x.EmployeeId == c.EmployeeId
                    && x.BranchId == c.BranchId
                    && x.LocalAttendanceDate == c.Date,
                token
            );
        if (entity is null)
        {
            if (c.VersionNumber.HasValue)
                throw new AttendanceConflictException(
                    "Attendance record no longer exists. Refresh and retry."
                );
            entity = new AttendanceRecord
            {
                SalonId = scope.SalonId,
                BranchId = c.BranchId,
                EmployeeId = c.EmployeeId,
                LocalAttendanceDate = c.Date,
                Status = NormalizeStatus(c.Status),
                Source = AttendanceSources.Manual,
                CreatedByUserId = scope.UserId,
            };
            db.AttendanceRecords.Add(entity);
        }
        else if (!c.VersionNumber.HasValue || entity.VersionNumber != c.VersionNumber.Value)
            throw new AttendanceConflictException("Attendance record changed. Refresh and retry.");
        entity.Status = NormalizeStatus(c.Status);
        entity.CheckInAtUtc = c.CheckInAtUtc;
        entity.CheckOutAtUtc = c.CheckOutAtUtc;
        entity.ScheduledMinutes = c.ScheduledMinutes;
        entity.WorkedMinutes = c.WorkedMinutes;
        entity.BreakMinutes = c.BreakMinutes;
        entity.LateMinutes = c.LateMinutes;
        entity.OvertimeMinutes = c.OvertimeMinutes;
        entity.Notes = Normalize(c.Notes);
        entity.UpdatedByUserId = scope.UserId;
        await db.SaveChangesAsync(token);
        if (entity.Employee is null)
            await db.Entry(entity).Reference(x => x.Employee).LoadAsync(token);
        return Map(entity);
    }

    public async Task<IReadOnlyCollection<TimeOffResult>> GetTimeOffAsync(
        long? branchId,
        long? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    )
    {
        ValidateRange(from, to);
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        if (branchId is long branch)
            AttendanceAccessService.EnsureReadable(access, branch);
        var query = db
            .EmployeeTimeOff.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.DeletedAtUtc == null
                && x.StartDate <= to
                && x.EndDate >= from
                && (
                    (x.BranchId != null && access.ReadableBranchIds.Contains(x.BranchId.Value))
                    || (
                        x.BranchId == null
                        && x.Employee.BranchAssignments.Any(a =>
                            a.IsActive
                            && a.DeletedAtUtc == null
                            && access.ReadableBranchIds.Contains(a.BranchId)
                        )
                    )
                )
            );
        if (branchId.HasValue)
            query = query.Where(x => x.BranchId == branchId.Value);
        if (employeeId.HasValue)
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        return await query
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.Employee.NameEnglish)
            .ThenBy(x => x.Id)
            .Select(x => new TimeOffResult(
                x.Id,
                x.EmployeeId,
                x.Employee.Code,
                x.Employee.NameEnglish,
                x.BranchId,
                x.StartDate,
                x.EndDate,
                x.StartTime,
                x.EndTime,
                x.Type,
                x.Status,
                x.Reason,
                x.ApprovedAtUtc,
                x.IsActive,
                x.VersionNumber
            ))
            .ToListAsync(token);
    }

    public Task<TimeOffResult> CreateTimeOffAsync(
        CreateTimeOffCommand c,
        CancellationToken token = default
    ) => ExecuteSerializableAsync(async transactionToken =>
    {
        ValidateTimeOff(c);
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, transactionToken);
        if (c.BranchId is long branch)
            AttendanceAccessService.EnsureManageable(access, branch);
        var allowedAssignments = ActiveAssignment(scope.SalonId, c.EmployeeId, c.BranchId)
            .Where(x => access.ManageableBranchIds.Contains(x.BranchId));
        if (!await allowedAssignments.AnyAsync(transactionToken))
            throw new AttendanceNotFoundException(
                "Employee or manageable branch assignment was not found."
            );
        var employee = await db.Employees.SingleAsync(
            x => x.Id == c.EmployeeId && x.SalonId == scope.SalonId,
            transactionToken
        );
        if (
            await db.EmployeeTimeOff.AnyAsync(
                x =>
                    x.SalonId == scope.SalonId
                    && x.EmployeeId == c.EmployeeId
                    && x.DeletedAtUtc == null
                    && x.Status != EmployeeTimeOffStatuses.Rejected
                    && x.Status != EmployeeTimeOffStatuses.Cancelled
                    && x.StartDate <= c.EndDate
                    && x.EndDate >= c.StartDate,
                transactionToken
            )
        )
            throw new AttendanceConflictException("Employee already has overlapping time off.");
        var entity = new EmployeeTimeOff
        {
            SalonId = scope.SalonId,
            EmployeeId = c.EmployeeId,
            BranchId = c.BranchId,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            StartTime = c.StartTime,
            EndTime = c.EndTime,
            Type = c.Type.Trim().ToUpperInvariant(),
            Status = EmployeeTimeOffStatuses.Pending,
            Reason = c.Reason.Trim(),
            CreatedByUserId = scope.UserId,
        };
        db.EmployeeTimeOff.Add(entity);
        await db.SaveChangesAsync(transactionToken);
        entity.Employee = employee;
        return Map(entity);
    }, token);

    public Task<TimeOffResult> DecideTimeOffAsync(
        long id,
        DecideTimeOffCommand c,
        CancellationToken token = default
    ) => ExecuteSerializableAsync(async transactionToken =>
    {
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, transactionToken);
        var status = NormalizeStatus(c.Status);
        if (
            status
            is not (
                EmployeeTimeOffStatuses.Approved
                or EmployeeTimeOffStatuses.Rejected
                or EmployeeTimeOffStatuses.Cancelled
            )
        )
            throw new AttendanceValidationException(
                "Decision must be APPROVED, REJECTED, or CANCELLED."
            );
        var entity =
            await db
                .EmployeeTimeOff.Include(x => x.Employee)
                    .ThenInclude(x => x.BranchAssignments)
                .SingleOrDefaultAsync(
                    x => x.Id == id && x.SalonId == scope.SalonId && x.DeletedAtUtc == null,
                    transactionToken
                )
            ?? throw new AttendanceNotFoundException("Time-off request not found.");
        var manageable = entity.BranchId is long branch
            ? access.ManageableBranchIds.Contains(branch)
            : entity.Employee.BranchAssignments.Any(x =>
                x.IsActive
                && x.DeletedAtUtc == null
                && access.ManageableBranchIds.Contains(x.BranchId)
            );
        if (!manageable)
            throw new AttendanceNotFoundException(
                "Time-off request was not found or cannot be managed."
            );
        if (entity.VersionNumber != c.VersionNumber)
            throw new AttendanceConflictException("Time-off request changed. Refresh and retry.");
        if (entity.Status != EmployeeTimeOffStatuses.Pending)
            throw new AttendanceConflictException("Only pending time-off requests can be decided.");

        if (status == EmployeeTimeOffStatuses.Approved)
        {
            await EnsureNoAppointmentConflictAsync(scope.SalonId, entity, transactionToken);
        }

        entity.Status = status;
        entity.UpdatedByUserId = scope.UserId;
        if (status == EmployeeTimeOffStatuses.Approved)
        {
            entity.ApprovedByUserId = scope.UserId;
            entity.ApprovedAtUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(transactionToken);
        return Map(entity);
    }, token);

    private async Task EnsureNoAppointmentConflictAsync(
        long salonId,
        EmployeeTimeOff timeOff,
        CancellationToken token)
    {
        var reservations = await db.AppointmentServiceEmployees
            .AsNoTracking()
            .Where(x =>
                x.SalonId == salonId &&
                x.EmployeeId == timeOff.EmployeeId &&
                x.DeletedAtUtc == null &&
                x.AppointmentService.DeletedAtUtc == null &&
                x.AppointmentService.Appointment.DeletedAtUtc == null &&
                x.AppointmentService.Appointment.Status != AppointmentStatuses.Completed &&
                x.AppointmentService.Appointment.Status != AppointmentStatuses.Cancelled &&
                x.AppointmentService.Appointment.Status != AppointmentStatuses.NoShow &&
                x.AppointmentService.Appointment.LocalAppointmentDate >= timeOff.StartDate &&
                x.AppointmentService.Appointment.LocalAppointmentDate <= timeOff.EndDate &&
                (!timeOff.BranchId.HasValue ||
                 x.AppointmentService.Appointment.BranchId == timeOff.BranchId.Value))
            .Select(x => new AppointmentReservation(
                x.AppointmentService.Appointment.AppointmentNumber,
                x.AppointmentService.Appointment.BranchId,
                x.AppointmentService.Appointment.LocalAppointmentDate,
                x.AppointmentService.Appointment.TimeZoneIdSnapshot,
                x.AssignedStartAtUtc,
                x.AssignedEndAtUtc))
            .ToListAsync(token);

        foreach (var reservation in reservations)
        {
            var timeZone = ResolveTimeZone(reservation.TimeZoneId);
            var localStart = TimeZoneInfo.ConvertTimeFromUtc(reservation.StartAtUtc, timeZone);
            var localEnd = TimeZoneInfo.ConvertTimeFromUtc(reservation.EndAtUtc, timeZone);
            if (!AppointmentTimeOffPolicy.Blocks(
                    timeOff.EmployeeId,
                    reservation.BranchId,
                    reservation.LocalDate,
                    TimeOnly.FromDateTime(localStart),
                    TimeOnly.FromDateTime(localEnd),
                    new[] { timeOff }))
            {
                continue;
            }

            throw new AttendanceConflictException(
                $"Cannot approve time off because appointment '{reservation.AppointmentNumber}' already uses this employee during the requested period."
            );
        }
    }

    private IQueryable<EmployeeBranchAssignment> ActiveAssignment(
        long salonId,
        long employeeId,
        long? branchId
    ) =>
        db.EmployeeBranchAssignments.Where(x =>
            x.SalonId == salonId
            && x.EmployeeId == employeeId
            && (!branchId.HasValue || x.BranchId == branchId.Value)
            && x.IsActive
            && x.DeletedAtUtc == null
            && x.Employee.IsActive
            && x.Employee.DeletedAtUtc == null
            && x.Branch.IsActive
            && x.Branch.DeletedAtUtc == null
        );

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken token)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                token);
            try
            {
                var result = await operation(token);
                await transaction.CommitAsync(token);
                return result;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // Original business/database exception ko preserve karna hai.
                }
                db.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new AttendanceConflictException(
                "An existing appointment has an invalid timezone snapshot."
            );
        }
        catch (InvalidTimeZoneException)
        {
            throw new AttendanceConflictException(
                "An existing appointment has an invalid timezone snapshot."
            );
        }
    }

    private static void ValidateRange(DateOnly from, DateOnly to)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366)
            throw new AttendanceValidationException("Invalid date range.");
    }

    private static void ValidateAttendance(SaveAttendanceCommand c)
    {
        var s = NormalizeStatus(c.Status);
        if (
            s
            is not (
                AttendanceStatuses.Present
                or AttendanceStatuses.Absent
                or AttendanceStatuses.Leave
                or AttendanceStatuses.HalfDay
            )
        )
            throw new AttendanceValidationException("Invalid attendance status.");
        if (
            new[]
            {
                c.ScheduledMinutes,
                c.WorkedMinutes,
                c.BreakMinutes,
                c.LateMinutes,
                c.OvertimeMinutes,
            }.Any(x => x is < 0 or > 1440)
        )
            throw new AttendanceValidationException(
                "Attendance minutes must be between 0 and 1440."
            );
        if (
            c.CheckOutAtUtc.HasValue
            && (!c.CheckInAtUtc.HasValue || c.CheckOutAtUtc < c.CheckInAtUtc)
        )
            throw new AttendanceValidationException("Check-out requires a valid check-in.");

        // Payroll ko impossible attendance combinations feed nahi hone dene hain.
        if (c.BreakMinutes > c.WorkedMinutes)
            throw new AttendanceValidationException("Break minutes cannot exceed worked minutes.");
        if (c.LateMinutes > c.ScheduledMinutes)
            throw new AttendanceValidationException("Late minutes cannot exceed scheduled minutes.");
        if (c.WorkedMinutes > c.ScheduledMinutes + c.OvertimeMinutes)
            throw new AttendanceValidationException(
                "Worked minutes cannot exceed scheduled plus overtime minutes."
            );

        if (s is AttendanceStatuses.Absent or AttendanceStatuses.Leave)
        {
            if (
                c.WorkedMinutes != 0
                || c.BreakMinutes != 0
                || c.LateMinutes != 0
                || c.OvertimeMinutes != 0
                || c.CheckInAtUtc.HasValue
                || c.CheckOutAtUtc.HasValue
            )
                throw new AttendanceValidationException(
                    "Absent or leave attendance cannot contain work, break, late, overtime, check-in, or check-out values."
                );
        }
    }

    private static void ValidateTimeOff(CreateTimeOffCommand c)
    {
        ValidateRange(c.StartDate, c.EndDate);
        var type = NormalizeStatus(c.Type);
        if (
            type
            is not (
                EmployeeTimeOffTypes.AnnualLeave
                or EmployeeTimeOffTypes.SickLeave
                or EmployeeTimeOffTypes.UnpaidLeave
                or EmployeeTimeOffTypes.Other
            )
        )
            throw new AttendanceValidationException("Invalid time-off type.");
        if (
            (c.StartTime.HasValue || c.EndTime.HasValue)
            && (!c.StartTime.HasValue || !c.EndTime.HasValue || c.StartTime >= c.EndTime)
        )
            throw new AttendanceValidationException(
                "Partial-day time off requires a valid start and end time."
            );
        if (string.IsNullOrWhiteSpace(c.Reason) || c.Reason.Trim().Length > 1000)
            throw new AttendanceValidationException(
                "Reason is required and cannot exceed 1000 characters."
            );
    }

    private static string NormalizeStatus(string value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static AttendanceResult Map(AttendanceRecord x) =>
        new(
            x.Id,
            x.BranchId,
            x.EmployeeId,
            x.Employee.Code,
            x.Employee.NameEnglish,
            x.LocalAttendanceDate,
            x.Status,
            x.CheckInAtUtc,
            x.CheckOutAtUtc,
            x.ScheduledMinutes,
            x.WorkedMinutes,
            x.BreakMinutes,
            x.LateMinutes,
            x.OvertimeMinutes,
            x.Source,
            x.Notes,
            x.VersionNumber
        );

    private static TimeOffResult Map(EmployeeTimeOff x) =>
        new(
            x.Id,
            x.EmployeeId,
            x.Employee.Code,
            x.Employee.NameEnglish,
            x.BranchId,
            x.StartDate,
            x.EndDate,
            x.StartTime,
            x.EndTime,
            x.Type,
            x.Status,
            x.Reason,
            x.ApprovedAtUtc,
            x.IsActive,
            x.VersionNumber
        );

    private sealed record AppointmentReservation(
        string AppointmentNumber,
        long BranchId,
        DateOnly LocalDate,
        string TimeZoneId,
        DateTime StartAtUtc,
        DateTime EndAtUtc);
}
