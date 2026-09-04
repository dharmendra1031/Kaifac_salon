namespace Salon.Application.Features.Pos;

public sealed record PendingCashRegisterVarianceResult(
    long Id,
    long BranchId,
    long CashierUserId,
    string CashierName,
    DateOnly BusinessDate,
    DateTime OpenedAtUtc,
    DateTime ClosedAtUtc,
    decimal ExpectedCashAmount,
    decimal DeclaredCashAmount,
    decimal VarianceAmount);
