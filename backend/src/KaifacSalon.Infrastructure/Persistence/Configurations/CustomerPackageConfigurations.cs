using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;


internal sealed class CustomerPackageConfiguration : IEntityTypeConfiguration<CustomerPackage>
{
    public void Configure(EntityTypeBuilder<CustomerPackage> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.CustomerId });
        builder.HasIndex(item => new { item.SalonId, item.PurchaseInvoiceLineId }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.Status, item.ExpiryDate });
        builder.HasIndex(item => new { item.SalonId, item.ServicePackageId, item.PurchaseDate });

        builder.Property(item => item.PackageCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.PackageNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.PackageNameArabicSnapshot).HasMaxLength(160).IsRequired();
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.PurchasePriceSnapshot));
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.CancellationReason).HasMaxLength(1000);

        builder.HasOne(item => item.Customer)
            .WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ServicePackage)
            .WithMany()
            .HasForeignKey(item => new { item.ServicePackageId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PurchaseBranch)
            .WithMany()
            .HasForeignKey(item => new { item.PurchaseBranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PurchaseInvoice)
            .WithMany()
            .HasForeignKey(item => new { item.PurchaseInvoiceId, item.SalonId, item.PurchaseBranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PurchaseInvoiceLine)
            .WithMany()
            .HasForeignKey(item => new { item.PurchaseInvoiceLineId, item.SalonId, item.PurchaseInvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_customer_packages_status",
                "[status] IN ('ACTIVE','CONSUMED','EXPIRED','CANCELLED')");
            table.HasCheckConstraint(
                "ck_customer_packages_price",
                "[purchase_price_snapshot] >= 0");
            table.HasCheckConstraint(
                "ck_customer_packages_validity",
                "[validity_days_snapshot] BETWEEN 1 AND 3650");
            table.HasCheckConstraint(
                "ck_customer_packages_dates",
                "[purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND " +
                "DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]");
            table.HasCheckConstraint(
                "ck_customer_packages_cancellation",
                "([status] = 'CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0) OR " +
                "([status] <> 'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL)");
        });
    }
}

internal sealed class CustomerPackageBalanceConfiguration : IEntityTypeConfiguration<CustomerPackageBalance>
{
    public void Configure(EntityTypeBuilder<CustomerPackageBalance> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new
        {
            item.Id,
            item.SalonId,
            item.CustomerPackageId,
            item.ServiceId
        });
        builder.HasIndex(item => new { item.SalonId, item.CustomerPackageId, item.ServicePackageItemId }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.CustomerPackageId, item.ServiceId }).IsUnique();
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.AllowedQuantitySnapshot));
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.ConsumedQuantity));
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.ExpiredQuantity));
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.CancelledQuantity));
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.RemainingQuantity));

        builder.HasOne(item => item.CustomerPackage)
            .WithMany(item => item.Balances)
            .HasForeignKey(item => new { item.CustomerPackageId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ServicePackageItem)
            .WithMany()
            .HasForeignKey(item => new { item.ServicePackageItemId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Service)
            .WithMany()
            .HasForeignKey(item => new { item.ServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_customer_package_balances_non_negative",
                "[allowed_quantity_snapshot] >= 0 AND [consumed_quantity] >= 0 AND [expired_quantity] >= 0 AND " +
                "[cancelled_quantity] >= 0 AND [remaining_quantity] >= 0");
            table.HasCheckConstraint(
                "ck_customer_package_balances_equation",
                "[allowed_quantity_snapshot] = [consumed_quantity] + [expired_quantity] + [cancelled_quantity] + [remaining_quantity]");
        });
    }
}

internal sealed class CustomerPackageUsageTransactionConfiguration
    : IEntityTypeConfiguration<CustomerPackageUsageTransaction>
{
    public void Configure(EntityTypeBuilder<CustomerPackageUsageTransaction> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.ReversesTransactionId })
            .IsUnique()
            .HasFilter("[reverses_transaction_id] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.CustomerPackageId, item.OccurredAtUtc });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.InvoiceLineId });
        builder.Property(item => item.TransactionType).HasMaxLength(30).IsRequired();
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.QuantityDelta));
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.BalanceBefore));
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.BalanceAfter));
        builder.Property(item => item.IdempotencyKey).HasMaxLength(160).IsRequired();
        builder.Property(item => item.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);

        builder.HasOne(item => item.CustomerPackage)
            .WithMany(item => item.UsageTransactions)
            .HasForeignKey(item => new { item.CustomerPackageId, item.SalonId, item.CustomerId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.CustomerId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.CustomerPackageBalance)
            .WithMany(item => item.UsageTransactions)
            .HasForeignKey(item => new
            {
                item.CustomerPackageBalanceId,
                item.SalonId,
                item.CustomerPackageId,
                item.ServiceId
            })
            .HasPrincipalKey(item => new
            {
                item.Id,
                item.SalonId,
                item.CustomerPackageId,
                item.ServiceId
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Customer)
            .WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Service)
            .WithMany()
            .HasForeignKey(item => new { item.ServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Invoice)
            .WithMany()
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InvoiceLine)
            .WithMany()
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SalesReturn)
            .WithMany()
            .HasForeignKey(item => new { item.SalesReturnId, item.SalonId, item.BranchId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ReversesTransaction)
            .WithMany(item => item.ReversalTransactions)
            .HasForeignKey(item => new { item.ReversesTransactionId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_customer_package_usage_type",
                "[transaction_type] IN ('OPENING','CONSUME','REVERSAL','EXPIRE','CANCEL')");
            table.HasCheckConstraint(
                "ck_customer_package_usage_balance",
                "[balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [quantity_delta]");
            table.HasCheckConstraint(
                "ck_customer_package_usage_delta",
                "([transaction_type] = 'OPENING' AND [quantity_delta] > 0) OR " +
                "([transaction_type] IN ('CONSUME','EXPIRE','CANCEL') AND [quantity_delta] < 0) OR " +
                "([transaction_type] = 'REVERSAL' AND [quantity_delta] <> 0)");
            table.HasCheckConstraint(
                "ck_customer_package_usage_reversal",
                "([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR " +
                "([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)");
            table.HasCheckConstraint(
                "ck_customer_package_usage_return_reference",
                "[sales_return_id] IS NULL OR [transaction_type] = 'REVERSAL'");
        });
    }
}
