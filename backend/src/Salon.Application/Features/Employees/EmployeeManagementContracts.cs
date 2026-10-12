namespace Salon.Application.Features.Employees;

public static class EmployeePermissionCodes
{
    public const string View = "employees.view";
    public const string Manage = "employees.manage";
}

public sealed record EmployeeBranchOptionResult(
    long Id,
    string Code,
    string Name,
    bool CanManage,
    bool AvailabilityEnabled,
    bool ShiftsEnabled);
public sealed record EmployeeServiceOptionResult(
    long Id, string Code, string NameEnglish, string NameArabic, int DurationMinutes,
    IReadOnlyCollection<long> BranchIds);
public sealed record EmployeeOptionsResult(
    DateOnly TodayLocalDate,
    string NextEmployeeCode,
    IReadOnlyCollection<EmployeeBranchOptionResult> Branches,
    IReadOnlyCollection<EmployeeServiceOptionResult> Services,
    bool CanManageMaster,
    string PhoneCountryCode,
    int? PhoneMinLength,
    int? PhoneMaxLength);

public sealed record EmployeeBranchAssignmentInput(long BranchId, bool IsPrimary);
public sealed record EmployeeSkillInput(long ServiceId, int ProficiencyLevel, int? CustomDurationMinutes, bool IsBookable);

public sealed record EmployeeBranchAssignmentResult(
    long Id,
    long BranchId,
    string BranchCode,
    string BranchName,
    bool IsPrimary,
    bool IsActive,
    long VersionNumber);

public sealed record EmployeeSkillResult(
    long Id,
    long ServiceId,
    string ServiceCode,
    string ServiceNameEnglish,
    string ServiceNameArabic,
    int ProficiencyLevel,
    int? CustomDurationMinutes,
    bool IsBookable,
    bool IsActive,
    long VersionNumber);

public sealed record EmployeeSummaryResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? MobileNormalized,
    string? EmailNormalized,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
    int Target,
    bool IsBookable,
    bool IsActive,
    IReadOnlyCollection<EmployeeBranchAssignmentResult> Branches,
    IReadOnlyCollection<EmployeeSkillResult> Skills,
    long VersionNumber);

public sealed record EmployeeDetailsResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? MobileNormalized,
    string? EmailNormalized,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
    int Target,
    bool IsBookable,
    string? Notes,
    bool IsActive,
    IReadOnlyCollection<EmployeeBranchAssignmentResult> Branches,
    IReadOnlyCollection<EmployeeSkillResult> Skills,
    long VersionNumber);

public sealed record CreateEmployeeCommand(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? Mobile,
    string? Email,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
    int Target,
    bool IsBookable,
    string? Notes,
    IReadOnlyCollection<EmployeeBranchAssignmentInput> Branches,
    IReadOnlyCollection<EmployeeSkillInput> Skills);

public sealed record UpdateEmployeeCommand(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? Mobile,
    string? Email,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
    int Target,
    bool IsBookable,
    string? Notes,
    IReadOnlyCollection<EmployeeBranchAssignmentInput> Branches,
    IReadOnlyCollection<EmployeeSkillInput> Skills,
    long VersionNumber);

public sealed record ChangeEmployeeStatusCommand(long Id, bool IsActive, long VersionNumber);

public sealed record EmployeeAvailabilityRuleResult(
    long Id,
    long EmployeeId,
    long? BranchId,
    string? BranchCode,
    string? BranchName,
    int DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsAvailable,
    bool IsActive,
    long VersionNumber);

public sealed record CreateEmployeeAvailabilityRuleCommand(
    long EmployeeId,
    long? BranchId,
    int DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsAvailable);

public sealed record UpdateEmployeeAvailabilityRuleCommand(
    long Id,
    long EmployeeId,
    long? BranchId,
    int DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsAvailable,
    long VersionNumber);

public sealed record ChangeEmployeeAvailabilityStatusCommand(long Id, bool IsActive, long VersionNumber);

public sealed record EmployeeShiftResult(
    long Id,
    long EmployeeId,
    long BranchId,
    string BranchCode,
    string BranchName,
    DateOnly ShiftDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    bool IsActive,
    long VersionNumber);

public sealed record CreateEmployeeShiftCommand(
    long EmployeeId,
    long BranchId,
    DateOnly ShiftDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes);

public sealed record UpdateEmployeeShiftCommand(
    long Id,
    long EmployeeId,
    long BranchId,
    DateOnly ShiftDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    long VersionNumber);

public sealed record ChangeEmployeeShiftStatusCommand(long Id, bool IsActive, long VersionNumber);

public interface IEmployeeManagementService
{
    Task<EmployeeOptionsResult> GetOptionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<EmployeeSummaryResult>> GetEmployeesAsync(
        long? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default);
    Task<EmployeeDetailsResult> GetEmployeeAsync(long id, CancellationToken cancellationToken = default);
    Task<EmployeeDetailsResult> CreateEmployeeAsync(CreateEmployeeCommand command, CancellationToken cancellationToken = default);
    Task<EmployeeDetailsResult> UpdateEmployeeAsync(UpdateEmployeeCommand command, CancellationToken cancellationToken = default);
    Task<EmployeeDetailsResult> ChangeEmployeeStatusAsync(ChangeEmployeeStatusCommand command, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<EmployeeAvailabilityRuleResult>> GetAvailabilityRulesAsync(
        long employeeId,
        bool includeInactive,
        CancellationToken cancellationToken = default);
    Task<EmployeeAvailabilityRuleResult> CreateAvailabilityRuleAsync(
        CreateEmployeeAvailabilityRuleCommand command,
        CancellationToken cancellationToken = default);
    Task<EmployeeAvailabilityRuleResult> UpdateAvailabilityRuleAsync(
        UpdateEmployeeAvailabilityRuleCommand command,
        CancellationToken cancellationToken = default);
    Task<EmployeeAvailabilityRuleResult> ChangeAvailabilityRuleStatusAsync(
        ChangeEmployeeAvailabilityStatusCommand command,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<EmployeeShiftResult>> GetShiftsAsync(
        long? employeeId,
        long? branchId,
        DateOnly from,
        DateOnly to,
        bool includeInactive,
        CancellationToken cancellationToken = default);
    Task<EmployeeShiftResult> CreateShiftAsync(CreateEmployeeShiftCommand command, CancellationToken cancellationToken = default);
    Task<EmployeeShiftResult> UpdateShiftAsync(UpdateEmployeeShiftCommand command, CancellationToken cancellationToken = default);
    Task<EmployeeShiftResult> ChangeShiftStatusAsync(ChangeEmployeeShiftStatusCommand command, CancellationToken cancellationToken = default);
}

public sealed class EmployeeManagementValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Employee management request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class EmployeeManagementNotFoundException(string message) : KeyNotFoundException(message);
public sealed class EmployeeManagementConflictException(string message) : InvalidOperationException(message);
public sealed class EmployeeManagementConcurrencyException()
    : InvalidOperationException("This record was changed by another user. Refresh the page and try again.");
public sealed class EmployeeManagementAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.");
