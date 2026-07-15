using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Employees;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Employees;

/// <summary>
/// Adds cross-aggregate scheduling guards around the core employee service.
/// The core service remains responsible for authorization, validation,
/// transactions, audit logging and concurrency handling.
/// </summary>
public sealed class GuardedEmployeeManagementService(
    EmployeeManagementService inner,
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IEmployeeManagementService
{
    private readonly EmployeeManagementService _inner = inner;
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public Task<EmployeeOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default) =>
        _inner.GetOptionsAsync(cancellationToken);

    public Task<IReadOnlyCollection<EmployeeSummaryResult>> GetEmployeesAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default) =>
        _inner.GetEmployeesAsync(branchId, includeInactive, search, cancellationToken);

    public Task<EmployeeDetailsResult> GetEmployeeAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _inner.GetEmployeeAsync(id, cancellationToken);

    public Task<EmployeeDetailsResult> CreateEmployeeAsync(
        CreateEmployeeCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.CreateEmployeeAsync(command, cancellationToken);

    public Task<EmployeeDetailsResult> UpdateEmployeeAsync(
        UpdateEmployeeCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.UpdateEmployeeAsync(command, cancellationToken);

    public Task<EmployeeDetailsResult> ChangeEmployeeStatusAsync(
        ChangeEmployeeStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ChangeEmployeeStatusAsync(command, cancellationToken);

    public Task<IReadOnlyCollection<EmployeeAvailabilityRuleResult>> GetAvailabilityRulesAsync(
        Guid employeeId,
        bool includeInactive,
        CancellationToken cancellationToken = default) =>
        _inner.GetAvailabilityRulesAsync(employeeId, includeInactive, cancellationToken);

    public async Task<EmployeeAvailabilityRuleResult> CreateAvailabilityRuleAsync(
        CreateEmployeeAvailabilityRuleCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.BranchId is Guid branchId)
        {
            var employee = await LoadEmployeeWithAssignmentsAsync(
                command.EmployeeId,
                cancellationToken);
            EnsureActiveBranchAssignment(employee, branchId);
        }

        return await _inner.CreateAvailabilityRuleAsync(command, cancellationToken);
    }

    public async Task<EmployeeAvailabilityRuleResult> UpdateAvailabilityRuleAsync(
        UpdateEmployeeAvailabilityRuleCommand command,
        CancellationToken cancellationToken = default)
    {
        var salonId = GetSalonId();
        var employeeId = await _dbContext.EmployeeAvailabilityRules
            .AsNoTracking()
            .Where(item =>
                item.Id == command.Id &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null)
            .Select(item => (Guid?)item.EmployeeId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new EmployeeManagementNotFoundException(
                "Employee availability rule was not found.");

        var employee = await LoadEmployeeWithAssignmentsAsync(
            employeeId,
            cancellationToken);

        if (command.BranchId is Guid branchId)
        {
            EnsureActiveBranchAssignment(employee, branchId);
        }

        return await _inner.UpdateAvailabilityRuleAsync(command, cancellationToken);
    }

    public async Task<EmployeeAvailabilityRuleResult> ChangeAvailabilityRuleStatusAsync(
        ChangeEmployeeAvailabilityStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var salonId = GetSalonId();
        var rule = await _dbContext.EmployeeAvailabilityRules
            .AsNoTracking()
            .Where(item =>
                item.Id == command.Id &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null)
            .Select(item => new AvailabilityIdentity(
                item.EmployeeId,
                item.BranchId))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new EmployeeManagementNotFoundException(
                "Employee availability rule was not found.");

        var employee = await LoadEmployeeWithAssignmentsAsync(
            rule.EmployeeId,
            cancellationToken);

        if (command.IsActive && rule.BranchId is Guid branchId)
        {
            EnsureActiveBranchAssignment(employee, branchId);
        }

        return await _inner.ChangeAvailabilityRuleStatusAsync(
            command,
            cancellationToken);
    }

    public Task<IReadOnlyCollection<EmployeeShiftResult>> GetShiftsAsync(
        Guid? employeeId,
        Guid? branchId,
        DateOnly from,
        DateOnly to,
        bool includeInactive,
        CancellationToken cancellationToken = default) =>
        _inner.GetShiftsAsync(
            employeeId,
            branchId,
            from,
            to,
            includeInactive,
            cancellationToken);

    public Task<EmployeeShiftResult> CreateShiftAsync(
        CreateEmployeeShiftCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.CreateShiftAsync(command, cancellationToken);

    public async Task<EmployeeShiftResult> UpdateShiftAsync(
        UpdateEmployeeShiftCommand command,
        CancellationToken cancellationToken = default)
    {
        var salonId = GetSalonId();
        var existingEmployeeId = await _dbContext.EmployeeShifts
            .AsNoTracking()
            .Where(item =>
                item.Id == command.Id &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null)
            .Select(item => (Guid?)item.EmployeeId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new EmployeeManagementNotFoundException(
                "Employee shift was not found.");

        if (existingEmployeeId != command.EmployeeId)
        {
            throw new EmployeeManagementConflictException(
                "The employee of an existing shift cannot be changed. Create a new shift for another employee.");
        }

        return await _inner.UpdateShiftAsync(command, cancellationToken);
    }

    public Task<EmployeeShiftResult> ChangeShiftStatusAsync(
        ChangeEmployeeShiftStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ChangeShiftStatusAsync(command, cancellationToken);

    private async Task<EmployeeProfile> LoadEmployeeWithAssignmentsAsync(
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        var salonId = GetSalonId();
        return await _dbContext.Employees
            .Include(item => item.BranchAssignments)
            .SingleOrDefaultAsync(
                item =>
                    item.Id == employeeId &&
                    item.SalonId == salonId &&
                    item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new EmployeeManagementNotFoundException(
                "Employee was not found.");
    }

    private static void EnsureActiveBranchAssignment(
        EmployeeProfile employee,
        Guid branchId)
    {
        if (!employee.IsActive ||
            !employee.BranchAssignments.Any(item =>
                item.BranchId == branchId &&
                item.IsActive &&
                item.DeletedAtUtc == null))
        {
            throw new EmployeeManagementConflictException(
                "The active employee must be assigned to the selected branch before branch-specific availability can be saved.");
        }
    }

    private Guid GetSalonId()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new EmployeeManagementAuthenticationException();
        }

        return salonId;
    }

    private sealed record AvailabilityIdentity(
        Guid EmployeeId,
        Guid? BranchId);
}
