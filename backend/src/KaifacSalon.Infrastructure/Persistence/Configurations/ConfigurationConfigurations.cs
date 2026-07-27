using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class SettingDefinitionConfiguration : IEntityTypeConfiguration<SettingDefinition>
{
    public void Configure(EntityTypeBuilder<SettingDefinition> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => x.Key).IsUnique();
        builder.Property(x => x.Key).HasMaxLength(160).IsRequired();
        builder.Property(x => x.DataType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.DefaultValueJson).HasColumnType("nvarchar(max)");
        builder.Property(x => x.MinimumValue).HasMaxLength(100);
        builder.Property(x => x.MaximumValue).HasMaxLength(100);
        builder.Property(x => x.AllowedValuesJson).HasColumnType("nvarchar(max)");
        builder.Property(x => x.RequiredPermissionCode).HasMaxLength(160);
    }
}

internal sealed class SalonSettingValueConfiguration : IEntityTypeConfiguration<SalonSettingValue>
{
    public void Configure(EntityTypeBuilder<SalonSettingValue> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.SalonId, x.SettingDefinitionId }).IsUnique();
        builder.Property(x => x.ValueJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.SettingDefinition)
            .WithMany()
            .HasForeignKey(x => x.SettingDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BranchSettingValueConfiguration : IEntityTypeConfiguration<BranchSettingValue>
{
    public void Configure(EntityTypeBuilder<BranchSettingValue> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.BranchId, x.SettingDefinitionId }).IsUnique();
        builder.Property(x => x.ValueJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.SettingDefinition)
            .WithMany()
            .HasForeignKey(x => x.SettingDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ModuleCatalogConfiguration : IEntityTypeConfiguration<ModuleCatalog>
{
    public void Configure(EntityTypeBuilder<ModuleCatalog> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasOne(x => x.ParentModule)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentModuleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ModuleDependencyConfiguration : IEntityTypeConfiguration<ModuleDependency>
{
    public void Configure(EntityTypeBuilder<ModuleDependency> builder)
    {
        builder.HasKey(x => new { x.ModuleId, x.DependsOnModuleId });
        builder.HasOne(x => x.Module)
            .WithMany()
            .HasForeignKey(x => x.ModuleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.DependsOnModule)
            .WithMany()
            .HasForeignKey(x => x.DependsOnModuleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SalonModuleEntitlementConfiguration : IEntityTypeConfiguration<SalonModuleEntitlement>
{
    public void Configure(EntityTypeBuilder<SalonModuleEntitlement> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.SalonId, x.ModuleId }).IsUnique();
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Module)
            .WithMany()
            .HasForeignKey(x => x.ModuleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SalonModuleSettingConfiguration : IEntityTypeConfiguration<SalonModuleSetting>
{
    public void Configure(EntityTypeBuilder<SalonModuleSetting> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.SalonId, x.ModuleId }).IsUnique();
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Module)
            .WithMany()
            .HasForeignKey(x => x.ModuleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BranchModuleOverrideConfiguration : IEntityTypeConfiguration<BranchModuleOverride>
{
    public void Configure(EntityTypeBuilder<BranchModuleOverride> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.BranchId, x.ModuleId }).IsUnique();
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Module)
            .WithMany()
            .HasForeignKey(x => x.ModuleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentMethodCatalogConfiguration : IEntityTypeConfiguration<PaymentMethodCatalog>
{
    public void Configure(EntityTypeBuilder<PaymentMethodCatalog> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.SupportedCountryCodesJson).HasColumnType("nvarchar(max)");
    }
}

internal sealed class SalonPaymentMethodConfiguration : IEntityTypeConfiguration<SalonPaymentMethod>
{
    public void Configure(EntityTypeBuilder<SalonPaymentMethod> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(x => new { x.Id, x.SalonId, x.PaymentMethodId });
        builder.HasIndex(x => new { x.SalonId, x.PaymentMethodId }).IsUnique();
        builder.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ProviderCode).HasMaxLength(80);
        builder.Property(x => x.SecretReference).HasMaxLength(250);
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.PaymentMethod)
            .WithMany()
            .HasForeignKey(x => x.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BranchPaymentMethodOverrideConfiguration : IEntityTypeConfiguration<BranchPaymentMethodOverride>
{
    public void Configure(EntityTypeBuilder<BranchPaymentMethodOverride> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.BranchId, x.PaymentMethodId }).IsUnique();
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.PaymentMethod)
            .WithMany()
            .HasForeignKey(x => x.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TaxSchemeConfiguration : IEntityTypeConfiguration<TaxScheme>
{
    public void Configure(EntityTypeBuilder<TaxScheme> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => new { x.SalonId, x.Code }).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TaxComponentConfiguration : IEntityTypeConfiguration<TaxComponent>
{
    public void Configure(EntityTypeBuilder<TaxComponent> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(x => new { x.Id, x.TaxSchemeId });
        builder.HasIndex(x => new { x.TaxSchemeId, x.Code }).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.HasOne(x => x.TaxScheme)
            .WithMany(x => x.Components)
            .HasForeignKey(x => x.TaxSchemeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TaxRateConfiguration : IEntityTypeConfiguration<TaxRate>
{
    public void Configure(EntityTypeBuilder<TaxRate> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.TaxComponentId, x.ScopeType, x.ScopeId, x.EffectiveFrom }).IsUnique();
        builder.Property(x => x.ScopeType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Percentage).HasPrecision(7, 4);
        builder.HasOne(x => x.TaxComponent)
            .WithMany(x => x.Rates)
            .HasForeignKey(x => x.TaxComponentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class NotificationTemplateConfiguration : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => new { x.ScopeType, x.ScopeId, x.Code, x.Channel, x.LanguageId }).IsUnique();
        builder.Property(x => x.ScopeType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Channel).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(250);
        builder.Property(x => x.BannerImageUrl).HasMaxLength(500);
        builder.Property(x => x.Body).HasColumnType("nvarchar(max)").IsRequired();
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Language)
            .WithMany()
            .HasForeignKey(x => x.LanguageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
