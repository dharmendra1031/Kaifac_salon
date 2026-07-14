using KaifacSalon.Application.Features.Administration;

namespace KaifacSalon.Api.Endpoints.Administration;

public sealed record UpdateBranchSettingsOverrideRequest(
    string? CurrencyCode,
    string? CurrencySymbol,
    int? CurrencyDecimalDigits,
    string? TimeZoneId,
    string? DateFormat,
    string? TimeFormat,
    string? InvoiceRoundingMode,
    int? InvoiceRoundingDecimalDigits,
    bool? IsTaxEnabled,
    bool? PricesIncludeTax,
    long VersionNumber)
{
    public UpdateBranchSettingsOverrideCommand ToCommand(Guid branchId) => new(
        branchId,
        CurrencyCode,
        CurrencySymbol,
        CurrencyDecimalDigits,
        TimeZoneId,
        DateFormat,
        TimeFormat,
        InvoiceRoundingMode,
        InvoiceRoundingDecimalDigits,
        IsTaxEnabled,
        PricesIncludeTax,
        VersionNumber);
}

public sealed record CreateTaxSchemeRequest(
    string Code,
    string Name,
    bool PricesIncludeTax)
{
    public CreateTaxSchemeCommand ToCommand() => new(Code, Name, PricesIncludeTax);
}

public sealed record UpdateTaxSchemeRequest(
    string Name,
    bool PricesIncludeTax,
    long VersionNumber)
{
    public UpdateTaxSchemeCommand ToCommand(Guid id) => new(
        id,
        Name,
        PricesIncludeTax,
        VersionNumber);
}

public sealed record CreateTaxComponentRequest(
    Guid TaxSchemeId,
    string Code,
    string Name,
    int CalculationOrder)
{
    public CreateTaxComponentCommand ToCommand() => new(
        TaxSchemeId,
        Code,
        Name,
        CalculationOrder);
}

public sealed record UpdateTaxComponentRequest(
    string Name,
    int CalculationOrder,
    long VersionNumber)
{
    public UpdateTaxComponentCommand ToCommand(Guid id) => new(
        id,
        Name,
        CalculationOrder,
        VersionNumber);
}

public sealed record CreateTaxRateRequest(
    Guid TaxComponentId,
    string ScopeType,
    Guid? BranchId,
    decimal Percentage,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo)
{
    public CreateTaxRateCommand ToCommand() => new(
        TaxComponentId,
        ScopeType,
        BranchId,
        Percentage,
        EffectiveFrom,
        EffectiveTo);
}

public sealed record UpdateTaxRateRequest(
    string ScopeType,
    Guid? BranchId,
    decimal Percentage,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsEnabled,
    long VersionNumber)
{
    public UpdateTaxRateCommand ToCommand(Guid id) => new(
        id,
        ScopeType,
        BranchId,
        Percentage,
        EffectiveFrom,
        EffectiveTo,
        IsEnabled,
        VersionNumber);
}

public sealed record CreateNotificationTemplateRequest(
    string ScopeType,
    Guid? BranchId,
    Guid LanguageId,
    string Code,
    string Channel,
    string? Subject,
    string Body)
{
    public CreateNotificationTemplateCommand ToCommand() => new(
        ScopeType,
        BranchId,
        LanguageId,
        Code,
        Channel,
        Subject,
        Body);
}

public sealed record UpdateNotificationTemplateRequest(
    string ScopeType,
    Guid? BranchId,
    Guid LanguageId,
    string Code,
    string Channel,
    string? Subject,
    string Body,
    long VersionNumber)
{
    public UpdateNotificationTemplateCommand ToCommand(Guid id) => new(
        id,
        ScopeType,
        BranchId,
        LanguageId,
        Code,
        Channel,
        Subject,
        Body,
        VersionNumber);
}
