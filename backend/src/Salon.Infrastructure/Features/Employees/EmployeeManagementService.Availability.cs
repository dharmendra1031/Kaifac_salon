using Salon.Application.Features.Employees;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Employees;

/// <summary>
/// Employee availability rules and overlap protection.
/// </summary>
public sealed partial class EmployeeManagementService
{
    public async Task<IReadOnlyCollection<EmployeeAvailabilityRuleResult>> GetAvailabilityRulesAsync(
        long employeeId,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var employee = await GetEmployeeEntityAsync(
            scope.SalonId,
            employeeId,
            asTracking: false,
            cancellationToken);
        EnsureReadableEmployee(employee, access);

        var rules = await _dbContext.EmployeeAvailabilityRules
            .AsNoTracking()
            .Include(item => item.Branch)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.EmployeeId == employeeId &&
                item.DeletedAtUtc == null &&
                (includeInactive || item.IsActive) &&
                (!item.BranchId.HasValue || access.ReadableBranchIds.Contains(item.BranchId.Value)))
            .OrderBy(item => item.DayOfWeek)
            .ThenBy(item => item.StartTime)
            .ThenByDescending(item => item.EffectiveFrom)
            .ToListAsync(cancellationToken);

        return rules.Select(MapAvailability).ToArray();
    }

    public Task<EmployeeAvailabilityRuleResult> CreateAvailabilityRuleAsync(
        CreateEmployeeAvailabilityRuleCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            var employee = await GetEmployeeEntityAsync(
                scope.SalonId,
                command.EmployeeId,
                asTracking: false,
                token);

            EnsureManageableEmployee(employee, access);
            EnsureActiveEmployeeForScheduling(employee);
            ValidateManageableOptionalBranch(access, command.BranchId);
            if (command.BranchId is long branchId)
            {
                await EnsureAvailabilityEnabledAsync(scope.SalonId, branchId, token);
                EnsureEmployeeAssignedToBranch(employee, branchId);
            }
            else
            {
                await EnsureAnyAvailabilityEnabledAsync(scope.SalonId, employee, token);
            }

            await EnsureNoAvailabilityOverlapAsync(
                scope.SalonId,
                command.EmployeeId,
                command.BranchId,
                command.DayOfWeek,
                command.StartTime,
                command.EndTime,
                command.EffectiveFrom,
                command.EffectiveTo,
                excludedId: null,
                token);

            var rule = new EmployeeAvailabilityRule
            {
                SalonId = scope.SalonId,
                EmployeeId = employee.Id,
                BranchId = command.BranchId,
                DayOfWeek = command.DayOfWeek,
                StartTime = command.StartTime,
                EndTime = command.EndTime,
                EffectiveFrom = command.EffectiveFrom,
                EffectiveTo = command.EffectiveTo,
                IsAvailable = command.IsAvailable,
                CreatedByUserId = scope.UserId
            };

            _dbContext.EmployeeAvailabilityRules.Add(rule);
            await SaveWithWriteHandlingAsync(
                "An overlapping employee availability rule already exists.",
                token);

            AddAudit(
                scope,
                command.BranchId,
                "EMPLOYEE_AVAILABILITY_CREATED",
                nameof(EmployeeAvailabilityRule),
                rule.Id,
                new
                {
                    rule.EmployeeId,
                    rule.BranchId,
                    rule.DayOfWeek,
                    rule.StartTime,
                    rule.EndTime,
                    rule.EffectiveFrom,
                    rule.EffectiveTo,
                    rule.IsAvailable
                });

            await SaveWithWriteHandlingAsync(
                "An overlapping employee availability rule already exists.",
                token);

            if (rule.BranchId.HasValue)
            {
                rule.Branch = await GetBranchAsync(scope.SalonId, rule.BranchId.Value, token);
            }

            return MapAvailability(rule);
        }, cancellationToken);

    public Task<EmployeeAvailabilityRuleResult> UpdateAvailabilityRuleAsync(
        UpdateEmployeeAvailabilityRuleCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            var rule = await _dbContext.EmployeeAvailabilityRules
                .Include(item => item.Branch)
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                    token)
                ?? throw new EmployeeManagementNotFoundException(
                    "Employee availability rule was not found.");

            if (rule.EmployeeId != command.EmployeeId)
            {
                throw new EmployeeManagementConflictException(
                    "The employee of an existing availability rule cannot be changed. Create a new rule for another employee.");
            }

            var employee = await GetEmployeeEntityAsync(
                scope.SalonId,
                rule.EmployeeId,
                asTracking: false,
                token);
            EnsureManageableEmployee(employee, access);
            EnsureActiveEmployeeForScheduling(employee);
            ValidateManageableOptionalBranch(access, command.BranchId);
            if (command.BranchId is long branchId)
            {
                await EnsureAvailabilityEnabledAsync(scope.SalonId, branchId, token);
                EnsureEmployeeAssignedToBranch(employee, branchId);
            }
            else
            {
                await EnsureAnyAvailabilityEnabledAsync(scope.SalonId, employee, token);
            }

            EnsureVersion(rule.VersionNumber, command.VersionNumber);
            await EnsureNoAvailabilityOverlapAsync(
                scope.SalonId,
                rule.EmployeeId,
                command.BranchId,
                command.DayOfWeek,
                command.StartTime,
                command.EndTime,
                command.EffectiveFrom,
                command.EffectiveTo,
                rule.Id,
                token);

            SetOriginalVersion(rule, command.VersionNumber);
            rule.BranchId = command.BranchId;
            rule.DayOfWeek = command.DayOfWeek;
            rule.StartTime = command.StartTime;
            rule.EndTime = command.EndTime;
            rule.EffectiveFrom = command.EffectiveFrom;
            rule.EffectiveTo = command.EffectiveTo;
            rule.IsAvailable = command.IsAvailable;
            rule.UpdatedByUserId = scope.UserId;

            AddAudit(
                scope,
                command.BranchId,
                "EMPLOYEE_AVAILABILITY_UPDATED",
                nameof(EmployeeAvailabilityRule),
                rule.Id,
                new
                {
                    rule.EmployeeId,
                    rule.BranchId,
                    rule.DayOfWeek,
                    rule.StartTime,
                    rule.EndTime,
                    rule.EffectiveFrom,
                    rule.EffectiveTo,
                    rule.IsAvailable
                });

            await SaveWithConcurrencyHandlingAsync(token);
            rule.Branch = rule.BranchId.HasValue
                ? await GetBranchAsync(scope.SalonId, rule.BranchId.Value, token)
                : null;

            return MapAvailability(rule);
        }, cancellationToken);

    public Task<EmployeeAvailabilityRuleResult> ChangeAvailabilityRuleStatusAsync(
        ChangeEmployeeAvailabilityStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            var rule = await _dbContext.EmployeeAvailabilityRules
                .Include(item => item.Branch)
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                    token)
                ?? throw new EmployeeManagementNotFoundException(
                    "Employee availability rule was not found.");

            var employee = await GetEmployeeEntityAsync(
                scope.SalonId,
                rule.EmployeeId,
                asTracking: false,
                token);
            EnsureManageableEmployee(employee, access);
            EnsureVersion(rule.VersionNumber, command.VersionNumber);

            if (command.IsActive)
            {
                EnsureActiveEmployeeForScheduling(employee);
                if (rule.BranchId is long branchId)
                {
                    await EnsureAvailabilityEnabledAsync(scope.SalonId, branchId, token);
                    EnsureEmployeeAssignedToBranch(employee, branchId);
                }
                else
                {
                    await EnsureAnyAvailabilityEnabledAsync(scope.SalonId, employee, token);
                }

                await EnsureNoAvailabilityOverlapAsync(
                    scope.SalonId,
                    rule.EmployeeId,
                    rule.BranchId,
                    rule.DayOfWeek,
                    rule.StartTime,
                    rule.EndTime,
                    rule.EffectiveFrom,
                    rule.EffectiveTo,
                    rule.Id,
                    token);
            }

            SetOriginalVersion(rule, command.VersionNumber);
            rule.IsActive = command.IsActive;
            rule.UpdatedByUserId = scope.UserId;
            AddAudit(
                scope,
                rule.BranchId,
                command.IsActive
                    ? "EMPLOYEE_AVAILABILITY_ACTIVATED"
                    : "EMPLOYEE_AVAILABILITY_DEACTIVATED",
                nameof(EmployeeAvailabilityRule),
                rule.Id,
                new { rule.EmployeeId });

            await SaveWithConcurrencyHandlingAsync(token);
            return MapAvailability(rule);
        }, cancellationToken);

    private async Task EnsureNoAvailabilityOverlapAsync(
        long salonId,
        long employeeId,
        long? branchId,
        int dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        long? excludedId,
        CancellationToken cancellationToken)
    {
        var endDate = effectiveTo ?? DateOnly.MaxValue;
        var overlap = await _dbContext.EmployeeAvailabilityRules
            .AsNoTracking()
            .AnyAsync(
                item =>
                    item.SalonId == salonId &&
                    item.EmployeeId == employeeId &&
                    item.BranchId == branchId &&
                    item.DayOfWeek == dayOfWeek &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    (!excludedId.HasValue || item.Id != excludedId.Value) &&
                    item.EffectiveFrom <= endDate &&
                    (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= effectiveFrom) &&
                    item.StartTime < endTime &&
                    item.EndTime > startTime,
                cancellationToken);

        if (overlap)
        {
            throw new EmployeeManagementConflictException(
                "An active availability rule already overlaps this employee, scope, day, time and effective-date range.");
        }
    }

    private static void EnsureActiveEmployeeForScheduling(EmployeeProfile employee)
    {
        if (!employee.IsActive)
        {
            throw new EmployeeManagementConflictException(
                "The employee must be active before availability or shifts can be activated.");
        }
    }
}
