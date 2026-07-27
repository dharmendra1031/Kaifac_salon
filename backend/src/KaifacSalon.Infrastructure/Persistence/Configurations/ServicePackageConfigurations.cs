using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class ServicePackageConfiguration
    : IEntityTypeConfiguration<ServicePackage>
{
    public void Configure(EntityTypeBuilder<ServicePackage> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.Code })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.DisplayOrder, item.NameEnglish });

        builder.Property(item => item.Code).HasMaxLength(50).IsRequired();
        builder.Property(item => item.NameEnglish).HasMaxLength(160).IsRequired();
        builder.Property(item => item.NameArabic).HasMaxLength(160).IsRequired();
        builder.Property(item => item.BannerImageUrl).HasMaxLength(500);
        builder.Property(item => item.DescriptionEnglish).HasMaxLength(1000);
        builder.Property(item => item.DescriptionArabic).HasMaxLength(1000);
        builder.Property(item => item.Price).HasPrecision(19, 4).IsRequired();

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_service_packages_price", "[price] >= 0");
            table.HasCheckConstraint(
                "ck_service_packages_validity_days",
                "[validity_days] BETWEEN 1 AND 3650");
            table.HasCheckConstraint(
                "ck_service_packages_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class ServicePackageItemConfiguration
    : IEntityTypeConfiguration<ServicePackageItem>
{
    public void Configure(EntityTypeBuilder<ServicePackageItem> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.ServicePackageId });
        builder.HasAlternateKey(item => new
        {
            item.Id,
            item.SalonId,
            item.ServicePackageId,
            item.ServiceId
        });
        builder.HasIndex(item => new
            {
                item.SalonId,
                item.ServicePackageId,
                item.ServiceId
            })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.ServicePackageId,
            item.DisplayOrder
        });

        builder.HasOne(item => item.Package)
            .WithMany(item => item.Items)
            .HasForeignKey(item => new { item.ServicePackageId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Service)
            .WithMany(item => item.PackageItems)
            .HasForeignKey(item => new { item.ServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_service_package_items_quantity",
                "[allowed_quantity] BETWEEN 1 AND 999");
            table.HasCheckConstraint(
                "ck_service_package_items_validity_override",
                "[validity_days_override] IS NULL OR [validity_days_override] BETWEEN 1 AND 3650");
            table.HasCheckConstraint(
                "ck_service_package_items_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class BranchServicePackageConfiguration
    : IEntityTypeConfiguration<BranchServicePackage>
{
    public void Configure(EntityTypeBuilder<BranchServicePackage> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new
            {
                item.SalonId,
                item.BranchId,
                item.ServicePackageId
            })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.Property(item => item.OverridePrice).HasPrecision(19, 4);

        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Package)
            .WithMany(item => item.BranchAvailability)
            .HasForeignKey(item => new { item.ServicePackageId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_branch_service_packages_price",
                "[override_price] IS NULL OR [override_price] >= 0");
            table.HasCheckConstraint(
                "ck_branch_service_packages_dates",
                "[available_to] IS NULL OR [available_from] IS NULL OR [available_to] >= [available_from]");
        });
    }
}

internal sealed class BranchServicePriceOverrideConfiguration
    : IEntityTypeConfiguration<BranchServicePriceOverride>
{
    public void Configure(EntityTypeBuilder<BranchServicePriceOverride> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new
            {
                item.SalonId,
                item.BranchId,
                item.ServiceId,
                item.EffectiveFrom
            })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.ServiceId,
            item.EffectiveTo
        });
        builder.Property(item => item.Price).HasPrecision(19, 4).IsRequired();

        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Service)
            .WithMany(item => item.BranchPriceOverrides)
            .HasForeignKey(item => new { item.ServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_branch_service_price_overrides_price",
                "[price] >= 0");
            table.HasCheckConstraint(
                "ck_branch_service_price_overrides_dates",
                "[effective_to] IS NULL OR [effective_to] >= [effective_from]");
        });
    }
}
