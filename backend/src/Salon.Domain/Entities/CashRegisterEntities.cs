namespace Salon.Domain.Entities;

public sealed class CashRegisterSession : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid CashierUserId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public DateTime OpenedAtUtc { get; set; }
    public decimal OpeningFloatAmount { get; set; }
    public string Status { get; set; } = CashRegisterStatuses.Open;
    public DateTime? ClosedAtUtc { get; set; }
    public decimal? CashReceivedAmount { get; set; }
    public decimal? CashChangeAmount { get; set; }
    public decimal? CashRefundAmount { get; set; }
    public decimal? ExpectedCashAmount { get; set; }
    public decimal? DeclaredCashAmount { get; set; }
    public decimal? VarianceAmount { get; set; }
    public string ApprovalStatus { get; set; } = CashRegisterApprovalStatuses.NotRequired;
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovalReason { get; set; }
}

public static class CashRegisterStatuses
{
    public const string Open = "OPEN";
    public const string Closed = "CLOSED";
}

public static class CashRegisterApprovalStatuses
{
    public const string NotRequired = "NOT_REQUIRED";
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
}
