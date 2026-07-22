using KaifacSalon.Application.Features.Pos;

namespace KaifacSalon.Api.Endpoints.Pos;

public sealed record PosEmployeeRequest(
    Guid EmployeeId,
    bool IsPrimary,
    decimal? ContributionPercentage)
{
    public PosEmployeeInput ToInput() =>
        new(EmployeeId, IsPrimary, ContributionPercentage);
}

public sealed record PosSaleLineRequest(
    string Type,
    Guid ItemId,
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
    Guid SalonPaymentMethodId,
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
    Guid BranchId,
    Guid? CustomerId,
    string? GuestName,
    string? GuestMobile,
    Guid? AppointmentId,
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

public sealed record CompletePosSaleRequest(
    PosSaleRequest Sale,
    IReadOnlyCollection<PosPaymentRequest>? Payments,
    string IdempotencyKey)
{
    public CompletePosSaleCommand ToCommand() => new(
        Sale.ToInput(),
        Payments?.Select(item => item.ToInput()).ToArray() ?? [],
        IdempotencyKey);
}

public sealed record PosReturnLineRequest(
    Guid InvoiceLineId,
    decimal Quantity,
    decimal RestockQuantity,
    string Disposition,
    string? Reason)
{
    public PosReturnLineInput ToInput() =>
        new(InvoiceLineId, Quantity, RestockQuantity, Disposition, Reason);
}

public sealed record PosRefundRequest(
    Guid ParentPaymentId,
    Guid SalonPaymentMethodId,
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
    Guid InvoiceId,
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
    public VoidPosInvoiceCommand ToCommand(Guid invoiceId) => new(
        invoiceId,
        VersionNumber,
        Reason,
        Refunds?.Select(item => item.ToInput()).ToArray() ?? [],
        IdempotencyKey);
}
