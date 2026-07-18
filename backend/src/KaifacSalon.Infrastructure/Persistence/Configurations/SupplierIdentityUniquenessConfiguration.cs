using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class SupplierIdentityUniquenessConfiguration
    : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.HasIndex(item => new { item.SalonId, item.MobileNormalized })
            .IsUnique()
            .HasFilter("[mobile_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.EmailNormalized })
            .IsUnique()
            .HasFilter("[email_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.TaxRegistrationNumber })
            .IsUnique()
            .HasFilter("[tax_registration_number] IS NOT NULL AND [deleted_at_utc] IS NULL");
    }
}
