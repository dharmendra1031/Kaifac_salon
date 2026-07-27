namespace KaifacSalon.Application.Features.Employees;

public static class EmployeePermissionCodes
{
    public const string View = "employees.view";
    public const string Manage = "employees.manage";
}

public sealed record EmployeeBranchOptionResult(Guid Id, string Code, string Name, bool CanManage);
public sealed record EmployeeServiceOptionResult(Guid Id, string Code, string NameEnglish, string NameArabic, int DurationMinutes);
public sealed record EmployeeOptionsResult(
    DateOnly TodayLocalDate,
    IReadOnlyCollection<EmployeeBranchOptionResult> Branches,
    IReadOnlyCollection<EmployeeServiceOptionResult> Services,
    bool CanManageMaster,
    string PhoneCountryCode,
    int? PhoneMinLength,
    int? PhoneMaxLength);

public sealed record EmployeeBranchAssignmentInput(Guid BranchId, bool IsPrimary);
public sealed record EmployeeSkillInput(Guid ServiceId, int ProficiencyLevel, int? CustomDurationMinutes, bool IsBookable);

public sealed record EmployeeBranchAssignmentResult(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    bool IsPrimary,
    bool IsActive,
    long VersionNumber);

public sealed record EmployeeSkillResult(
    Guid Id,
    Guid ServiceId,
    string ServiceCode,
    string ServiceNameEnglish,
    string ServiceNameArabic,
    int ProficiencyLevel,
    int? CustomDurationMinutes,
    bool IsBookable,
    bool IsActive,
    long VersionNumber);

public sealed record EmployeeSummaryResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? MobileNormalized,
    string? EmailNormalized,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
    bool IsBookable,
    bool IsActive,
    IReadOnlyCollection<EmployeeBranchAssignmentResult> Branches,
    IReadOnlyCollection<EmployeeSkillResult> Skills,
    long VersionNumber);

public sealed record EmployeeDetailsResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? MobileNormalized,
    string? EmailNormalized,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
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
    bool IsBookable,
    string? Notes,
    IReadOnlyCollection<EmployeeBranchAssignmentInput> Branches,
    IReadOnlyCollection<EmployeeSkillInput> Skills);

public sealed record UpdateEmployeeCommand(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? Mobile,
    string? Email,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
    bool IsBookable,
    string? Notes,
    IReadOnlyCollection<EmployeeBranchAssignmentInput> Branches,
    IReadOnlyCollection<EmployeeSkillInput> Skills,
    long VersionNumber);

public sealed record ChangeEmployeeStatusCommand(Guid Id, bool IsActive, long VersionNumber);

public sealed record EmployeeAvailabilityRuleResult(
    Guid Id,
    Guid EmployeeId,
    Guid? BranchId,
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
    Guid EmployeeId,
    Guid? BranchId,
    int DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsAvailable);

public sealed record UpdateEmployeeAvailabilityRuleCommand(
    Guid Id,
    Guid EmployeeId,
    Guid? BranchId,
    int DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsAvailable,
    long VersionNumber);

public sealed record ChangeEmployeeAvailabilityStatusCommand(Guid Id, bool IsActive, long VersionNumber);

public sealed record EmployeeShiftResult(
    Guid Id,
    Guid EmployeeId,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    DateOnly ShiftDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    bool IsActive,
    long VersionNumber);

public sealed record CreateEmployeeShiftCommand(
    Guid EmployeeId,
    Guid BranchId,
    DateOnly ShiftDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes);

public sealed record UpdateEmployeeShiftCommand(
    Guid Id,
    Guid EmployeeId,
    Guid BranchId,
    DateOnly ShiftDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    long VersionNumber);

public sealed record ChangeEmployeeShiftStatusCommand(Guid Id, bool IsActive, long VersionNumber);

public interface IEmployeeManagementService
{
    Task<EmployeeOptionsResult> GetOptionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<EmployeeSummaryResult>> GetEmployeesAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default);
    Task<EmployeeDetailsResult> GetEmployeeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeDetailsResult> CreateEmployeeAsync(CreateEmployeeCommand command, CancellationToken cancellationToken = default);
    Task<EmployeeDetailsResult> UpdateEmployeeAsync(UpdateEmployeeCommand command, CancellationToken cancellationToken = default);
    Task<EmployeeDetailsResult> ChangeEmployeeStatusAsync(ChangeEmployeeStatusCommand command, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<EmployeeAvailabilityRuleResult>> GetAvailabilityRulesAsync(
        Guid employeeId,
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
        Guid? employeeId,
        Guid? branchId,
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
