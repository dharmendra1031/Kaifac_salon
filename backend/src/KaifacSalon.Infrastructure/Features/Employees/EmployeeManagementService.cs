using System.Data;
using System.Text.Json;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Employees;
using KaifacSalon.Application.Features.Customers;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Employees;

public sealed class EmployeeManagementService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IEmployeeManagementService
{
    private const int MaximumSearchLength = 100;
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<EmployeeOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new EmployeeBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                access.ManageableBranchIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);
        var services = await _dbContext.Services
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Category.IsActive &&
                item.Category.DeletedAtUtc == null)
            .OrderBy(item => item.Category.DisplayOrder)
            .ThenBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .Select(item => new EmployeeServiceOptionResult(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.DurationMinutes))
            .ToListAsync(cancellationToken);
        var phoneRules = await _dbContext.Salons
            .AsNoTracking()
            .Where(item => item.Id == scope.SalonId)
            .Select(item => new
            {
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMinLength,
                item.CountryProfile.PhoneMaxLength
            })
            .SingleAsync(cancellationToken);

        return new EmployeeOptionsResult(
            await GetTodayLocalDateAsync(scope.SalonId, cancellationToken),
            branches,
            services,
            access.CanManageMaster,
            phoneRules.PhoneCountryCode,
            phoneRules.PhoneMinLength,
            phoneRules.PhoneMaxLength);
    }

    public async Task<IReadOnlyCollection<EmployeeSummaryResult>> GetEmployeesAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        ValidateReadableBranch(access, branchId);
        var normalizedSearch = NormalizeOptional(search);
        ValidateSearch(normalizedSearch);

        var query = EmployeeQuery(asTracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                (includeInactive || item.IsActive) &&
                item.BranchAssignments.Any(assignment =>
                    assignment.DeletedAtUtc == null &&
                    assignment.IsActive &&
                    access.ReadableBranchIds.Contains(assignment.BranchId)));

        if (branchId is Guid requestedBranchId)
        {
            query = query.Where(item => item.BranchAssignments.Any(assignment =>
                assignment.BranchId == requestedBranchId &&
                assignment.IsActive &&
                assignment.DeletedAtUtc == null));
        }

        if (normalizedSearch is not null)
        {
            query = query.Where(item =>
                item.Code.Contains(normalizedSearch) ||
                item.NameEnglish.Contains(normalizedSearch) ||
                item.NameArabic.Contains(normalizedSearch) ||
                (item.MobileNormalized != null && item.MobileNormalized.Contains(normalizedSearch)) ||
                (item.EmailNormalized != null && item.EmailNormalized.Contains(normalizedSearch)) ||
                (item.JobTitleEnglish != null && item.JobTitleEnglish.Contains(normalizedSearch)) ||
                (item.JobTitleArabic != null && item.JobTitleArabic.Contains(normalizedSearch)));
        }

        var employees = await query
            .OrderBy(item => item.NameEnglish)
            .ThenBy(item => item.Code)
            .ToListAsync(cancellationToken);

        return employees
            .Select(item => MapSummary(item, access.ReadableBranchIds))
            .ToArray();
    }

    public async Task<EmployeeDetailsResult> GetEmployeeAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);
        var employee = await GetEmployeeEntityAsync(
            scope.SalonId,
            id,
            asTracking: false,
            cancellationToken);
        EnsureReadableEmployee(employee, access);
        return MapDetails(employee, access.ReadableBranchIds);
    }

    public Task<EmployeeDetailsResult> CreateEmployeeAsync(
        CreateEmployeeCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            ValidateManageableBranches(access, command.Branches.Select(item => item.BranchId));
            await ValidateBranchesAndServicesAsync(
                scope.SalonId,
                command.Branches,
                command.Skills,
                token);

            var code = NormalizeCode(command.Code);
            var mobile = await NormalizePhoneAsync(scope.SalonId, command.Mobile, token);
            var email = NormalizeEmail(command.Email);
            await EnsureUniqueIdentityAsync(
                scope.SalonId,
                code,
                mobile,
                email,
                excludedId: null,
                token);

            var employee = new EmployeeProfile
            {
                SalonId = scope.SalonId,
                Code = code,
                NameEnglish = NormalizeRequired(command.NameEnglish),
                NameArabic = NormalizeRequired(command.NameArabic),
                PhotoUrl = NormalizeOptional(command.PhotoUrl),
                MobileNormalized = mobile,
                EmailNormalized = email,
                JobTitleEnglish = NormalizeOptional(command.JobTitleEnglish),
                JobTitleArabic = NormalizeOptional(command.JobTitleArabic),
                HireDate = command.HireDate,
                IsBookable = command.IsBookable,
                Notes = NormalizeOptional(command.Notes),
                CreatedByUserId = scope.UserId
            };
            SynchronizeBranches(employee, command.Branches, scope.UserId);
            SynchronizeSkills(employee, command.Skills, scope.UserId);
            _dbContext.Employees.Add(employee);
            AddAudit(
                scope,
                null,
                "EMPLOYEE_CREATED",
                nameof(EmployeeProfile),
                employee.Id,
                new
                {
                    employee.Code,
                    BranchIds = command.Branches.Select(item => item.BranchId),
                    ServiceIds = command.Skills.Select(item => item.ServiceId)
                });
            await SaveWithWriteHandlingAsync(
                "An employee with the same code, mobile number or email already exists.",
                token);
            return await ReloadDetailsAsync(
                scope.SalonId,
                employee.Id,
                access.ReadableBranchIds,
                token);
        }, cancellationToken);

    public Task<EmployeeDetailsResult> UpdateEmployeeAsync(
        UpdateEmployeeCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            ValidateManageableBranches(access, command.Branches.Select(item => item.BranchId));
            await ValidateBranchesAndServicesAsync(
                scope.SalonId,
                command.Branches,
                command.Skills,
                token);
            var employee = await GetEmployeeEntityAsync(
                scope.SalonId,
                command.Id,
                asTracking: true,
                token);
            EnsureManageableEmployee(employee, access);
            EnsureVersion(employee.VersionNumber, command.VersionNumber);

            var code = NormalizeCode(command.Code);
            var mobile = await NormalizePhoneAsync(scope.SalonId, command.Mobile, token);
            var email = NormalizeEmail(command.Email);
            await EnsureUniqueIdentityAsync(
                scope.SalonId,
                code,
                mobile,
                email,
                employee.Id,
                token);

            SetOriginalVersion(employee, command.VersionNumber);
            employee.Code = code;
            employee.NameEnglish = NormalizeRequired(command.NameEnglish);
            employee.NameArabic = NormalizeRequired(command.NameArabic);
            employee.PhotoUrl = NormalizeOptional(command.PhotoUrl);
            employee.MobileNormalized = mobile;
            employee.EmailNormalized = email;
            employee.JobTitleEnglish = NormalizeOptional(command.JobTitleEnglish);
            employee.JobTitleArabic = NormalizeOptional(command.JobTitleArabic);
            employee.HireDate = command.HireDate;
            employee.IsBookable = command.IsBookable;
            employee.Notes = NormalizeOptional(command.Notes);
            employee.UpdatedByUserId = scope.UserId;
            SynchronizeBranches(employee, command.Branches, scope.UserId);
            SynchronizeSkills(employee, command.Skills, scope.UserId);
            AddAudit(
                scope,
                null,
                "EMPLOYEE_UPDATED",
                nameof(EmployeeProfile),
                employee.Id,
                new
                {
                    employee.Code,
                    BranchIds = command.Branches.Select(item => item.BranchId),
                    ServiceIds = command.Skills.Select(item => item.ServiceId)
                });
            await SaveWithWriteHandlingAsync(
                "An employee with the same code, mobile number or email already exists.",
                token);
            return await ReloadDetailsAsync(
                scope.SalonId,
                employee.Id,
                access.ReadableBranchIds,
                token);
        }, cancellationToken);

    public Task<EmployeeDetailsResult> ChangeEmployeeStatusAsync(
        ChangeEmployeeStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            EmployeeManagementValidators.ValidateAndThrow(command);
            var scope = GetScope();
            var access = await GetBranchAccessAsync(scope, token);
            var employee = await GetEmployeeEntityAsync(
                scope.SalonId,
                command.Id,
                asTracking: true,
                token);
            EnsureManageableEmployee(employee, access);
            EnsureVersion(employee.VersionNumber, command.VersionNumber);
            if (employee.IsActive != command.IsActive)
            {
                SetOriginalVersion(employee, command.VersionNumber);
                employee.IsActive = command.IsActive;
                employee.UpdatedByUserId = scope.UserId;
                AddAudit(
                    scope,
                    null,
                    command.IsActive ? "EMPLOYEE_ACTIVATED" : "EMPLOYEE_DEACTIVATED",
                    nameof(EmployeeProfile),
                    employee.Id,
                    new { employee.Code });
                await SaveWithConcurrencyHandlingAsync(token);
            }
            return await ReloadDetailsAsync(
                scope.SalonId,
                employee.Id,
                access.ReadableBranchIds,
                token);
        }, cancellationToken);

    public async Task<IReadOnlyCollection<EmployeeAvailabilityRuleResult>> GetAvailabilityRulesAsync(
        Guid employeeId,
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
                (!item.BranchId.HasValue ||
                 access.ReadableBranchIds.Contains(item.BranchId.Value)))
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
            ValidateManageableOptionalBranch(access, command.BranchId);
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
                rule.Branch = await GetBranchAsync(
                    scope.SalonId,
                    rule.BranchId.Value,
                    token);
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
                .Include(item => item.Employee)
                .Include(item => item.Branch)
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                    token)
                ?? throw new EmployeeManagementNotFoundException(
                    "Employee availability rule was not found.");
            EnsureManageableEmployee(rule.Employee, access);
            if (rule.EmployeeId != command.EmployeeId)
            {
                throw new EmployeeManagementConflictException(
                    "The employee of an existing availability rule cannot be changed. Create a new rule for another employee.");
            }
            ValidateManageableOptionalBranch(access, command.BranchId);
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
                .Include(item => item.Employee)
                .Include(item => item.Branch)
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                    token)
                ?? throw new EmployeeManagementNotFoundException(
                    "Employee availability rule was not found.");
            EnsureManageableEmployee(rule.Employee, access);
            EnsureVersion(rule.VersionNumber, command.VersionNumber);
            if (command.IsActive)
            {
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

    public async Task<IReadOnlyCollection<EmployeeShiftResult>> GetShiftsAsync(
        Guid? employeeId,
        Guid? branchId,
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
            var branch = await GetBranchAsync(
                scope.SalonId,
                command.BranchId,
                token);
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
                shift.Id,
                token);
            SetOriginalVersion(shift, command.VersionNumber);
            shift.EmployeeId = command.EmployeeId;
            shift.BranchId = command.BranchId;
            shift.Branch = await GetBranchAsync(
                scope.SalonId,
                command.BranchId,
                token);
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

    private IQueryable<EmployeeProfile> EmployeeQuery(bool asTracking)
    {
        IQueryable<EmployeeProfile> query = _dbContext.Employees
            .Include(item => item.BranchAssignments)
                .ThenInclude(item => item.Branch)
            .Include(item => item.Skills)
                .ThenInclude(item => item.Service);
        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<EmployeeProfile> GetEmployeeEntityAsync(
        Guid salonId,
        Guid id,
        bool asTracking,
        CancellationToken cancellationToken)
    {
        var employee = await EmployeeQuery(asTracking)
            .SingleOrDefaultAsync(
                item =>
                    item.Id == id &&
                    item.SalonId == salonId &&
                    item.DeletedAtUtc == null,
                cancellationToken);
        return employee
            ?? throw new EmployeeManagementNotFoundException("Employee was not found.");
    }

    private async Task<EmployeeDetailsResult> ReloadDetailsAsync(
        Guid salonId,
        Guid employeeId,
        IReadOnlySet<Guid> readableBranchIds,
        CancellationToken cancellationToken)
    {
        _dbContext.ChangeTracker.Clear();
        var employee = await GetEmployeeEntityAsync(
            salonId,
            employeeId,
            asTracking: false,
            cancellationToken);
        return MapDetails(employee, readableBranchIds);
    }

    private async Task ValidateBranchesAndServicesAsync(
        Guid salonId,
        IReadOnlyCollection<EmployeeBranchAssignmentInput> branches,
        IReadOnlyCollection<EmployeeSkillInput> skills,
        CancellationToken cancellationToken)
    {
        var branchIds = branches.Select(item => item.BranchId).ToArray();
        var activeBranchCount = await _dbContext.Branches
            .AsNoTracking()
            .CountAsync(
                item =>
                    branchIds.Contains(item.Id) &&
                    item.SalonId == salonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null,
                cancellationToken);
        if (activeBranchCount != branchIds.Length)
        {
            throw Validation(
                "branches",
                "Select active branches from the current salon.");
        }

        var serviceIds = skills.Select(item => item.ServiceId).ToArray();
        if (serviceIds.Length == 0)
        {
            return;
        }
        var activeServiceCount = await _dbContext.Services
            .AsNoTracking()
            .CountAsync(
                item =>
                    serviceIds.Contains(item.Id) &&
                    item.SalonId == salonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    item.Category.IsActive &&
                    item.Category.DeletedAtUtc == null,
                cancellationToken);
        if (activeServiceCount != serviceIds.Length)
        {
            throw Validation(
                "skills",
                "Select active services from the current salon.");
        }
    }

    private static void SynchronizeBranches(
        EmployeeProfile employee,
        IReadOnlyCollection<EmployeeBranchAssignmentInput> desired,
        Guid userId)
    {
        var desiredByBranch = desired.ToDictionary(item => item.BranchId);
        foreach (var existing in employee.BranchAssignments
                     .Where(item => item.DeletedAtUtc == null))
        {
            if (desiredByBranch.TryGetValue(existing.BranchId, out var requested))
            {
                existing.IsActive = true;
                existing.IsPrimary = requested.IsPrimary;
                existing.UpdatedByUserId = userId;
                desiredByBranch.Remove(existing.BranchId);
            }
            else
            {
                existing.IsActive = false;
                existing.IsPrimary = false;
                existing.UpdatedByUserId = userId;
            }
        }
        foreach (var requested in desiredByBranch.Values)
        {
            employee.BranchAssignments.Add(new EmployeeBranchAssignment
            {
                SalonId = employee.SalonId,
                EmployeeId = employee.Id,
                BranchId = requested.BranchId,
                IsPrimary = requested.IsPrimary,
                CreatedByUserId = userId
            });
        }
    }

    private static void SynchronizeSkills(
        EmployeeProfile employee,
        IReadOnlyCollection<EmployeeSkillInput> desired,
        Guid userId)
    {
        var desiredByService = desired.ToDictionary(item => item.ServiceId);
        foreach (var existing in employee.Skills
                     .Where(item => item.DeletedAtUtc == null))
        {
            if (desiredByService.TryGetValue(existing.ServiceId, out var requested))
            {
                existing.IsActive = true;
                existing.ProficiencyLevel = requested.ProficiencyLevel;
                existing.CustomDurationMinutes = requested.CustomDurationMinutes;
                existing.IsBookable = requested.IsBookable;
                existing.UpdatedByUserId = userId;
                desiredByService.Remove(existing.ServiceId);
            }
            else
            {
                existing.IsActive = false;
                existing.IsBookable = false;
                existing.UpdatedByUserId = userId;
            }
        }
        foreach (var requested in desiredByService.Values)
        {
            employee.Skills.Add(new EmployeeSkill
            {
                SalonId = employee.SalonId,
                EmployeeId = employee.Id,
                ServiceId = requested.ServiceId,
                ProficiencyLevel = requested.ProficiencyLevel,
                CustomDurationMinutes = requested.CustomDurationMinutes,
                IsBookable = requested.IsBookable,
                CreatedByUserId = userId
            });
        }
    }

    private async Task EnsureUniqueIdentityAsync(
        Guid salonId,
        string code,
        string? mobile,
        string? email,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.Employees
            .AsNoTracking()
            .AnyAsync(
                item =>
                    item.SalonId == salonId &&
                    item.DeletedAtUtc == null &&
                    (!excludedId.HasValue || item.Id != excludedId.Value) &&
                    (item.Code == code ||
                     (mobile != null && item.MobileNormalized == mobile) ||
                     (email != null && item.EmailNormalized == email)),
                cancellationToken);
        if (exists)
        {
            throw new EmployeeManagementConflictException(
                "An employee with the same code, mobile number or email already exists.");
        }
    }

    private async Task EnsureNoAvailabilityOverlapAsync(
        Guid salonId,
        Guid employeeId,
        Guid? branchId,
        int dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        Guid? excludedId,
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
                    (!item.EffectiveTo.HasValue ||
                     item.EffectiveTo.Value >= effectiveFrom) &&
                    item.StartTime < endTime &&
                    item.EndTime > startTime,
                cancellationToken);
        if (overlap)
        {
            throw new EmployeeManagementConflictException(
                "An active availability rule already overlaps this employee, scope, day, time and effective-date range.");
        }
    }

    private async Task EnsureNoShiftOverlapAsync(
        Guid salonId,
        Guid employeeId,
        DateOnly shiftDate,
        TimeOnly startTime,
        TimeOnly endTime,
        Guid? excludedId,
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
        Guid salonId,
        Guid branchId,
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
        Guid branchId)
    {
        if (!employee.IsActive ||
            !employee.BranchAssignments.Any(item =>
                item.BranchId == branchId &&
                item.IsActive &&
                item.DeletedAtUtc == null))
        {
            throw new EmployeeManagementConflictException(
                "The active employee must be assigned to the selected branch before a shift can be scheduled.");
        }
    }

    private async Task<BranchAccess> GetBranchAccessAsync(
        CurrentScope scope,
        CancellationToken cancellationToken)
    {
        var salonBranchIds = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null)
            .Select(item => item.Id)
            .ToArrayAsync(cancellationToken);
        var userBranchIds = await _dbContext.UserBranchAccess
            .AsNoTracking()
            .Where(item =>
                item.UserId == scope.UserId &&
                item.IsActive &&
                item.Branch.SalonId == scope.SalonId &&
                item.Branch.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        var permissionRows = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking()
                on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId &&
                  assignment.SalonId == scope.SalonId &&
                  assignment.IsActive &&
                  role.SalonId == scope.SalonId &&
                  role.IsActive &&
                  role.DeletedAtUtc == null &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null &&
                  (permission.Code == EmployeePermissionCodes.View ||
                   permission.Code == EmployeePermissionCodes.Manage)
            select new ScopedPermission(
                assignment.ScopeType,
                assignment.ScopeId,
                permission.Code))
            .ToListAsync(cancellationToken);

        var hasSalonView = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == EmployeePermissionCodes.View);
        var hasSalonManage = permissionRows.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == scope.SalonId &&
            item.PermissionCode == EmployeePermissionCodes.Manage);
        var branchViewIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == EmployeePermissionCodes.View)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var branchManageIds = permissionRows
            .Where(item =>
                item.ScopeType == "BRANCH" &&
                item.PermissionCode == EmployeePermissionCodes.Manage)
            .Select(item => item.ScopeId)
            .ToHashSet();
        var userBranchSet = userBranchIds.ToHashSet();
        var readable = salonBranchIds
            .Where(id =>
                userBranchSet.Contains(id) &&
                (hasSalonView || branchViewIds.Contains(id)))
            .ToHashSet();
        var manageable = salonBranchIds
            .Where(id =>
                readable.Contains(id) &&
                (hasSalonManage || branchManageIds.Contains(id)))
            .ToHashSet();
        if (readable.Count == 0)
        {
            throw new EmployeeManagementNotFoundException(
                "No readable employee branch access is available.");
        }
        return new BranchAccess(
            readable,
            manageable,
            hasSalonView &&
            hasSalonManage &&
            salonBranchIds.All(manageable.Contains));
    }

    private static void ValidateReadableBranch(
        BranchAccess access,
        Guid? branchId)
    {
        if (branchId.HasValue &&
            !access.ReadableBranchIds.Contains(branchId.Value))
        {
            throw new EmployeeManagementNotFoundException("Branch was not found.");
        }
    }

    private static void ValidateManageableBranch(
        BranchAccess access,
        Guid branchId)
    {
        if (!access.ManageableBranchIds.Contains(branchId))
        {
            throw new EmployeeManagementNotFoundException(
                "Branch was not found or cannot be managed.");
        }
    }

    private static void ValidateManageableOptionalBranch(
        BranchAccess access,
        Guid? branchId)
    {
        if (branchId.HasValue)
        {
            ValidateManageableBranch(access, branchId.Value);
        }
        else if (!access.CanManageMaster)
        {
            throw new EmployeeManagementConflictException(
                "Salon-wide availability rules require salon-level employee management access across every branch.");
        }
    }

    private static void ValidateManageableBranches(
        BranchAccess access,
        IEnumerable<Guid> branchIds)
    {
        if (branchIds.Any(id => !access.ManageableBranchIds.Contains(id)))
        {
            throw new EmployeeManagementNotFoundException(
                "One or more branches were not found or cannot be managed.");
        }
    }

    private static void EnsureReadableEmployee(
        EmployeeProfile employee,
        BranchAccess access)
    {
        if (!employee.BranchAssignments.Any(item =>
                item.IsActive &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.BranchId)))
        {
            throw new EmployeeManagementNotFoundException("Employee was not found.");
        }
    }

    private static void EnsureManageableEmployee(
        EmployeeProfile employee,
        BranchAccess access)
    {
        var activeBranchIds = employee.BranchAssignments
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .ToArray();
        if (activeBranchIds.Length == 0 ||
            activeBranchIds.Any(id => !access.ManageableBranchIds.Contains(id)))
        {
            throw new EmployeeManagementNotFoundException(
                "Employee was not found or cannot be managed.");
        }
    }

    private async Task<DateOnly> GetTodayLocalDateAsync(
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await _dbContext.SalonSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => item.TimeZoneId)
            .SingleAsync(cancellationToken);
        try
        {
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));
            return DateOnly.FromDateTime(localNow);
        }
        catch (Exception exception)
            when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new EmployeeManagementConflictException(
                "Salon timezone is not configured correctly.");
        }
    }

    private CurrentScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new EmployeeManagementAuthenticationException();
        }
        return new CurrentScope(
            userId,
            salonId,
            _currentUserContext.BranchId);
    }

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database
                .BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);
            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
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
                    // Preserve the original failure when rollback also fails.
                }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested)
        {
            throw new EmployeeManagementConcurrencyException();
        }
    }

    private async Task SaveWithConcurrencyHandlingAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new EmployeeManagementConcurrencyException();
        }
    }

    private async Task SaveWithWriteHandlingAsync(
        string duplicateMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new EmployeeManagementConcurrencyException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new EmployeeManagementConflictException(duplicateMessage);
        }
    }

    private void AddAudit(
        CurrentScope scope,
        Guid? branchId,
        string action,
        string entityName,
        Guid entityId,
        object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId ?? scope.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata)
        });

    private static EmployeeSummaryResult MapSummary(
        EmployeeProfile employee,
        IReadOnlySet<Guid> readableBranchIds) =>
        new(
            employee.Id,
            employee.Code,
            employee.NameEnglish,
            employee.NameArabic,
            employee.PhotoUrl,
            employee.MobileNormalized,
            employee.EmailNormalized,
            employee.JobTitleEnglish,
            employee.JobTitleArabic,
            employee.HireDate,
            employee.IsBookable,
            employee.IsActive,
            employee.BranchAssignments
                .Where(item =>
                    item.DeletedAtUtc == null &&
                    readableBranchIds.Contains(item.BranchId))
                .OrderByDescending(item => item.IsPrimary)
                .ThenBy(item => item.Branch.Name)
                .Select(MapBranch)
                .ToArray(),
            employee.Skills
                .Where(item => item.DeletedAtUtc == null)
                .OrderBy(item => item.Service.NameEnglish)
                .Select(MapSkill)
                .ToArray(),
            employee.VersionNumber);

    private static EmployeeDetailsResult MapDetails(
        EmployeeProfile employee,
        IReadOnlySet<Guid> readableBranchIds) =>
        new(
            employee.Id,
            employee.Code,
            employee.NameEnglish,
            employee.NameArabic,
            employee.PhotoUrl,
            employee.MobileNormalized,
            employee.EmailNormalized,
            employee.JobTitleEnglish,
            employee.JobTitleArabic,
            employee.HireDate,
            employee.IsBookable,
            employee.Notes,
            employee.IsActive,
            employee.BranchAssignments
                .Where(item =>
                    item.DeletedAtUtc == null &&
                    readableBranchIds.Contains(item.BranchId))
                .OrderByDescending(item => item.IsPrimary)
                .ThenBy(item => item.Branch.Name)
                .Select(MapBranch)
                .ToArray(),
            employee.Skills
                .Where(item => item.DeletedAtUtc == null)
                .OrderBy(item => item.Service.NameEnglish)
                .Select(MapSkill)
                .ToArray(),
            employee.VersionNumber);

    private static EmployeeBranchAssignmentResult MapBranch(
        EmployeeBranchAssignment item) =>
        new(
            item.Id,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.IsPrimary,
            item.IsActive,
            item.VersionNumber);

    private static EmployeeSkillResult MapSkill(EmployeeSkill item) =>
        new(
            item.Id,
            item.ServiceId,
            item.Service.Code,
            item.Service.NameEnglish,
            item.Service.NameArabic,
            item.ProficiencyLevel,
            item.CustomDurationMinutes,
            item.IsBookable,
            item.IsActive,
            item.VersionNumber);

    private static EmployeeAvailabilityRuleResult MapAvailability(
        EmployeeAvailabilityRule item) =>
        new(
            item.Id,
            item.EmployeeId,
            item.BranchId,
            item.Branch?.Code,
            item.Branch?.Name,
            item.DayOfWeek,
            item.StartTime,
            item.EndTime,
            item.EffectiveFrom,
            item.EffectiveTo,
            item.IsAvailable,
            item.IsActive,
            item.VersionNumber);

    private static EmployeeShiftResult MapShift(EmployeeShift item) =>
        new(
            item.Id,
            item.EmployeeId,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.ShiftDate,
            item.StartTime,
            item.EndTime,
            item.BreakMinutes,
            item.IsActive,
            item.VersionNumber);

    private static string NormalizeCode(string value) =>
        value.Trim().ToUpperInvariant();

    private static string NormalizeRequired(string value) => value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeEmail(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim().ToLowerInvariant();

    private async Task<string?> NormalizePhoneAsync(Guid salonId, string? value, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (!CustomerPhoneText.IsPhoneLikeSearch(value))
            throw Validation("mobile", "Mobile number must contain digits only.");

        var rules = await _dbContext.Salons
            .AsNoTracking()
            .Where(item => item.Id == salonId)
            .Select(item => new
            {
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMinLength,
                item.CountryProfile.PhoneMaxLength
            })
            .SingleAsync(cancellationToken);
        var min = rules.PhoneMinLength ?? 1;
        var max = rules.PhoneMaxLength ?? 30;
        var digits = CustomerPhoneText.ExtractAsciiDigits(value);
        var prefix = CustomerPhoneText.ExtractAsciiDigits(rules.PhoneCountryCode);
        if (digits.Length > max && prefix.Length > 0)
        {
            if (digits.StartsWith($"00{prefix}", StringComparison.Ordinal)) digits = digits[(prefix.Length + 2)..];
            else if (digits.StartsWith(prefix, StringComparison.Ordinal)) digits = digits[prefix.Length..];
        }
        if (digits.Length < min || digits.Length > max)
            throw Validation("mobile", $"Mobile number must contain between {min} and {max} local digits.");
        return digits;
    }

    private static void ValidateSearch(string? search)
    {
        if (search is not null && search.Length > MaximumSearchLength)
        {
            throw Validation(
                "search",
                $"Search cannot exceed {MaximumSearchLength} characters.");
        }
    }

    private static EmployeeManagementValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    private sealed record CurrentScope(
        Guid UserId,
        Guid SalonId,
        Guid? BranchId);

    private sealed record ScopedPermission(
        string ScopeType,
        Guid ScopeId,
        string PermissionCode);

    private sealed record BranchAccess(
        IReadOnlySet<Guid> ReadableBranchIds,
        IReadOnlySet<Guid> ManageableBranchIds,
        bool CanManageMaster);
}
