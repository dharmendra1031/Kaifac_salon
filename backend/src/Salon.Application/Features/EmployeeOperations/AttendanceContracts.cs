namespace Salon.Application.Features.EmployeeOperations;

public static class AttendancePermissionCodes
{
    public const string View = "attendance.view";
    public const string Manage = "attendance.manage";
}

public sealed record AttendanceBranchOption(long Id, string Code, string Name, bool CanManage);

public sealed record AttendanceEmployeeOption(
    long Id,
    string Code,
    string Name,
    IReadOnlyCollection<long> BranchIds
);

public sealed record AttendanceOptionsResult(
    DateOnly TodayLocalDate,
    IReadOnlyCollection<AttendanceBranchOption> Branches,
    IReadOnlyCollection<AttendanceEmployeeOption> Employees
);

public sealed record AttendanceResult(
    long Id,
    long BranchId,
    long EmployeeId,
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
    long BranchId,
    long EmployeeId,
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
    long Id,
    long EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    long? BranchId,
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
    long EmployeeId,
    long? BranchId,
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
        long? branchId,
        long? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    );
    Task<AttendanceResult> SaveAttendanceAsync(
        SaveAttendanceCommand command,
        CancellationToken token = default
    );
    Task<IReadOnlyCollection<TimeOffResult>> GetTimeOffAsync(
        long? branchId,
        long? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    );
    Task<TimeOffResult> CreateTimeOffAsync(
        CreateTimeOffCommand command,
        CancellationToken token = default
    );
    Task<TimeOffResult> DecideTimeOffAsync(
        long id,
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
