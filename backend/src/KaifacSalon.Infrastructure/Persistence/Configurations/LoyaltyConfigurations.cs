using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class LoyaltyAccountConfiguration
    : IEntityTypeConfiguration<LoyaltyAccount>
{
    public void Configure(EntityTypeBuilder<LoyaltyAccount> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.CustomerId });

        builder.HasIndex(item => new { item.SalonId, item.CustomerId })
            .IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.LastTransactionAtUtc });

        builder.HasOne(item => item.Customer)
            .WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
            table.HasCheckConstraint(
                "ck_loyalty_accounts_current_points",
                "[current_points] >= 0"));
    }
}

internal sealed class LoyaltyTransactionConfiguration
    : IEntityTypeConfiguration<LoyaltyTransaction>
{
    public void Configure(EntityTypeBuilder<LoyaltyTransaction> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.LoyaltyAccountId, item.CustomerId });

        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey })
            .IsUnique();
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.CustomerId,
            item.OccurredAtUtc
        });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.OccurredAtUtc
        });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.TransactionType,
            item.OccurredAtUtc
        });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.ReversesTransactionId
        })
            .IsUnique()
            .HasFilter("[reverses_transaction_id] IS NOT NULL");

        builder.Property(item => item.TransactionType)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(item => item.SourceType)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(item => item.ReferenceType).HasMaxLength(80);
        builder.Property(item => item.ReferenceId).HasMaxLength(160);
        builder.Property(item => item.Reason).HasMaxLength(500).IsRequired();
        builder.Property(item => item.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.Property(item => item.RequestHash).HasMaxLength(64).IsRequired();

        builder.HasOne(item => item.LoyaltyAccount)
            .WithMany(item => item.Transactions)
            .HasForeignKey(item => new { item.LoyaltyAccountId, item.SalonId, item.CustomerId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.CustomerId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Customer)
            .WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ReversesTransaction)
            .WithMany(item => item.ReversalTransactions)
            .HasForeignKey(item => new
            {
                item.ReversesTransactionId,
                item.SalonId,
                item.LoyaltyAccountId,
                item.CustomerId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.LoyaltyAccountId, item.CustomerId })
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
            .HasForeignKey(item => new
            {
                item.SalesReturnId,
                item.SalonId,
                item.BranchId,
                item.InvoiceId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_loyalty_transactions_points_range",
                "[points_delta] BETWEEN -1000000000 AND 1000000000 AND [points_delta] <> 0");
            table.HasCheckConstraint(
                "ck_loyalty_transactions_balance",
                "[balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [points_delta]");
            table.HasCheckConstraint(
                "ck_loyalty_transactions_type_delta",
                "([transaction_type] = 'EARN' AND [points_delta] > 0) OR " +
                "([transaction_type] IN ('REDEEM', 'EXPIRE') AND [points_delta] < 0) OR " +
                "([transaction_type] IN ('ADJUSTMENT', 'REVERSAL') AND [points_delta] <> 0)");
            table.HasCheckConstraint(
                "ck_loyalty_transactions_source",
                "[source_type] IN ('MANUAL', 'POS', 'SYSTEM', 'MIGRATION')");
            table.HasCheckConstraint(
                "ck_loyalty_transactions_reversal",
                "([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR " +
                "([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)");
            table.HasCheckConstraint(
                "ck_loyalty_transactions_typed_source",
                "[source_type] <> 'POS' OR [invoice_id] IS NOT NULL OR [sales_return_id] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_loyalty_transactions_typed_reference",
                "([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND " +
                "([sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [source_type] = 'POS' AND [transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL))");
        });
    }
}
