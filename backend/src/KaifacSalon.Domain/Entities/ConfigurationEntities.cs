namespace KaifacSalon.Domain.Entities;

public sealed class SettingDefinition : MasterEntity
{
    public required string Key { get; set; }
    public required string DataType { get; set; }
    public string? DefaultValueJson { get; set; }
    public string? MinimumValue { get; set; }
    public string? MaximumValue { get; set; }
    public string? AllowedValuesJson { get; set; }
    public bool IsBranchOverridable { get; set; }
    public string? RequiredPermissionCode { get; set; }
}

public sealed class SalonSettingValue : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid SettingDefinitionId { get; set; }
    public required string ValueJson { get; set; }
    public Salon Salon { get; set; } = null!;
    public SettingDefinition SettingDefinition { get; set; } = null!;
}

public sealed class BranchSettingValue : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid SettingDefinitionId { get; set; }
    public required string ValueJson { get; set; }
    public Branch Branch { get; set; } = null!;
    public SettingDefinition SettingDefinition { get; set; } = null!;
}

public sealed class ModuleCatalog : MasterEntity
{
    public Guid? ParentModuleId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsCore { get; set; }
    public ModuleCatalog? ParentModule { get; set; }
    public ICollection<ModuleCatalog> Children { get; set; } = new List<ModuleCatalog>();
}

public sealed class ModuleDependency
{
    public Guid ModuleId { get; set; }
    public Guid DependsOnModuleId { get; set; }
    public ModuleCatalog Module { get; set; } = null!;
    public ModuleCatalog DependsOnModule { get; set; } = null!;
}

public sealed class SalonModuleEntitlement : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid ModuleId { get; set; }
    public bool IsAllowed { get; set; } = true;
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public Salon Salon { get; set; } = null!;
    public ModuleCatalog Module { get; set; } = null!;
}

public sealed class SalonModuleSetting : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid ModuleId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public Salon Salon { get; set; } = null!;
    public ModuleCatalog Module { get; set; } = null!;
}

public sealed class BranchModuleOverride : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid ModuleId { get; set; }
    public bool IsEnabled { get; set; }
    public bool OverrideSalonSetting { get; set; } = true;
    public Branch Branch { get; set; } = null!;
    public ModuleCatalog Module { get; set; } = null!;
}

public sealed class PaymentMethodCatalog : MasterEntity
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string? SupportedCountryCodesJson { get; set; }
}

public sealed class SalonPaymentMethod : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid PaymentMethodId { get; set; }
    public required string DisplayName { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string? ProviderCode { get; set; }
    public string? SecretReference { get; set; }
    public Salon Salon { get; set; } = null!;
    public PaymentMethodCatalog PaymentMethod { get; set; } = null!;
}

public sealed class BranchPaymentMethodOverride : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid PaymentMethodId { get; set; }
    public bool IsEnabled { get; set; }
    public int? DisplayOrder { get; set; }
    public Branch Branch { get; set; } = null!;
    public PaymentMethodCatalog PaymentMethod { get; set; } = null!;
}

public sealed class TaxScheme : MasterEntity
{
    public Guid SalonId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string CountryCode { get; set; }
    public bool PricesIncludeTax { get; set; }
    public Salon Salon { get; set; } = null!;
    public ICollection<TaxComponent> Components { get; set; } = new List<TaxComponent>();
}

public sealed class TaxComponent : MasterEntity
{
    public Guid TaxSchemeId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public int CalculationOrder { get; set; }
    public TaxScheme TaxScheme { get; set; } = null!;
    public ICollection<TaxRate> Rates { get; set; } = new List<TaxRate>();
}

public sealed class TaxRate : AuditableEntity
{
    public Guid TaxComponentId { get; set; }
    public Guid? BranchId { get; set; }
    public required string ScopeType { get; set; }
    public Guid ScopeId { get; set; }
    public decimal Percentage { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsEnabled { get; set; } = true;
    public TaxComponent TaxComponent { get; set; } = null!;
    public Branch? Branch { get; set; }
}

public sealed class NotificationTemplate : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid? BranchId { get; set; }
    public required string ScopeType { get; set; }
    public Guid ScopeId { get; set; }
    public Guid LanguageId { get; set; }
    public required string Code { get; set; }
    public required string Channel { get; set; }
    public string? Subject { get; set; }
    public string? BannerImageUrl { get; set; }
    public required string Body { get; set; }
    public Salon Salon { get; set; } = null!;
    public Branch? Branch { get; set; }
    public Language Language { get; set; } = null!;
}
