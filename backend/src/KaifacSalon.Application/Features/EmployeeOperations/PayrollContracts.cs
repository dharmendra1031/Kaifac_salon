namespace KaifacSalon.Application.Features.EmployeeOperations;

public static class PayrollPermissionCodes
{
    public const string View = "payroll.view";
    public const string Manage = "payroll.manage";
    public const string Approve = "payroll.approve";
}

public sealed record PayrollEntryResult(
    Guid Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    decimal BaseSalaryAmount,
    decimal AttendanceDeductionAmount,
    decimal CommissionAmount,
    decimal AdjustmentAmount,
    decimal GrossAmount,
    decimal NetAmount,
    int ScheduledMinutes,
    int WorkedMinutes,
    int AbsentDays,
    string Status,
    string? Notes,
    long VersionNumber
);

public sealed record PayrollPeriodResult(
    Guid Id,
    string PeriodNumber,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    decimal GrossAmount,
    decimal DeductionAmount,
    decimal CommissionAmount,
    decimal NetAmount,
    DateTime? ApprovedAtUtc,
    DateTime? PaidAtUtc,
    string? PaymentReference,
    string? Notes,
    long VersionNumber,
    IReadOnlyCollection<PayrollEntryResult> Entries
);

public sealed record UpdatePayrollEntryCommand(
    decimal BaseSalaryAmount,
    decimal AttendanceDeductionAmount,
    decimal AdjustmentAmount,
    string? Notes,
    long VersionNumber
);

public interface IPayrollManagementService
{
    Task<IReadOnlyCollection<PayrollPeriodResult>> GetPeriodsAsync(
        CancellationToken token = default
    );
    Task<PayrollPeriodResult> GetPeriodAsync(Guid id, CancellationToken token = default);
    Task<PayrollPeriodResult> CreatePeriodAsync(
        DateOnly start,
        DateOnly end,
        string? notes,
        CancellationToken token = default
    );
    Task<PayrollPeriodResult> RecalculateAsync(Guid id, CancellationToken token = default);
    Task<PayrollEntryResult> UpdateEntryAsync(
        Guid periodId,
        Guid entryId,
        UpdatePayrollEntryCommand command,
        CancellationToken token = default
    );
    Task<PayrollPeriodResult> ApproveAsync(
        Guid id,
        long version,
        CancellationToken token = default
    );
    Task<PayrollPeriodResult> PayAsync(
        Guid id,
        string reference,
        long version,
        CancellationToken token = default
    );
    Task<PayrollPeriodResult> CancelAsync(Guid id, long version, CancellationToken token = default);
}

public sealed class PayrollValidationException(string message) : Exception(message);

public sealed class PayrollNotFoundException(string message) : Exception(message);

public sealed class PayrollConflictException(string message) : Exception(message);
