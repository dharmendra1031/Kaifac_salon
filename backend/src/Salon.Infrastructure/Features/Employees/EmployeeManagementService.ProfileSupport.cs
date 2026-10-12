using Salon.Application.Features.Customers;
using Salon.Application.Features.Employees;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Employees;

/// <summary>
/// Employee profile queries, assignment synchronization, and identity validation.
/// </summary>
public sealed partial class EmployeeManagementService
{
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
        long salonId,
        long id,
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
        long salonId,
        long employeeId,
        IReadOnlySet<long> readableBranchIds,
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
        long salonId,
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

        var availableServiceCount = await _dbContext.Services
            .AsNoTracking()
            .CountAsync(item =>
                serviceIds.Contains(item.Id) && item.SalonId == salonId &&
                item.BranchAvailability.Any(assignment =>
                    assignment.IsActive && assignment.DeletedAtUtc == null &&
                    branchIds.Contains(assignment.BranchId)), cancellationToken);
        if (availableServiceCount != serviceIds.Length)
        {
            throw Validation("skills", "Select services available in an assigned branch.");
        }
    }

    private static void SynchronizeBranches(
        EmployeeProfile employee,
        IReadOnlyCollection<EmployeeBranchAssignmentInput> desired,
        long userId)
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
        long userId)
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
        long salonId,
        string code,
        string? mobile,
        string? email,
        long? excludedId,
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

    private async Task<string?> NormalizePhoneAsync(
        long salonId,
        string? value,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (!CustomerPhoneText.IsPhoneLikeSearch(value))
        {
            throw Validation("mobile", "Mobile number must contain digits only.");
        }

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
            if (digits.StartsWith($"00{prefix}", StringComparison.Ordinal))
            {
                digits = digits[(prefix.Length + 2)..];
            }
            else if (digits.StartsWith(prefix, StringComparison.Ordinal))
            {
                digits = digits[prefix.Length..];
            }
        }

        if (digits.Length < min || digits.Length > max)
        {
            throw Validation(
                "mobile",
                $"Mobile number must contain between {min} and {max} local digits.");
        }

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
}
