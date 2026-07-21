using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class PosSalonPaymentMethodCompositeKeyConfiguration : IEntityTypeConfiguration<SalonPaymentMethod>
{
    public void Configure(EntityTypeBuilder<SalonPaymentMethod> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.PaymentMethodId });
}

internal sealed class PosSalonServiceCompositeKeyConfiguration : IEntityTypeConfiguration<SalonService>
{
    public void Configure(EntityTypeBuilder<SalonService> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
}

internal sealed class PosServicePackageItemCompositeKeyConfiguration : IEntityTypeConfiguration<ServicePackageItem>
{
    public void Configure(EntityTypeBuilder<ServicePackageItem> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
}

internal sealed class PosAppointmentCompositeKeyConfiguration : IEntityTypeConfiguration<SalonAppointment>
{
    public void Configure(EntityTypeBuilder<SalonAppointment> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId });
}

internal sealed class PosTaxSchemeCompositeKeyConfiguration : IEntityTypeConfiguration<TaxScheme>
{
    public void Configure(EntityTypeBuilder<TaxScheme> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
}

internal sealed class PosTaxComponentCompositeKeyConfiguration : IEntityTypeConfiguration<TaxComponent>
{
    public void Configure(EntityTypeBuilder<TaxComponent> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.TaxSchemeId });
}

internal static class PosConfigurationHelpers
{
    public static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();

    public static void ConfigureOptionalMoney(PropertyBuilder<decimal?> property) =>
        property.HasPrecision(19, 4);

    public static void ConfigureQuantity(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();

    public static void ConfigureOptionalQuantity(PropertyBuilder<decimal?> property) =>
        property.HasPrecision(19, 4);
}
