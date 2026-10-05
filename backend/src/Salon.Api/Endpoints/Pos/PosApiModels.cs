using Salon.Application.Features.Pos;

namespace Salon.Api.Endpoints.Pos;

public sealed record InvoiceLineTempRequest(string LineKey, string LineJson);

public sealed record SaveInvoiceLinesTempRequest(
    long BranchId,
    int PosNo,
    string DraftContextJson,
    IReadOnlyCollection<InvoiceLineTempRequest>? Lines);

public sealed record InvoiceLinesTempResponse(
    long BranchId,
    int PosNo,
    string DraftContextJson,
    IReadOnlyCollection<InvoiceLineTempRequest> Lines);

public sealed record PosEmployeeRequest(
    long EmployeeId,
    bool IsPrimary,
    decimal? ContributionPercentage)
{
    public PosEmployeeInput ToInput() =>
        new(EmployeeId, IsPrimary, ContributionPercentage);
}

public sealed record PosSaleLineRequest(
    string Type,
    long ItemId,
    decimal Quantity,
    decimal? ChargedUnitPrice,
    string? PriceOverrideReason,
    string? Notes,
    IReadOnlyCollection<PosEmployeeRequest>? Employees)
{
    public PosSaleLineInput ToInput() => new(
        Type,
        ItemId,
        Quantity,
        ChargedUnitPrice,
        PriceOverrideReason,
        Notes,
        Employees?.Select(item => item.ToInput()).ToArray());
}

public sealed record PosDiscountRequest(
    int? LineIndex,
    string CalculationMethod,
    decimal Value,
    string Reason)
{
    public PosDiscountInput ToInput() =>
        new(LineIndex, CalculationMethod, Value, Reason);
}

public sealed record PosPaymentRequest(
    long SalonPaymentMethodId,
    decimal Amount,
    decimal? CashTenderedAmount,
    string? ExternalReference,
    string? MaskedDisplayData)
{
    public PosPaymentInput ToInput() => new(
        SalonPaymentMethodId,
        Amount,
        CashTenderedAmount,
        ExternalReference,
        MaskedDisplayData);
}

public sealed record PosSaleRequest(
    long BranchId,
    long? CustomerId,
    string? GuestName,
    string? GuestMobile,
    long? AppointmentId,
    DateOnly? LocalBusinessDate,
    string? Notes,
    IReadOnlyCollection<PosSaleLineRequest>? Lines,
    IReadOnlyCollection<PosDiscountRequest>? Discounts)
{
    public PosSaleInput ToInput() => new(
        BranchId,
        CustomerId,
        GuestName,
        GuestMobile,
        AppointmentId,
        LocalBusinessDate,
        Notes,
        Lines?.Select(item => item.ToInput()).ToArray() ?? [],
        Discounts?.Select(item => item.ToInput()).ToArray());
}

public sealed record QuotePosSaleRequest(PosSaleRequest Sale)
{
    public QuotePosSaleCommand ToCommand() => new(Sale.ToInput());
}

public sealed record ReservePosInvoiceNumberRequest(long BranchId, string IdempotencyKey)
{
    public ReservePosInvoiceNumberCommand ToCommand() => new(BranchId, IdempotencyKey);
}

public sealed record CompletePosSaleRequest(
    PosSaleRequest Sale,
    IReadOnlyCollection<PosPaymentRequest>? Payments,
    string IdempotencyKey,
    long? HeldBillId = null,
    long? HeldBillVersionNumber = null)
{
    public CompletePosSaleCommand ToCommand() => new(
        Sale.ToInput(),
        Payments?.Select(item => item.ToInput()).ToArray() ?? [],
        IdempotencyKey,
        HeldBillId,
        HeldBillVersionNumber);
}

public sealed record PosReturnLineRequest(
    long InvoiceLineId,
    decimal Quantity,
    decimal RestockQuantity,
    string Disposition,
    string? Reason)
{
    public PosReturnLineInput ToInput() =>
        new(InvoiceLineId, Quantity, RestockQuantity, Disposition, Reason);
}

public sealed record PosRefundRequest(
    long ParentPaymentId,
    long SalonPaymentMethodId,
    decimal Amount,
    string? ExternalReference,
    string? MaskedDisplayData)
{
    public PosRefundInput ToInput() => new(
        ParentPaymentId,
        SalonPaymentMethodId,
        Amount,
        ExternalReference,
        MaskedDisplayData);
}

public sealed record CreatePosReturnRequest(
    long InvoiceId,
    string Reason,
    IReadOnlyCollection<PosReturnLineRequest>? Lines,
    IReadOnlyCollection<PosRefundRequest>? Refunds,
    string IdempotencyKey)
{
    public CreatePosReturnCommand ToCommand() => new(
        InvoiceId,
        Reason,
        Lines?.Select(item => item.ToInput()).ToArray() ?? [],
        Refunds?.Select(item => item.ToInput()).ToArray() ?? [],
        IdempotencyKey);
}

public sealed record VoidPosInvoiceRequest(
    long VersionNumber,
    string Reason,
    IReadOnlyCollection<PosRefundRequest>? Refunds,
    string IdempotencyKey)
{
    public VoidPosInvoiceCommand ToCommand(long invoiceId) => new(
        invoiceId,
        VersionNumber,
        Reason,
        Refunds?.Select(item => item.ToInput()).ToArray() ?? [],
        IdempotencyKey);
}
