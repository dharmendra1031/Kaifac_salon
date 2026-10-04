using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class ServiceCategoryConfiguration
    : IEntityTypeConfiguration<ServiceCategory>
{
    public void Configure(EntityTypeBuilder<ServiceCategory> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new { item.SalonId, item.Code })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");

        builder.HasIndex(item => new { item.SalonId, item.NameEnglish })
     .IsUnique()
     .HasFilter("[deleted_at_utc] IS NULL");

        builder.HasIndex(item => new { item.SalonId, item.NameArabic })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.DisplayOrder, item.NameEnglish });
        builder.Property(item => item.Code).HasMaxLength(50).IsRequired();
        builder.Property(item => item.NameEnglish).HasMaxLength(160).IsRequired();
        builder.Property(item => item.NameArabic).HasMaxLength(160).IsRequired();
        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
            table.HasCheckConstraint(
                "ck_service_categories_display_order",
                "[display_order] BETWEEN 0 AND 9999"));
    }
}

internal sealed class SalonServiceConfiguration
    : IEntityTypeConfiguration<SalonService>
{
    public void Configure(EntityTypeBuilder<SalonService> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.Code })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.ServiceCategoryId,
            item.DisplayOrder,
            item.NameEnglish
        });
        builder.Property(item => item.Code).HasMaxLength(50).IsRequired();
        builder.Property(item => item.NameEnglish).HasMaxLength(160).IsRequired();
        builder.Property(item => item.NameArabic).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ImageUrl).HasMaxLength(500);
        builder.Property(item => item.DescriptionEnglish).HasMaxLength(1000);
        builder.Property(item => item.DescriptionArabic).HasMaxLength(1000);
        builder.Property(item => item.Price).HasPrecision(19, 4).IsRequired();
        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Category)
            .WithMany(item => item.Services)
            .HasForeignKey(item => new { item.ServiceCategoryId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_services_duration_minutes",
                "[duration_minutes] BETWEEN 5 AND 720");
            table.HasCheckConstraint(
                "ck_services_price",
                "[price] >= 0");
            table.HasCheckConstraint(
                "ck_services_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class BranchServiceAvailabilityConfiguration
    : IEntityTypeConfiguration<BranchServiceAvailability>
{
    public void Configure(EntityTypeBuilder<BranchServiceAvailability> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.ServiceId })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");

        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Service)
            .WithMany(item => item.BranchAvailability)
            .HasForeignKey(item => new { item.ServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
