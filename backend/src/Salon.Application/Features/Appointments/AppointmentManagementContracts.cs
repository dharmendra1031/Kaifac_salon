namespace Salon.Application.Features.Appointments;

public static class AppointmentPermissionCodes
{
    public const string View = "appointments.view";
    public const string Manage = "appointments.manage";
    public const string AssignEmployee = "appointments.assign_employee";
    public const string Complete = "appointments.complete";
    public const string Cancel = "appointments.cancel";
}

public sealed record AppointmentBranchOptionResult(
    long Id,
    string Code,
    string Name,
    bool CanManage);

public sealed record AppointmentServiceOptionResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    int DurationMinutes,
    decimal EffectivePrice,
    long CategoryId,
    string CategoryNameEnglish,
    string CategoryNameArabic);

public sealed record AppointmentEmployeeOptionResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    IReadOnlyCollection<long> ServiceIds);

public sealed record AppointmentOptionsResult(
    DateOnly TodayLocalDate,
    string TimeZoneId,
    int SlotIntervalMinutes,
    bool AllowWalkIn,
    int MaximumEmployeesPerService,
    string DefaultContributionMethod,
    string PhoneCountryCode,
    int? PhoneMinLength,
    int? PhoneMaxLength,
    IReadOnlyCollection<AppointmentBranchOptionResult> Branches,
    IReadOnlyCollection<AppointmentServiceOptionResult> Services,
    IReadOnlyCollection<AppointmentEmployeeOptionResult> Employees);

public sealed record AppointmentServiceEmployeeInput(
    long EmployeeId,
    bool IsPrimary,
    string? RoleCode,
    string ContributionMethod,
    decimal? ContributionValue);

public sealed record AppointmentServiceInput(
    long ServiceId,
    string? Notes,
    IReadOnlyCollection<AppointmentServiceEmployeeInput> Employees);

public sealed record CreateAppointmentCommand(
    long BranchId,
    long? CustomerId,
    string? GuestName,
    string? GuestMobile,
    string Source,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    string? Notes,
    string? CustomerNotes,
    IReadOnlyCollection<AppointmentServiceInput> Services,
    string? IdempotencyKey);

public sealed record UpdateAppointmentCommand(
    long Id,
    long BranchId,
    long? CustomerId,
    string? GuestName,
    string? GuestMobile,
    string Source,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    string? Notes,
    string? CustomerNotes,
    IReadOnlyCollection<AppointmentServiceInput> Services,
    long VersionNumber);

public sealed record AppointmentLifecycleCommand(
    long Id,
    long VersionNumber,
    string? Reason);

public sealed record AppointmentListQuery(
    long? BranchId,
    DateOnly From,
    DateOnly To,
    string? Status,
    long? EmployeeId,
    long? CustomerId,
    string? Source,
    string? Search,
    int Page,
    int PageSize);

public sealed record AppointmentServiceEmployeeResult(
    long Id,
    long EmployeeId,
    string EmployeeCode,
    string EmployeeNameEnglish,
    string EmployeeNameArabic,
    bool IsPrimary,
    string? RoleCode,
    string ContributionMethod,
    decimal? ContributionValue,
    DateTime AssignedStartAtUtc,
    DateTime AssignedEndAtUtc,
    long VersionNumber);

public sealed record AppointmentServiceResult(
    long Id,
    long ServiceId,
    string ServiceCode,
    string ServiceNameEnglish,
    string ServiceNameArabic,
    int DurationMinutes,
    decimal UnitPrice,
    int Quantity,
    DateTime LineStartAtUtc,
    DateTime LineEndAtUtc,
    string Status,
    int DisplayOrder,
    string? Notes,
    IReadOnlyCollection<AppointmentServiceEmployeeResult> Employees,
    long VersionNumber);

public sealed record AppointmentStatusHistoryResult(
    long Id,
    string? FromStatus,
    string ToStatus,
    string? Reason,
    DateTime ChangedAtUtc,
    long? ChangedByUserId,
    long BranchIdSnapshot,
    string? MetadataJson);

public sealed record AppointmentSummaryResult(
    long Id,
    string AppointmentNumber,
    long BranchId,
    string BranchCode,
    string BranchName,
    long? CustomerId,
    string CustomerDisplayName,
    string? CustomerMobile,
    string Source,
    string Status,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    int ServiceCount,
    IReadOnlyCollection<string> EmployeeNames,
    long VersionNumber);

public sealed record AppointmentDetailsResult(
    long Id,
    string AppointmentNumber,
    long BranchId,
    string BranchCode,
    string BranchName,
    long? CustomerId,
    string? CustomerCode,
    string CustomerDisplayName,
    string? CustomerMobile,
    string? GuestName,
    string? GuestMobileNormalized,
    string Source,
    string Status,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    string TimeZoneId,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string? Notes,
    string? CustomerNotes,
    string? CancellationReason,
    string? NoShowReason,
    DateTime? CheckedInAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    DateTime? CancelledAtUtc,
    IReadOnlyCollection<AppointmentServiceResult> Services,
    IReadOnlyCollection<AppointmentStatusHistoryResult> StatusHistory,
    long VersionNumber);

public sealed record AppointmentPageResult(
    IReadOnlyCollection<AppointmentSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public interface IAppointmentManagementService
{
    Task<AppointmentOptionsResult> GetOptionsAsync(
        long branchId,
        CancellationToken cancellationToken = default);

    Task<AppointmentPageResult> GetAppointmentsAsync(
        AppointmentListQuery query,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> GetAppointmentAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> CreateAppointmentAsync(
        CreateAppointmentCommand command,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> UpdateAppointmentAsync(
        UpdateAppointmentCommand command,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> ConfirmAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> CheckInAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> StartAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> CompleteAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> CancelAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailsResult> MarkNoShowAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class AppointmentValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Appointment request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class AppointmentNotFoundException(string message) : KeyNotFoundException(message);
public sealed class AppointmentConflictException(string message) : InvalidOperationException(message);
public sealed class AppointmentConcurrencyException()
    : InvalidOperationException("This appointment was changed by another user. Refresh the calendar and try again.");
public sealed class AppointmentAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.");
