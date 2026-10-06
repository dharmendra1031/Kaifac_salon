using Salon.Application.Features.Employees;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Employees;

/// <summary>
/// Employee shift scheduling and overlap protection.
/// </summary>
public sealed partial class EmployeeManagementService
{
    public async Task<IReadOnlyCollection<EmployeeShiftResult>> GetShiftsAsync(
        long? employeeId,
        long? branchId,
        DateOnly from,
        DateOnly to,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366)
        {
            throw Validation(
                "to",
                "Shift date range must be valid and cannot exceed 366 days.");
        }

        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateReadableBranch(access, branchId);

        var query = _dbContext.EmployeeShifts
            .AsNoTracking()
            .Include(item => item.Branch)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                item.ShiftDate >= from &&
                item.ShiftDate <= to &&
                (includeInactive || item.IsActive) &&
                access.ReadableBranchIds.Contains(item.BranchId));

        if (employeeId.HasValue)
        {
            query = query.Where(item => item.EmployeeId == employeeId.Value);
        }

        if (branchId.HasValue)
        {
            query = query.Where(item => item.BranchId == branchId.Value);
        }

        var shifts = await query
            .OrderBy(item => item.ShiftDate)
            .ThenBy(item => item.StartTime)
            .ToListAsync(cancellationToken);

        return shifts.Select(MapShift).ToArray();
    }

    public Task<EmployeeShiftResult> CreateShiftAsync(
        CreateEmployeeShiftCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            ValidateManageableBranch(access, command.BranchId);
            await EnsureShiftsEnabledAsync(scope.SalonId, command.BranchId, token);

            var employee = await GetEmployeeEntityAsync(
                scope.SalonId,
                command.EmployeeId,
                asTracking: false,
                token);
            EnsureEmployeeAssignedToBranch(employee, command.BranchId);

            await EnsureNoShiftOverlapAsync(
                scope.SalonId,
                command.EmployeeId,
                command.ShiftDate,
                command.StartTime,
                command.EndTime,
                excludedId: null,
                token);

            var branch = await GetBranchAsync(scope.SalonId, command.BranchId, token);
            var shift = new EmployeeShift
            {
                SalonId = scope.SalonId,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                Branch = branch,
                ShiftDate = command.ShiftDate,
                StartTime = command.StartTime,
                EndTime = command.EndTime,
                BreakMinutes = command.BreakMinutes,
                CreatedByUserId = scope.UserId
            };

            _dbContext.EmployeeShifts.Add(shift);
            await SaveWithWriteHandlingAsync(
                "An overlapping employee shift already exists.",
                token);

            AddAudit(
                scope,
                shift.BranchId,
                "EMPLOYEE_SHIFT_CREATED",
                nameof(EmployeeShift),
                shift.Id,
                new
                {
                    shift.EmployeeId,
                    shift.BranchId,
                    shift.ShiftDate,
                    shift.StartTime,
                    shift.EndTime,
                    shift.BreakMinutes
                });

            await SaveWithWriteHandlingAsync(
                "An overlapping employee shift already exists.",
                token);

            return MapShift(shift);
        }, cancellationToken);

    public Task<EmployeeShiftResult> UpdateShiftAsync(
        UpdateEmployeeShiftCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            ValidateManageableBranch(access, command.BranchId);
            await EnsureShiftsEnabledAsync(scope.SalonId, command.BranchId, token);

            var shift = await _dbContext.EmployeeShifts
                .Include(item => item.Branch)
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                    token)
                ?? throw new EmployeeManagementNotFoundException(
                    "Employee shift was not found.");

            ValidateManageableBranch(access, shift.BranchId);
            EnsureVersion(shift.VersionNumber, command.VersionNumber);
            if (shift.EmployeeId != command.EmployeeId)
            {
                throw new EmployeeManagementConflictException(
                    "The employee of an existing shift cannot be changed. Create a new shift for another employee.");
            }

            var employee = await GetEmployeeEntityAsync(
                scope.SalonId,
                shift.EmployeeId,
                asTracking: false,
                token);
            EnsureEmployeeAssignedToBranch(employee, command.BranchId);

            await EnsureNoShiftOverlapAsync(
                scope.SalonId,
                shift.EmployeeId,
                command.ShiftDate,
                command.StartTime,
                command.EndTime,
                shift.Id,
                token);

            SetOriginalVersion(shift, command.VersionNumber);
            shift.BranchId = command.BranchId;
            shift.Branch = await GetBranchAsync(scope.SalonId, command.BranchId, token);
            shift.ShiftDate = command.ShiftDate;
            shift.StartTime = command.StartTime;
            shift.EndTime = command.EndTime;
            shift.BreakMinutes = command.BreakMinutes;
            shift.UpdatedByUserId = scope.UserId;

            AddAudit(
                scope,
                shift.BranchId,
                "EMPLOYEE_SHIFT_UPDATED",
                nameof(EmployeeShift),
                shift.Id,
                new
                {
                    shift.EmployeeId,
                    shift.BranchId,
                    shift.ShiftDate,
                    shift.StartTime,
                    shift.EndTime,
                    shift.BreakMinutes
                });

            await SaveWithConcurrencyHandlingAsync(token);
            return MapShift(shift);
        }, cancellationToken);

    public Task<EmployeeShiftResult> ChangeShiftStatusAsync(
        ChangeEmployeeShiftStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            var shift = await _dbContext.EmployeeShifts
                .Include(item => item.Branch)
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                    token)
                ?? throw new EmployeeManagementNotFoundException(
                    "Employee shift was not found.");

            ValidateManageableBranch(access, shift.BranchId);
            EnsureVersion(shift.VersionNumber, command.VersionNumber);
            if (command.IsActive)
            {
                await EnsureShiftsEnabledAsync(scope.SalonId, shift.BranchId, token);
                var employee = await GetEmployeeEntityAsync(
                    scope.SalonId,
                    shift.EmployeeId,
                    asTracking: false,
                    token);
                EnsureEmployeeAssignedToBranch(employee, shift.BranchId);

                await EnsureNoShiftOverlapAsync(
                    scope.SalonId,
                    shift.EmployeeId,
                    shift.ShiftDate,
                    shift.StartTime,
                    shift.EndTime,
                    shift.Id,
                    token);
            }

            SetOriginalVersion(shift, command.VersionNumber);
            shift.IsActive = command.IsActive;
            shift.UpdatedByUserId = scope.UserId;
            AddAudit(
                scope,
                shift.BranchId,
                command.IsActive
                    ? "EMPLOYEE_SHIFT_ACTIVATED"
                    : "EMPLOYEE_SHIFT_DEACTIVATED",
                nameof(EmployeeShift),
                shift.Id,
                new { shift.EmployeeId, shift.ShiftDate });

            await SaveWithConcurrencyHandlingAsync(token);
            return MapShift(shift);
        }, cancellationToken);

    private async Task EnsureNoShiftOverlapAsync(
        long salonId,
        long employeeId,
        DateOnly shiftDate,
        TimeOnly startTime,
        TimeOnly endTime,
        long? excludedId,
        CancellationToken cancellationToken)
    {
        var overlap = await _dbContext.EmployeeShifts
            .AsNoTracking()
            .AnyAsync(
                item =>
                    item.SalonId == salonId &&
                    item.EmployeeId == employeeId &&
                    item.ShiftDate == shiftDate &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    (!excludedId.HasValue || item.Id != excludedId.Value) &&
                    item.StartTime < endTime &&
                    item.EndTime > startTime,
                cancellationToken);

        if (overlap)
        {
            throw new EmployeeManagementConflictException(
                "An active employee shift already overlaps this date and time.");
        }
    }

    private async Task<Branch> GetBranchAsync(
        long salonId,
        long branchId,
        CancellationToken cancellationToken) =>
        await _dbContext.Branches.SingleOrDefaultAsync(
            item =>
                item.Id == branchId &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null,
            cancellationToken)
        ?? throw new EmployeeManagementNotFoundException("Branch was not found.");

    private static void EnsureEmployeeAssignedToBranch(
        EmployeeProfile employee,
        long branchId)
    {
        EnsureActiveEmployeeForScheduling(employee);

        if (!employee.BranchAssignments.Any(item =>
                item.BranchId == branchId &&
                item.IsActive &&
                item.DeletedAtUtc == null))
        {
            throw new EmployeeManagementConflictException(
                "The active employee must be assigned to the selected branch before branch-specific availability or shifts can be saved.");
        }
    }
}
