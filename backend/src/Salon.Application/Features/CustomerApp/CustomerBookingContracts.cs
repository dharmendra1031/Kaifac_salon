using Salon.Application.Features.Appointments;

namespace Salon.Application.Features.CustomerApp;

public sealed record CustomerBookingServiceSelection(
    Guid ServiceId,
    Guid? PreferredEmployeeId);

public sealed record CustomerBookingOptionsResult(
    Guid BranchId,
    string BranchCode,
    string BranchName,
    DateOnly TodayLocalDate,
    string TimeZoneId,
    int SlotIntervalMinutes,
    CustomerBookingPolicyResult Policy,
    IReadOnlyCollection<AppointmentServiceOptionResult> Services,
    IReadOnlyCollection<AppointmentEmployeeOptionResult> Employees);

public sealed record CustomerBookingPolicyResult(
    bool OnlineBookingEnabled,
    string StaffSelectionMode,
    bool AllowAnyEmployee,
    string PaymentMode,
    string DepositType,
    decimal DepositValue,
    string ConfirmationMode,
    int MinimumNoticeMinutes,
    int MaximumAdvanceDays,
    int CancellationNoticeMinutes,
    int RescheduleNoticeMinutes,
    bool CouponsEnabled,
    bool LoyaltyEnabled);

public static class CustomerBookingContributionResolver
{
    public static decimal? ResolveSingleEmployeeValue(string contributionMethod) =>
        string.Equals(
            contributionMethod,
            Salon.Domain.Entities.AppointmentContributionMethods.Percentage,
            StringComparison.OrdinalIgnoreCase)
                ? 100m
                : null;
}

public sealed record CustomerBookingSlotSearchCommand(
    Guid BranchId,
    DateOnly From,
    DateOnly To,
    IReadOnlyCollection<CustomerBookingServiceSelection> Services);

public sealed record CreateCustomerBookingCommand(
    Guid BranchId,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    IReadOnlyCollection<CustomerBookingServiceSelection> Services,
    string? CustomerNotes,
    string IdempotencyKey);

public sealed record RescheduleCustomerBookingCommand(
    Guid AppointmentId,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    IReadOnlyCollection<CustomerBookingServiceSelection> Services,
    string? CustomerNotes,
    long VersionNumber);

public sealed record CancelCustomerBookingCommand(
    Guid AppointmentId,
    long VersionNumber,
    string Reason);

public sealed record CustomerBookingListQuery(
    string Scope,
    int Page,
    int PageSize);

public sealed record CustomerBookingServiceResult(
    Guid ServiceId,
    string ServiceCode,
    string ServiceNameEnglish,
    string ServiceNameArabic,
    int DurationMinutes,
    decimal UnitPrice,
    Guid EmployeeId,
    string EmployeeNameEnglish,
    string EmployeeNameArabic);

public sealed record CustomerBookingSummaryResult(
    Guid Id,
    string AppointmentNumber,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    string Status,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    int ServiceCount,
    IReadOnlyCollection<string> ServiceNames,
    decimal TotalPrice,
    IReadOnlyCollection<string> EmployeeNames,
    long VersionNumber,
    bool HasReview = false);

public sealed record CustomerBookingDetailsResult(
    Guid Id,
    string AppointmentNumber,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    string Status,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    string TimeZoneId,
    string? CustomerNotes,
    string? CancellationReason,
    IReadOnlyCollection<CustomerBookingServiceResult> Services,
    long VersionNumber);

public sealed record CustomerBookingPageResult(
    IReadOnlyCollection<CustomerBookingSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public interface ICustomerBookingService
{
    Task<CustomerBookingOptionsResult> GetOptionsAsync(
        Guid branchId,
        CancellationToken cancellationToken = default);

    Task<AppointmentSlotSearchResult> SearchAvailableSlotsAsync(
        CustomerBookingSlotSearchCommand command,
        CancellationToken cancellationToken = default);

    Task<CustomerBookingPageResult> GetBookingsAsync(
        CustomerBookingListQuery query,
        CancellationToken cancellationToken = default);

    Task<CustomerBookingDetailsResult> GetBookingAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<CustomerBookingDetailsResult> CreateBookingAsync(
        CreateCustomerBookingCommand command,
        CancellationToken cancellationToken = default);

    Task<CustomerBookingDetailsResult> RescheduleBookingAsync(
        RescheduleCustomerBookingCommand command,
        CancellationToken cancellationToken = default);

    Task<CustomerBookingDetailsResult> CancelBookingAsync(
        CancelCustomerBookingCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerBookingUnavailableException(string message)
    : UnauthorizedAccessException(message);

public sealed class CustomerBookingNotFoundException(string message)
    : KeyNotFoundException(message);

public sealed class CustomerBookingConflictException(string message)
    : InvalidOperationException(message);

public sealed class CustomerBookingConcurrencyException()
    : InvalidOperationException("This booking changed. Refresh and try again.");

public sealed class CustomerBookingValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Customer booking request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
