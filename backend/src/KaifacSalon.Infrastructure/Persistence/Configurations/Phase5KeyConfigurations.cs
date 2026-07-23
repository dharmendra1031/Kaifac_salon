using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class SalonAppointmentPhase5KeyConfiguration
    : IEntityTypeConfiguration<SalonAppointment>
{
    public void Configure(EntityTypeBuilder<SalonAppointment> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId });
}

internal sealed class TaxSchemePhase5KeyConfiguration
    : IEntityTypeConfiguration<TaxScheme>
{
    public void Configure(EntityTypeBuilder<TaxScheme> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
}

internal sealed class TaxComponentPhase5KeyConfiguration
    : IEntityTypeConfiguration<TaxComponent>
{
    public void Configure(EntityTypeBuilder<TaxComponent> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.TaxSchemeId });
}

internal sealed class ServicePackageItemPhase5KeyConfiguration
    : IEntityTypeConfiguration<ServicePackageItem>
{
    public void Configure(EntityTypeBuilder<ServicePackageItem> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
}
