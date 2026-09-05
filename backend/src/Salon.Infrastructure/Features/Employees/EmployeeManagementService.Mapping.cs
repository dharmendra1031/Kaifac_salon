using Salon.Application.Features.Employees;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Employees;

/// <summary>
/// Maps persisted employee entities to the public application contracts and
/// centralizes text normalization used by profile commands.
/// </summary>
public sealed partial class EmployeeManagementService
{
    private static EmployeeSummaryResult MapSummary(
        EmployeeProfile employee,
        IReadOnlySet<long> readableBranchIds) =>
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
            employee.Target,
            employee.IsBookable,
            employee.IsActive,
            employee.BranchAssignments
                .Where(item => item.DeletedAtUtc == null && readableBranchIds.Contains(item.BranchId))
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
        IReadOnlySet<long> readableBranchIds) =>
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
            employee.Target,
            employee.IsBookable,
            employee.Notes,
            employee.IsActive,
            employee.BranchAssignments
                .Where(item => item.DeletedAtUtc == null && readableBranchIds.Contains(item.BranchId))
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

    private static EmployeeBranchAssignmentResult MapBranch(EmployeeBranchAssignment item) =>
        new(item.Id, item.BranchId, item.Branch.Code, item.Branch.Name, item.IsPrimary, item.IsActive, item.VersionNumber);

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

    private static EmployeeAvailabilityRuleResult MapAvailability(EmployeeAvailabilityRule item) =>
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

    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();

    private static string NormalizeRequired(string value) => value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeEmail(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
}