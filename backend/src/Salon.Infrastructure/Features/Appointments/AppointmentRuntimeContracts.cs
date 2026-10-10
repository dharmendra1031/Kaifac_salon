using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Appointments;

public sealed record AppointmentBranchRuntime(
    long BranchId,
    string BranchCode,
    string BranchName,
    string TimeZoneId,
    TimeZoneInfo TimeZone,
    DateOnly TodayLocalDate,
    int CurrencyDecimalDigits,
    int SlotIntervalMinutes,
    bool AllowWalkIn,
    int MaximumEmployeesPerService,
    string DefaultContributionMethod,
    CustomerBookingPolicyRuntime CustomerBookingPolicy,
    string PhoneCountryCode,
    int PhoneMinimumLength,
    int PhoneMaximumLength,
    bool EmployeeAvailabilityEnabled,
    bool EmployeeShiftsEnabled);

public sealed record CustomerBookingPolicyRuntime(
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
