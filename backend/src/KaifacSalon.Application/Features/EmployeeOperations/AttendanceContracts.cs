namespace KaifacSalon.Application.Features.EmployeeOperations;

public static class AttendancePermissionCodes
{
    public const string View = "attendance.view";
    public const string Manage = "attendance.manage";
}

public sealed record AttendanceBranchOption(Guid Id, string Code, string Name, bool CanManage);

public sealed record AttendanceEmployeeOption(
    Guid Id,
    string Code,
    string Name,
    IReadOnlyCollection<Guid> BranchIds
);

public sealed record AttendanceOptionsResult(
    DateOnly TodayLocalDate,
    IReadOnlyCollection<AttendanceBranchOption> Branches,
    IReadOnlyCollection<AttendanceEmployeeOption> Employees
);

public sealed record AttendanceResult(
    Guid Id,
    Guid BranchId,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    DateOnly Date,
    string Status,
    DateTime? CheckInAtUtc,
    DateTime? CheckOutAtUtc,
    int ScheduledMinutes,
    int WorkedMinutes,
    int BreakMinutes,
    int LateMinutes,
    int OvertimeMinutes,
    string Source,
    string? Notes,
    long VersionNumber
);

public sealed record SaveAttendanceCommand(
    Guid BranchId,
    Guid EmployeeId,
    DateOnly Date,
    string Status,
    DateTime? CheckInAtUtc,
    DateTime? CheckOutAtUtc,
    int ScheduledMinutes,
    int WorkedMinutes,
    int BreakMinutes,
    int LateMinutes,
    int OvertimeMinutes,
    string? Notes,
    long? VersionNumber
);

public sealed record TimeOffResult(
    Guid Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    Guid? BranchId,
    DateOnly StartDate,
    DateOnly EndDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string Type,
    string Status,
    string Reason,
    DateTime? ApprovedAtUtc,
    bool IsActive,
    long VersionNumber
);

public sealed record CreateTimeOffCommand(
    Guid EmployeeId,
    Guid? BranchId,
    DateOnly StartDate,
    DateOnly EndDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string Type,
    string Reason
);

public sealed record DecideTimeOffCommand(string Status, long VersionNumber);

public interface IAttendanceManagementService
{
    Task<AttendanceOptionsResult> GetOptionsAsync(CancellationToken token = default);
    Task<IReadOnlyCollection<AttendanceResult>> GetAttendanceAsync(
        Guid? branchId,
        Guid? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    );
    Task<AttendanceResult> SaveAttendanceAsync(
        SaveAttendanceCommand command,
        CancellationToken token = default
    );
    Task<IReadOnlyCollection<TimeOffResult>> GetTimeOffAsync(
        Guid? branchId,
        Guid? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    );
    Task<TimeOffResult> CreateTimeOffAsync(
        CreateTimeOffCommand command,
        CancellationToken token = default
    );
    Task<TimeOffResult> DecideTimeOffAsync(
        Guid id,
        DecideTimeOffCommand command,
        CancellationToken token = default
    );
}

public sealed class AttendanceValidationException(string message) : Exception(message);

public sealed class AttendanceNotFoundException(string message) : Exception(message);

public sealed class AttendanceConflictException(string message) : Exception(message);

public sealed class AttendanceAuthenticationException : Exception
{
    public AttendanceAuthenticationException()
        : base("Authentication is required.") { }
}
