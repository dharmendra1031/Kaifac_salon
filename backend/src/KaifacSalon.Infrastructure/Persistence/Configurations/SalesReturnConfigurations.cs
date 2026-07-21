using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class SalesReturnConfiguration : IEntityTypeConfiguration<SalesReturn>
{
    public void Configure(EntityTypeBuilder<SalesReturn> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.ReturnNumber }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey }).IsUnique().HasFilter("[idempotency_key] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.LocalBusinessDate, item.Status });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.Status });

        builder.Property(item => item.ReturnNumber).HasMaxLength(60).IsRequired();
        builder.Property(item => item.CountryCodeSnapshot).HasMaxLength(2).IsRequired();
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(20).IsRequired();
        builder.Property(item => item.GrossAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.AdjustmentAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.TaxAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.ReturnTotalAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(item => item.IdempotencyKey).HasMaxLength(160);
        builder.Property(item => item.RequestHash).HasMaxLength(64);
        builder.Property(item => item.VoidReason).HasMaxLength(1000);

        builder.HasOne(item => item.Invoice).WithMany(item => item.SalesReturns)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_sales_returns_status", "[status] IN ('DRAFT','POSTED','VOIDED')");
            table.HasCheckConstraint("ck_sales_returns_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint("ck_sales_returns_amounts", "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]");
            table.HasCheckConstraint("ck_sales_returns_idempotency", "([idempotency_key] IS NULL AND [request_hash] IS NULL) OR ([idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL)");
            table.HasCheckConstraint("ck_sales_returns_posted_state", "[status] <> 'POSTED' OR [posted_at_utc] IS NOT NULL");
            table.HasCheckConstraint("ck_sales_returns_void_state", "([status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND [posted_at_utc] IS NULL) OR ([status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)");
        });
    }
}

internal sealed class SalesReturnLineConfiguration : IEntityTypeConfiguration<SalesReturnLine>
{
    public void Configure(EntityTypeBuilder<SalesReturnLine> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.SalonId, item.SalesReturnId, item.InvoiceLineId }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.InvoiceLineId });
        builder.Property(item => item.ReturnedQuantity).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.GrossAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.AdjustmentAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.TaxAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.ReturnTotalAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.RestockQuantity).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.Disposition).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000).IsRequired();

        builder.HasOne(item => item.SalesReturn).WithMany(item => item.Lines)
            .HasForeignKey(item => new { item.SalesReturnId, item.SalonId, item.BranchId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InvoiceLine).WithMany(item => item.SalesReturnLines)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId }).OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_sales_return_lines_quantity", "[returned_quantity] > 0 AND [restock_quantity] BETWEEN 0 AND [returned_quantity]");
            table.HasCheckConstraint("ck_sales_return_lines_amounts", "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]");
            table.HasCheckConstraint("ck_sales_return_lines_disposition", "[disposition] IN ('RESTOCK','DAMAGED','NO_STOCK_EFFECT')");
            table.HasCheckConstraint("ck_sales_return_lines_restock", "[disposition] = 'RESTOCK' OR [restock_quantity] = 0");
            table.HasCheckConstraint("ck_sales_return_lines_display_order", "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class SalesReturnStatusHistoryConfiguration : IEntityTypeConfiguration<SalesReturnStatusHistory>
{
    public void Configure(EntityTypeBuilder<SalesReturnStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.SalesReturnId, item.ChangedAtUtc });
        builder.Property(item => item.FromStatus).HasMaxLength(20);
        builder.Property(item => item.ToStatus).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);
        builder.HasOne(item => item.SalesReturn).WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.SalesReturnId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId }).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_sales_return_status_history_from_status", "[from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')");
            table.HasCheckConstraint("ck_sales_return_status_history_to_status", "[to_status] IN ('DRAFT','POSTED','VOIDED')");
        });
    }
}
