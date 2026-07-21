using KaifacSalon.Domain.Entities;

namespace KaifacSalon.Infrastructure.Features.Pos;

internal sealed record PricedPosSale(
    DateOnly LocalBusinessDate,
    PosCustomerSnapshot? Customer,
    string? GuestName,
    string? GuestMobile,
    SalonAppointment? Appointment,
    IReadOnlyList<PricedPosLine> Lines,
    IReadOnlyList<PricedPosAdjustment> Adjustments,
    decimal GrossAmount,
    decimal LineAdjustmentAmount,
    decimal InvoiceAdjustmentAmount,
    decimal TaxableAmount,
    decimal TaxAmount,
    decimal RoundingAmount,
    decimal GrandTotalAmount);

internal sealed record PosCustomerSnapshot(
    Guid Id,
    string Code,
    string Name,
    string Mobile);

internal sealed class PricedPosLine
{
    public required string Type { get; init; }
    public required Guid ItemId { get; init; }
    public required string Code { get; init; }
    public required string NameEnglish { get; init; }
    public required string NameArabic { get; init; }
    public required string UnitOfMeasure { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal CatalogUnitPrice { get; init; }
    public required decimal ChargedUnitPrice { get; init; }
    public string? PriceOverrideReason { get; init; }
    public decimal? ProductUnitCost { get; init; }
    public bool TrackStock { get; init; }
    public Guid? AppointmentServiceId { get; init; }
    public required int DisplayOrder { get; init; }
    public string? Notes { get; init; }
    public required List<PricedPosEmployee> Employees { get; init; }
    public decimal GrossAmount { get; set; }
    public decimal LineAdjustmentAmount { get; set; }
    public decimal InvoiceAdjustmentAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public required List<PricedTaxComponent> TaxComponents { get; init; }
}

internal sealed record PricedPosEmployee(
    Guid EmployeeId,
    string Code,
    string Name,
    bool IsPrimary,
    string ContributionMethod,
    decimal? ContributionValue);

internal sealed record PricedTaxComponent(
    Guid TaxSchemeId,
    Guid TaxComponentId,
    string Code,
    string Name,
    bool PricesIncludeTax,
    decimal Rate,
    decimal TaxableAmount,
    decimal TaxAmount,
    int CalculationOrder,
    int DisplayOrder);

internal sealed record PricedPosAdjustment(
    int? LineIndex,
    string CalculationMethod,
    decimal RequestedValue,
    decimal Amount,
    string Reason,
    int DisplayOrder,
    IReadOnlyList<PricedPosAllocation> Allocations);

internal sealed record PricedPosAllocation(
    int LineIndex,
    decimal Amount,
    int DisplayOrder);

internal sealed record EffectiveTaxComponent(
    Guid TaxSchemeId,
    Guid TaxComponentId,
    string Code,
    string Name,
    bool PricesIncludeTax,
    decimal Rate,
    int CalculationOrder,
    int DisplayOrder);
