using Salon.Application.Features.Employees;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Features.Configuration;

namespace Salon.Infrastructure.Features.Employees;

/// <summary>
/// Employee profile queries and profile lifecycle commands.
/// </summary>
public sealed partial class EmployeeManagementService
{
    private const int MaximumSearchLength = 100;

    public async Task<EmployeeOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var access = await GetBranchAccessAsync(scope, cancellationToken);

        var branchRows = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new
            {
                item.Id,
                item.Code,
                item.Name
            })
            .ToListAsync(cancellationToken);

        var branches = new List<EmployeeBranchOptionResult>(branchRows.Count);
        foreach (var branch in branchRows)
        {
            var features = await BranchFeaturePolicyReader.ReadAsync(
                _dbContext,
                scope.SalonId,
                branch.Id,
                cancellationToken);
            branches.Add(new EmployeeBranchOptionResult(
                branch.Id,
                branch.Code,
                branch.Name,
                access.ManageableBranchIds.Contains(branch.Id),
                features.EmployeeAvailabilityEnabled,
                features.EmployeeShiftsEnabled));
        }

        var services = await _dbContext.Services
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Category.IsActive &&
                item.Category.DeletedAtUtc == null &&
                item.BranchAvailability.Any(assignment =>
                    assignment.IsActive && assignment.DeletedAtUtc == null &&
                    access.ReadableBranchIds.Contains(assignment.BranchId)))
            .OrderBy(item => item.Category.DisplayOrder)
            .ThenBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .Select(item => new EmployeeServiceOptionResult(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.DurationMinutes,
                item.BranchAvailability
                    .Where(assignment => assignment.IsActive && assignment.DeletedAtUtc == null &&
                        access.ReadableBranchIds.Contains(assignment.BranchId))
                    .Select(assignment => assignment.BranchId)
                    .ToArray()))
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

        //return new EmployeeOptionsResult(
        //    await GetTodayLocalDateAsync(scope.SalonId, cancellationToken),
        //    branches,
        //    services,
        //    access.CanManageMaster,
        //    phoneRules.PhoneCountryCode,
        //    phoneRules.PhoneMinLength,
        //    phoneRules.PhoneMaxLength);

        return new EmployeeOptionsResult(
        await GetTodayLocalDateAsync(scope.SalonId, cancellationToken),
        await GenerateNextEmployeeCodeAsync( scope.SalonId,cancellationToken),
        branches,  services, access.CanManageMaster,
        phoneRules.PhoneCountryCode,
       phoneRules.PhoneMinLength,
       phoneRules.PhoneMaxLength);
    }

    public async Task<IReadOnlyCollection<EmployeeSummaryResult>> GetEmployeesAsync(
        long? branchId,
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

        if (branchId is long requestedBranchId)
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
        long id,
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

           //var code = NormalizeCode(command.Code);
            var code = await GenerateNextEmployeeCodeAsync( scope.SalonId, token);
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
                Target = command.Target,
                IsBookable = command.IsBookable,
                Notes = NormalizeOptional(command.Notes),
                CreatedByUserId = scope.UserId
            };

            SynchronizeBranches(employee, command.Branches, scope.UserId);
            SynchronizeSkills(employee, command.Skills, scope.UserId);
            _dbContext.Employees.Add(employee);
            await SaveWithWriteHandlingAsync(
                "An employee with the same code, mobile number or email already exists.",
                token);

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
            employee.Target = command.Target;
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



    private async Task<string> GenerateNextEmployeeCodeAsync(
    long salonId,
    CancellationToken cancellationToken)
    {
        var codes = await _dbContext.Employees
            .AsNoTracking()
            .Where(item =>
                item.SalonId == salonId &&
                item.DeletedAtUtc == null)
            .Select(item => item.Code)
            .ToArrayAsync(cancellationToken);

        var next = codes
            .Select(code =>
                int.TryParse(code, out var value)
                    ? value
                    : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        return next.ToString();
    }
}
