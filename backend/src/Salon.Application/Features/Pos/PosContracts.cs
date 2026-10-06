namespace Salon.Application.Features.Pos;

public static class PosPermissionCodes
{
    public const string View = "pos.view";
    public const string CreateSale = "pos.create_sale";
    public const string ApplyDiscount = "pos.apply_discount";
    public const string Refund = "pos.refund";
    public const string Void = "pos.void";
}

public sealed record OpenCashRegisterCommand(long BranchId, decimal OpeningFloatAmount);
public sealed record CloseCashRegisterCommand(long BranchId, decimal DeclaredCashAmount);
public sealed record ApproveCashRegisterVarianceCommand(long SessionId, string Reason);
public sealed record CashRegisterSessionResult(
    long Id, long BranchId, long CashierUserId, DateOnly BusinessDate,
    DateTime OpenedAtUtc, decimal OpeningFloatAmount, string Status,
    DateTime? ClosedAtUtc, decimal? CashReceivedAmount, decimal? CashChangeAmount,
    decimal? CashRefundAmount, decimal? ExpectedCashAmount, decimal? DeclaredCashAmount,
    decimal? VarianceAmount, string ApprovalStatus, long? ApprovedByUserId,
    DateTime? ApprovedAtUtc, string? ApprovalReason);

public interface IPosCashRegisterService
{
    Task<CashRegisterSessionResult?> GetCurrentAsync(long branchId, CancellationToken token = default);
    Task<IReadOnlyCollection<PendingCashRegisterVarianceResult>> GetPendingVariancesAsync(long branchId, CancellationToken token = default);
    Task<CashRegisterSessionResult> OpenAsync(OpenCashRegisterCommand command, CancellationToken token = default);
    Task<CashRegisterSessionResult> CloseAsync(CloseCashRegisterCommand command, CancellationToken token = default);
    Task<CashRegisterSessionResult> ApproveVarianceAsync(ApproveCashRegisterVarianceCommand command, CancellationToken token = default);
}

public sealed record PosBranchResult(
    long Id,
    string Code,
    string Name,
    int PosNo,
    string SalonName,
    string? Phone,
    string? Email,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    string CountryCode,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    DateOnly TodayLocalDate,
    bool CanCreateSale,
    bool CanApplyDiscount,
    bool CanRefund,
    bool CanVoid,
    bool CashRegisterRequired,
    bool AppointmentsEnabled);

public sealed record PosPaymentMethodResult(
    long SalonPaymentMethodId,
    string Code,
    string Name,
    int DisplayOrder,
    bool IsCash,
    string? ProviderCode);

public sealed record PosWorkspaceResult(
    PosBranchResult Branch,
    IReadOnlyCollection<PosPaymentMethodResult> PaymentMethods,
    IReadOnlyCollection<string> DiscountReasons);

public sealed record PosCatalogQuery(long BranchId, string? Search, int Limit = 100);

public sealed record PosCatalogItemResult(
    long Id,
    string Type,
    string Code,
    string NameEnglish,
    string NameArabic,
    string UnitOfMeasure,
    decimal UnitPrice,
    decimal AvailableQuantity,
    bool TrackStock,
    int? DurationMinutes,
    int? ValidityDays,
    decimal? DiscountPercentage,
    int? IncludedServiceCount,
    // Visual-first POS: actual uploaded artwork can be rendered, with type icon as fallback.
    string? ImageUrl = null,
    long? CategoryId = null,
    string? CategoryNameEnglish = null,
    string? CategoryNameArabic = null,
    int? CategoryDisplayOrder = null);

public sealed record PosEmployeeInput(
    long EmployeeId,
    bool IsPrimary,
    decimal? ContributionPercentage);

public sealed record PosSaleLineInput(
    string Type,
    long ItemId,
    decimal Quantity,
    decimal? ChargedUnitPrice,
    string? PriceOverrideReason,
    string? Notes,
    IReadOnlyCollection<PosEmployeeInput>? Employees = null);

public sealed record PosDiscountInput(
    int? LineIndex,
    string CalculationMethod,
    decimal Value,
    string Reason);

public sealed record PosPaymentInput(
    long SalonPaymentMethodId,
    decimal Amount,
    decimal? CashTenderedAmount,
    string? ExternalReference,
    string? MaskedDisplayData);

public sealed record PosSaleInput(
    long BranchId,
    long? CustomerId,
    string? GuestName,
    string? GuestMobile,
    long? AppointmentId,
    DateOnly? LocalBusinessDate,
    string? Notes,
    IReadOnlyCollection<PosSaleLineInput> Lines,
    IReadOnlyCollection<PosDiscountInput>? Discounts);

public sealed record QuotePosSaleCommand(PosSaleInput Sale);

public sealed record CompletePosSaleCommand(
    PosSaleInput Sale,
    IReadOnlyCollection<PosPaymentInput> Payments,
    string IdempotencyKey,
    long? HeldBillId = null,
    long? HeldBillVersionNumber = null);

public sealed record PosSaleLineResult(
    long? Id,
    int DisplayOrder,
    string Type,
    long ItemId,
    string Code,
    string NameEnglish,
    string NameArabic,
    decimal Quantity,
    decimal UnitPrice,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    // Repeated partial return ke liye quantity aur money dono ka remaining snapshot UI ko dete hain.
    decimal ReturnedQuantity = 0,
    decimal ReturnableQuantity = 0,
    decimal ReturnedAmount = 0,
    decimal ReturnableAmount = 0);

public sealed record PosSaleTotalsResult(
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal TaxableAmount,
    decimal TaxAmount,
    decimal RoundingAmount,
    decimal GrandTotalAmount,
    string CurrencyCode,
    int CurrencyDecimalDigits);

public sealed record PosSaleQuoteResult(
    DateOnly LocalBusinessDate,
    IReadOnlyCollection<PosSaleLineResult> Lines,
    PosSaleTotalsResult Totals);

public sealed record ReservePosInvoiceNumberCommand(long BranchId, string IdempotencyKey);

public sealed record PosInvoiceNumberReservationResult(string InvoiceNumber);

public sealed record PosPaymentResult(
    long Id,
    string PaymentNumber,
    string MethodCode,
    string MethodName,
    decimal Amount,
    decimal? CashTenderedAmount,
    decimal? CashChangeReturnedAmount,
    string Status,
    // Historical payment method disable hone ke baad bhi refund ko original method identity chahiye.
    long SalonPaymentMethodId = default,
    // Split/partial refund me har parent payment ka real remaining amount UI ko dena zaroori hai.
    decimal RefundedAmount = 0,
    decimal RefundableAmount = 0);

public sealed record PosInvoiceSummaryResult(
    long Id,
    string InvoiceNumber,
    long BranchId,
    string CustomerDisplayName,
    DateOnly LocalBusinessDate,
    string Status,
    string SettlementStatus,
    decimal GrandTotalAmount,
    decimal RefundedAmount,
    string CurrencyCode,
    long VersionNumber,
    // Historical receipt me current operator nahi, original invoice creator dikhana hai.
    string? CashierName = null,
    string? SalonName = null,
    string? BranchCode = null,
    string? BranchName = null,
    string? BranchPhone = null,
    string? BranchEmail = null,
    string? BranchAddressLine1 = null,
    string? BranchAddressLine2 = null,
    string? BranchLocality = null,
    string? BranchAdministrativeArea = null,
    string? BranchPostalCode = null);

public sealed record PosInvoiceResult(
    PosInvoiceSummaryResult Invoice,
    IReadOnlyCollection<PosSaleLineResult> Lines,
    IReadOnlyCollection<PosPaymentResult> Payments,
    PosSaleTotalsResult Totals);

public sealed record PosInvoiceListQuery(
    long? BranchId,
    DateOnly From,
    DateOnly To,
    string? Search,
    int Page,
    int PageSize);

public sealed record PosInvoicePageResult(
    IReadOnlyCollection<PosInvoiceSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record PosReturnLineInput(
    long InvoiceLineId,
    decimal Quantity,
    decimal RestockQuantity,
    string Disposition,
    string? Reason);

public sealed record PosRefundInput(
    long ParentPaymentId,
    long SalonPaymentMethodId,
    decimal Amount,
    string? ExternalReference,
    string? MaskedDisplayData);

public sealed record CreatePosReturnCommand(
    long InvoiceId,
    string Reason,
    IReadOnlyCollection<PosReturnLineInput> Lines,
    IReadOnlyCollection<PosRefundInput> Refunds,
    string IdempotencyKey);

public sealed record VoidPosInvoiceCommand(
    long InvoiceId,
    long VersionNumber,
    string Reason,
    IReadOnlyCollection<PosRefundInput> Refunds,
    string IdempotencyKey);

public partial interface IPosManagementService
{
    Task<PosWorkspaceResult> GetWorkspaceAsync(long branchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<PosCatalogItemResult>> GetCatalogAsync(PosCatalogQuery query, CancellationToken cancellationToken = default);
    Task<PosSaleQuoteResult> QuoteAsync(QuotePosSaleCommand command, CancellationToken cancellationToken = default);
    Task<PosInvoiceNumberReservationResult> ReserveInvoiceNumberAsync(ReservePosInvoiceNumberCommand command, CancellationToken cancellationToken = default);
    Task<PosInvoiceResult> CompleteAsync(CompletePosSaleCommand command, CancellationToken cancellationToken = default);
    Task<PosInvoicePageResult> GetInvoicesAsync(PosInvoiceListQuery query, CancellationToken cancellationToken = default);
    Task<PosInvoiceResult> GetInvoiceAsync(long id, CancellationToken cancellationToken = default);
    Task<PosInvoiceResult> ReturnAsync(CreatePosReturnCommand command, CancellationToken cancellationToken = default);
    Task<PosInvoiceResult> VoidAsync(VoidPosInvoiceCommand command, CancellationToken cancellationToken = default);
}

public sealed class PosValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("POS request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class PosNotFoundException(string message) : KeyNotFoundException(message);
public sealed class PosConflictException(string message) : InvalidOperationException(message);
public sealed class PosConcurrencyException()
    : InvalidOperationException("This POS record changed. Refresh and try again.");
public sealed class PosAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.");
public sealed class PosAuthorizationException(string message)
    : UnauthorizedAccessException(message);
