namespace KaifacSalon.Application.Features.Invoices;

public static class InvoicePermissionCodes
{
    // Reuse the established POS permission catalog instead of introducing duplicate invoice permissions.
    public const string View = "pos.view";
    public const string Create = "pos.create_sale";
    public const string ManageDraft = "pos.create_sale";
    public const string ApplyDiscount = "pos.apply_discount";
    public const string Post = "pos.create_sale";
    public const string CollectPayment = "pos.create_sale";
    public const string RefundPayment = "pos.refund";
    public const string Void = "pos.void";
    public const string Print = "pos.view";
}

public sealed record InvoiceBranchOptionResult(
    Guid Id,
    string Code,
    string Name,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    bool CanCreate,
    bool CanPost,
    bool CanCollectPayment,
    bool CanRefund,
    bool CanVoid);

public sealed record InvoiceCustomerOptionResult(
    Guid Id,
    string Code,
    string FullName,
    string Mobile);

public sealed record InvoiceServiceOptionResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    decimal EffectivePrice,
    bool Taxable);

public sealed record InvoiceProductOptionResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string UnitOfMeasure,
    decimal EffectivePrice,
    decimal AvailableQuantity,
    bool TrackStock,
    bool Taxable);

public sealed record InvoicePaymentMethodOptionResult(
    Guid Id,
    string Code,
    string Name,
    string? ProviderCode,
    bool RequiresExternalReference,
    bool SupportsRefund);

public sealed record InvoiceEmployeeOptionResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    IReadOnlyCollection<Guid> ServiceIds);

public sealed record InvoiceOptionsResult(
    DateOnly TodayLocalDate,
    IReadOnlyCollection<InvoiceBranchOptionResult> Branches,
    IReadOnlyCollection<InvoiceServiceOptionResult> Services,
    IReadOnlyCollection<InvoiceProductOptionResult> Products,
    IReadOnlyCollection<InvoicePaymentMethodOptionResult> PaymentMethods,
    IReadOnlyCollection<InvoiceEmployeeOptionResult> Employees);

public sealed record InvoiceDiscountInput(
    string Method,
    decimal Value,
    string? Reason);

public sealed record InvoiceLineEmployeeInput(
    Guid EmployeeId,
    bool IsPrimary,
    string ContributionMethod,
    decimal? ContributionValue);

public sealed record InvoiceLineInput(
    string LineType,
    Guid? ServiceId,
    Guid? ProductId,
    Guid? AppointmentServiceId,
    decimal Quantity,
    decimal? UnitPriceOverride,
    string? UnitPriceOverrideReason,
    InvoiceDiscountInput? Discount,
    string? Notes,
    IReadOnlyCollection<InvoiceLineEmployeeInput> Employees);

public sealed record CreateInvoiceDraftCommand(
    Guid BranchId,
    Guid? AppointmentId,
    Guid? CustomerId,
    string? GuestName,
    string? GuestMobile,
    InvoiceDiscountInput? InvoiceDiscount,
    string? Notes,
    IReadOnlyCollection<InvoiceLineInput> Lines,
    string? IdempotencyKey);

public sealed record UpdateInvoiceDraftCommand(
    Guid Id,
    Guid BranchId,
    Guid? AppointmentId,
    Guid? CustomerId,
    string? GuestName,
    string? GuestMobile,
    InvoiceDiscountInput? InvoiceDiscount,
    string? Notes,
    IReadOnlyCollection<InvoiceLineInput> Lines,
    long VersionNumber);

public sealed record PostInvoiceCommand(
    Guid Id,
    long VersionNumber);

public sealed record VoidInvoiceCommand(
    Guid Id,
    long VersionNumber,
    string Reason);

public sealed record CollectInvoicePaymentCommand(
    Guid InvoiceId,
    Guid PaymentMethodId,
    decimal Amount,
    decimal TipAmount,
    string? ExternalReference,
    string? ProviderPayload,
    string? IdempotencyKey,
    long InvoiceVersionNumber);

public sealed record RefundInvoicePaymentCommand(
    Guid InvoiceId,
    Guid PaymentId,
    decimal Amount,
    string Reason,
    string? ExternalReference,
    string? IdempotencyKey,
    long InvoiceVersionNumber);

public sealed record InvoiceListQuery(
    Guid? BranchId,
    DateOnly From,
    DateOnly To,
    string? Status,
    string? PaymentStatus,
    Guid? CustomerId,
    Guid? AppointmentId,
    string? Search,
    int Page,
    int PageSize);

public sealed record InvoiceLineEmployeeResult(
    Guid Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeNameEnglish,
    string EmployeeNameArabic,
    bool IsPrimary,
    string ContributionMethod,
    decimal? ContributionValue);

public sealed record InvoiceLineTaxComponentResult(
    Guid Id,
    Guid? TaxSchemeId,
    Guid? TaxComponentId,
    string Code,
    string NameEnglish,
    string NameArabic,
    bool PricesIncludeTax,
    decimal Rate,
    decimal TaxableAmount,
    decimal TaxAmount,
    int DisplayOrder);

public sealed record InvoiceLineResult(
    Guid Id,
    string LineType,
    Guid? ServiceId,
    Guid? ProductId,
    Guid? AppointmentServiceId,
    string ItemCode,
    string ItemNameEnglish,
    string ItemNameArabic,
    string? UnitOfMeasure,
    decimal Quantity,
    decimal CatalogUnitPrice,
    decimal UnitPrice,
    string? PriceOverrideReason,
    decimal GrossAmount,
    string? DiscountMethod,
    decimal? DiscountValue,
    string? DiscountReason,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal NetAmount,
    int DisplayOrder,
    string? Notes,
    IReadOnlyCollection<InvoiceLineEmployeeResult> Employees,
    IReadOnlyCollection<InvoiceLineTaxComponentResult> TaxComponents,
    long VersionNumber);

public sealed record InvoicePaymentResult(
    Guid Id,
    string PaymentNumber,
    Guid PaymentMethodId,
    string PaymentMethodCode,
    string PaymentMethodName,
    string Direction,
    string Status,
    decimal Amount,
    decimal TipAmount,
    string CurrencyCode,
    Guid? ParentPaymentId,
    string? ProviderCode,
    string? ExternalReference,
    DateTime ReceivedAtUtc,
    DateTime? SettledAtUtc,
    string? Reason,
    string? FailureReason,
    long VersionNumber);

public sealed record InvoiceStatusHistoryResult(
    Guid Id,
    string? FromStatus,
    string ToStatus,
    string? Reason,
    DateTime ChangedAtUtc,
    Guid? ChangedByUserId,
    Guid BranchIdSnapshot,
    string? MetadataJson);

public sealed record InvoiceSummaryResult(
    Guid Id,
    string? InvoiceNumber,
    string Source,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    Guid? AppointmentId,
    string? AppointmentNumber,
    Guid? CustomerId,
    string CustomerDisplayName,
    string? CustomerMobile,
    string Status,
    string PaymentStatus,
    DateOnly LocalBusinessDate,
    string CurrencyCode,
    decimal GrandTotalAmount,
    decimal PaidAmount,
    decimal RefundedAmount,
    decimal BalanceDueAmount,
    int LineCount,
    long VersionNumber);

public sealed record InvoiceDetailsResult(
    Guid Id,
    string? InvoiceNumber,
    string Source,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    Guid? AppointmentId,
    string? AppointmentNumber,
    Guid? CustomerId,
    string? CustomerCode,
    string CustomerDisplayName,
    string? CustomerMobile,
    string? GuestName,
    string? GuestMobileNormalized,
    string Status,
    string PaymentStatus,
    DateOnly LocalBusinessDate,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    decimal SubtotalAmount,
    decimal LineDiscountAmount,
    string? InvoiceDiscountMethod,
    decimal? InvoiceDiscountValue,
    string? InvoiceDiscountReason,
    decimal InvoiceDiscountAmount,
    decimal TaxAmount,
    decimal RoundingAmount,
    decimal GrandTotalAmount,
    decimal PaidAmount,
    decimal RefundedAmount,
    decimal TipAmount,
    decimal BalanceDueAmount,
    string? Notes,
    string? VoidReason,
    DateTime? PostedAtUtc,
    DateTime? PaidAtUtc,
    DateTime? VoidedAtUtc,
    IReadOnlyCollection<InvoiceLineResult> Lines,
    IReadOnlyCollection<InvoicePaymentResult> Payments,
    IReadOnlyCollection<InvoiceStatusHistoryResult> StatusHistory,
    long VersionNumber);

public sealed record InvoicePageResult(
    IReadOnlyCollection<InvoiceSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public interface IInvoiceManagementService
{
    Task<InvoiceOptionsResult> GetOptionsAsync(
        Guid branchId,
        CancellationToken cancellationToken = default);

    Task<InvoicePageResult> GetInvoicesAsync(
        InvoiceListQuery query,
        CancellationToken cancellationToken = default);

    Task<InvoiceDetailsResult> GetInvoiceAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<InvoiceDetailsResult> CreateDraftAsync(
        CreateInvoiceDraftCommand command,
        CancellationToken cancellationToken = default);

    Task<InvoiceDetailsResult> UpdateDraftAsync(
        UpdateInvoiceDraftCommand command,
        CancellationToken cancellationToken = default);

    Task<InvoiceDetailsResult> PostAsync(
        PostInvoiceCommand command,
        CancellationToken cancellationToken = default);

    Task<InvoiceDetailsResult> CollectPaymentAsync(
        CollectInvoicePaymentCommand command,
        CancellationToken cancellationToken = default);

    Task<InvoiceDetailsResult> RefundPaymentAsync(
        RefundInvoicePaymentCommand command,
        CancellationToken cancellationToken = default);

    Task<InvoiceDetailsResult> VoidAsync(
        VoidInvoiceCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class InvoiceValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Invoice request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class InvoiceNotFoundException(string message) : KeyNotFoundException(message);
public sealed class InvoiceConflictException(string message) : InvalidOperationException(message);
public sealed class InvoiceConcurrencyException()
    : InvalidOperationException("This invoice was changed by another user. Refresh and try again.");
public sealed class InvoiceAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.");
