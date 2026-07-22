namespace KaifacSalon.Domain.Entities;

public sealed class EmployeeTimeOff : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid? BranchId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public required string Type { get; set; }
    public required string Status { get; set; }
    public required string Reason { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }

    public EmployeeProfile Employee { get; set; } = null!;
    public Branch? Branch { get; set; }
}

public sealed class AttendanceRecord : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid EmployeeId { get; set; }
    public DateOnly LocalAttendanceDate { get; set; }
    public required string Status { get; set; }
    public DateTime? CheckInAtUtc { get; set; }
    public DateTime? CheckOutAtUtc { get; set; }
    public int ScheduledMinutes { get; set; }
    public int WorkedMinutes { get; set; }
    public int BreakMinutes { get; set; }
    public int LateMinutes { get; set; }
    public int OvertimeMinutes { get; set; }
    public required string Source { get; set; }
    public string? Notes { get; set; }

    public EmployeeProfile Employee { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}

public sealed class CommissionRule : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? EmployeeId { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ProductId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string AppliesTo { get; set; }
    public required string CalculationMethod { get; set; }
    public required string Basis { get; set; }
    public decimal Value { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public int Priority { get; set; }

    public Branch? Branch { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public SalonService? Service { get; set; }
    public Product? Product { get; set; }
}

public sealed class EmployeeCommission : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public Guid InvoiceLineEmployeeId { get; set; }
    public Guid? CommissionRuleId { get; set; }
    public Guid? ReversesCommissionId { get; set; }
    public DateOnly LocalBusinessDate { get; set; }
    public required string Status { get; set; }
    public required string CalculationMethodSnapshot { get; set; }
    public required string BasisSnapshot { get; set; }
    public decimal BasisAmount { get; set; }
    public decimal RuleValue { get; set; }
    public decimal ContributionPercentage { get; set; }
    public decimal CommissionAmount { get; set; }
    public DateTime EarnedAtUtc { get; set; }
    public string? Reason { get; set; }

    public EmployeeProfile Employee { get; set; } = null!;
    public SalonInvoice Invoice { get; set; } = null!;
    public InvoiceLine InvoiceLine { get; set; } = null!;
    public InvoiceLineEmployee InvoiceLineEmployee { get; set; } = null!;
    public CommissionRule? CommissionRule { get; set; }
    public EmployeeCommission? ReversesCommission { get; set; }
}

public sealed class PayrollPeriod : AuditableEntity
{
    public Guid SalonId { get; set; }
    public required string PeriodNumber { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public required string Status { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal DeductionAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal NetAmount { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public Guid? PaidByUserId { get; set; }
    public string? PaymentReference { get; set; }
    public string? Notes { get; set; }

    public ICollection<PayrollEntry> Entries { get; set; } = new List<PayrollEntry>();
}

public sealed class PayrollEntry : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid PayrollPeriodId { get; set; }
    public Guid EmployeeId { get; set; }
    public required string EmployeeCodeSnapshot { get; set; }
    public required string EmployeeNameSnapshot { get; set; }
    public decimal BaseSalaryAmount { get; set; }
    public decimal AttendanceDeductionAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal AdjustmentAmount { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal NetAmount { get; set; }
    public int ScheduledMinutes { get; set; }
    public int WorkedMinutes { get; set; }
    public int AbsentDays { get; set; }
    public required string Status { get; set; }
    public string? Notes { get; set; }

    public PayrollPeriod PayrollPeriod { get; set; } = null!;
    public EmployeeProfile Employee { get; set; } = null!;
}

public static class EmployeeTimeOffTypes
{
    public const string AnnualLeave = "ANNUAL_LEAVE";
    public const string SickLeave = "SICK_LEAVE";
    public const string UnpaidLeave = "UNPAID_LEAVE";
    public const string Other = "OTHER";
}

public static class EmployeeTimeOffStatuses
{
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Cancelled = "CANCELLED";
}

public static class AttendanceStatuses
{
    public const string Present = "PRESENT";
    public const string Absent = "ABSENT";
    public const string Leave = "LEAVE";
    public const string HalfDay = "HALF_DAY";
}

public static class AttendanceSources
{
    public const string Manual = "MANUAL";
    public const string Clock = "CLOCK";
    public const string Import = "IMPORT";
}

public static class CommissionAppliesTo
{
    public const string Service = "SERVICE";
    public const string Product = "PRODUCT";
    public const string All = "ALL";
}

public static class CommissionCalculationMethods
{
    public const string Percentage = "PERCENTAGE";
    public const string Fixed = "FIXED";
}

public static class CommissionBases
{
    public const string Gross = "GROSS";
    public const string NetBeforeTax = "NET_BEFORE_TAX";
    public const string NetAfterTax = "NET_AFTER_TAX";
}

public static class EmployeeCommissionStatuses
{
    public const string Earned = "EARNED";
    public const string Reversed = "REVERSED";
}

public static class PayrollStatuses
{
    public const string Draft = "DRAFT";
    public const string Approved = "APPROVED";
    public const string Paid = "PAID";
    public const string Cancelled = "CANCELLED";
}
