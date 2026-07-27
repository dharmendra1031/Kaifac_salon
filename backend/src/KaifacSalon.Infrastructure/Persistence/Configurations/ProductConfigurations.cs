using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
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
        builder.Property(item => item.PrimaryImageUrl).HasMaxLength(500);
        builder.Property(item => item.GalleryImageUrlsJson).HasMaxLength(4000);
        builder.Property(item => item.DescriptionEnglish).HasMaxLength(1000);
        builder.Property(item => item.DescriptionArabic).HasMaxLength(1000);
        builder.Property(item => item.Brand).HasMaxLength(120);
        builder.Property(item => item.UnitOfMeasure).HasMaxLength(30).IsRequired();
        builder.Property(item => item.CostPrice).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.RetailPrice).HasPrecision(19, 4).IsRequired();
        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_products_cost_price", "[cost_price] >= 0");
            table.HasCheckConstraint("ck_products_retail_price", "[retail_price] >= 0");
            table.HasCheckConstraint("ck_products_display_order", "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class ProductBarcodeConfiguration : IEntityTypeConfiguration<ProductBarcode>
{
    public void Configure(EntityTypeBuilder<ProductBarcode> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new { item.SalonId, item.Barcode })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.ProductId, item.IsActive, item.IsPrimary });
        builder.Property(item => item.Barcode).HasMaxLength(80).IsRequired();
        builder.Property(item => item.BarcodeType).HasMaxLength(30).IsRequired();
        builder.HasOne(item => item.Product)
            .WithMany(item => item.Barcodes)
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BranchProductSettingConfiguration
    : IEntityTypeConfiguration<BranchProductSetting>
{
    public void Configure(EntityTypeBuilder<BranchProductSetting> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.ProductId })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.Property(item => item.OverridePrice).HasPrecision(19, 4);
        builder.Property(item => item.ReorderLevel).HasPrecision(19, 4).IsRequired();
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product)
            .WithMany(item => item.BranchSettings)
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_branch_product_override_price",
                "[override_price] IS NULL OR [override_price] >= 0");
            table.HasCheckConstraint(
                "ck_branch_product_reorder_level",
                "[reorder_level] >= 0");
        });
    }
}

internal sealed class BranchStockBalanceConfiguration
    : IEntityTypeConfiguration<BranchStockBalance>
{
    public void Configure(EntityTypeBuilder<BranchStockBalance> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.ProductId }).IsUnique();
        builder.Property(item => item.QuantityOnHand).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.QuantityReserved).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.AverageUnitCost)
            .HasColumnName("average_cost")
            .HasPrecision(19, 4)
            .IsRequired();
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product)
            .WithMany(item => item.StockBalances)
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_branch_stock_on_hand", "[quantity_on_hand] >= 0");
            table.HasCheckConstraint("ck_branch_stock_reserved", "[quantity_reserved] >= 0");
            table.HasCheckConstraint("ck_branch_stock_average_cost", "[average_cost] >= 0");
            table.HasCheckConstraint(
                "ck_branch_stock_reserved_not_exceed_on_hand",
                "[quantity_reserved] <= [quantity_on_hand]");
        });
    }
}
