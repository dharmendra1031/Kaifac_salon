namespace Salon.Application.Features.Pos;

public static class PosPermissionCodes
{
    public const string View = "pos.view";
    public const string CreateSale = "pos.create_sale";
    public const string ApplyDiscount = "pos.apply_discount";
    public const string Refund = "pos.refund";
    public const string Void = "pos.void";
}

public sealed record OpenCashRegisterCommand(Guid BranchId, decimal OpeningFloatAmount);
public sealed record CloseCashRegisterCommand(Guid BranchId, decimal DeclaredCashAmount);
public sealed record ApproveCashRegisterVarianceCommand(Guid SessionId, string Reason);
public sealed record CashRegisterSessionResult(
    Guid Id, Guid BranchId, Guid CashierUserId, DateOnly BusinessDate,
    DateTime OpenedAtUtc, decimal OpeningFloatAmount, string Status,
    DateTime? ClosedAtUtc, decimal? CashReceivedAmount, decimal? CashChangeAmount,
    decimal? CashRefundAmount, decimal? ExpectedCashAmount, decimal? DeclaredCashAmount,
    decimal? VarianceAmount, string ApprovalStatus, Guid? ApprovedByUserId,
    DateTime? ApprovedAtUtc, string? ApprovalReason);

public interface IPosCashRegisterService
{
    Task<CashRegisterSessionResult?> GetCurrentAsync(Guid branchId, CancellationToken token = default);
    Task<CashRegisterSessionResult> OpenAsync(OpenCashRegisterCommand command, CancellationToken token = default);
    Task<CashRegisterSessionResult> CloseAsync(CloseCashRegisterCommand command, CancellationToken token = default);
    Task<CashRegisterSessionResult> ApproveVarianceAsync(ApproveCashRegisterVarianceCommand command, CancellationToken token = default);
}

public sealed record PosBranchResult(
    Guid Id,
    string Code,
    string Name,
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
    bool CanVoid);

public sealed record PosPaymentMethodResult(
    Guid SalonPaymentMethodId,
    string Code,
    string Name,
    int DisplayOrder,
    bool IsCash,
    string? ProviderCode);

public sealed record PosWorkspaceResult(
    PosBranchResult Branch,
    IReadOnlyCollection<PosPaymentMethodResult> PaymentMethods);

public sealed record PosCatalogQuery(Guid BranchId, string? Search, int Limit = 100);

public sealed record PosCatalogItemResult(
    Guid Id,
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
    string? ImageUrl = null);

public sealed record PosEmployeeInput(
    Guid EmployeeId,
    bool IsPrimary,
    decimal? ContributionPercentage);

public sealed record PosSaleLineInput(
    string Type,
    Guid ItemId,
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
    Guid SalonPaymentMethodId,
    decimal Amount,
    decimal? CashTenderedAmount,
    string? ExternalReference,
    string? MaskedDisplayData);

public sealed record PosSaleInput(
    Guid BranchId,
    Guid? CustomerId,
    string? GuestName,
    string? GuestMobile,
    Guid? AppointmentId,
    DateOnly? LocalBusinessDate,
    string? Notes,
    IReadOnlyCollection<PosSaleLineInput> Lines,
    IReadOnlyCollection<PosDiscountInput>? Discounts);

public sealed record QuotePosSaleCommand(PosSaleInput Sale);

public sealed record CompletePosSaleCommand(
    PosSaleInput Sale,
    IReadOnlyCollection<PosPaymentInput> Payments,
    string IdempotencyKey);

public sealed record PosSaleLineResult(
    Guid? Id,
    int DisplayOrder,
    string Type,
    Guid ItemId,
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

public sealed record PosPaymentResult(
    Guid Id,
    string PaymentNumber,
    string MethodCode,
    string MethodName,
    decimal Amount,
    decimal? CashTenderedAmount,
    decimal? CashChangeReturnedAmount,
    string Status,
    // Historical payment method disable hone ke baad bhi refund ko original method identity chahiye.
    Guid SalonPaymentMethodId = default,
    // Split/partial refund me har parent payment ka real remaining amount UI ko dena zaroori hai.
    decimal RefundedAmount = 0,
    decimal RefundableAmount = 0);

public sealed record PosInvoiceSummaryResult(
    Guid Id,
    string InvoiceNumber,
    Guid BranchId,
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
    Guid? BranchId,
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
    Guid InvoiceLineId,
    decimal Quantity,
    decimal RestockQuantity,
    string Disposition,
    string? Reason);

public sealed record PosRefundInput(
    Guid ParentPaymentId,
    Guid SalonPaymentMethodId,
    decimal Amount,
    string? ExternalReference,
    string? MaskedDisplayData);

public sealed record CreatePosReturnCommand(
    Guid InvoiceId,
    string Reason,
    IReadOnlyCollection<PosReturnLineInput> Lines,
    IReadOnlyCollection<PosRefundInput> Refunds,
    string IdempotencyKey);

public sealed record VoidPosInvoiceCommand(
    Guid InvoiceId,
    long VersionNumber,
    string Reason,
    IReadOnlyCollection<PosRefundInput> Refunds,
    string IdempotencyKey);

public interface IPosManagementService
{
    Task<PosWorkspaceResult> GetWorkspaceAsync(Guid branchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<PosCatalogItemResult>> GetCatalogAsync(PosCatalogQuery query, CancellationToken cancellationToken = default);
    Task<PosSaleQuoteResult> QuoteAsync(QuotePosSaleCommand command, CancellationToken cancellationToken = default);
    Task<PosInvoiceResult> CompleteAsync(CompletePosSaleCommand command, CancellationToken cancellationToken = default);
    Task<PosInvoicePageResult> GetInvoicesAsync(PosInvoiceListQuery query, CancellationToken cancellationToken = default);
    Task<PosInvoiceResult> GetInvoiceAsync(Guid id, CancellationToken cancellationToken = default);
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
