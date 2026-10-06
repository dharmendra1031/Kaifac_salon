using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class InvoicePaymentConfiguration : IEntityTypeConfiguration<InvoicePayment>
{
    public void Configure(EntityTypeBuilder<InvoicePayment> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.PaymentNumber }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.ProviderCodeSnapshot, item.ProviderReference, item.Direction })
            .IsUnique().HasFilter("[provider_transaction_id] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.ExternalReference, item.Direction })
            .IsUnique().HasFilter("[external_reference] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.Status, item.Direction });
        builder.HasIndex(item => new { item.SalonId, item.ParentPaymentId });
        builder.HasIndex(item => new { item.SalonId, item.SalesReturnId });

        builder.Property(item => item.PaymentNumber).HasMaxLength(60).IsRequired();
        builder.Property(item => item.MethodCodeSnapshot).HasMaxLength(30).IsRequired();
        builder.Property(item => item.MethodNameSnapshot).HasMaxLength(120).IsRequired();
        builder.Property(item => item.ProviderCodeSnapshot).HasMaxLength(80);
        builder.Property(item => item.Direction).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.CashTenderedAmount).HasPrecision(19, 4);
        builder.Property(item => item.CashChangeReturnedAmount).HasPrecision(19, 4);
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.ExternalReference).HasMaxLength(160);
        builder.Property(item => item.ProviderReference).HasColumnName("provider_transaction_id").HasMaxLength(160);
        builder.Property(item => item.MaskedDisplayData).HasColumnName("masked_display_value").HasMaxLength(160);
        builder.Property(item => item.IdempotencyKey).HasMaxLength(160).IsRequired();
        builder.Property(item => item.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.FailureReason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasColumnType("nvarchar(max)");

        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.Payments)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SalesReturn)
            .WithMany(item => item.Refunds)
            .HasForeignKey(item => new { item.SalesReturnId, item.SalonId, item.BranchId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ParentPayment)
            .WithMany(item => item.Refunds)
            .HasForeignKey(item => new { item.ParentPaymentId, item.SalonId, item.BranchId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SalonPaymentMethod)
            .WithMany()
            .HasForeignKey(item => new { item.SalonPaymentMethodId, item.SalonId, item.PaymentMethodId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.PaymentMethodId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PaymentMethod)
            .WithMany()
            .HasForeignKey(item => item.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_payments_direction", "[direction] IN ('PAYMENT','REFUND')");
            table.HasCheckConstraint("ck_invoice_payments_status", "[status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
            table.HasCheckConstraint(
                "ck_invoice_payments_method_code",
                "[method_code_snapshot] IN ('CASH','CARD','UPI','WAMD','KNET','VISA','MASTERCARD','APPLE_PAY','NET_BANKING','WALLET')");
            table.HasCheckConstraint("ck_invoice_payments_amount", "[amount] > 0");
            table.HasCheckConstraint("ck_invoice_payments_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint(
                "ck_invoice_payments_relationship",
                "([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL) OR " +
                "([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_invoice_payments_cash",
                "([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH' AND " +
                "[cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND " +
                "[cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR " +
                "(NOT ([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH') AND " +
                "[cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL)");
            table.HasCheckConstraint("ck_invoice_payments_cash_status", "[method_code_snapshot] <> 'CASH' OR [status] = 'SUCCEEDED'");
            table.HasCheckConstraint(
                "ck_invoice_payments_status_timestamps",
                "([status] = 'PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR " +
                "([status] = 'SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR " +
                "([status] = 'FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL) OR " +
                "([status] = 'CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL)");
        });
    }
}

internal sealed class InvoicePaymentStatusHistoryConfiguration : IEntityTypeConfiguration<InvoicePaymentStatusHistory>
{
    public void Configure(EntityTypeBuilder<InvoicePaymentStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoicePaymentId, item.ChangedAtUtc });
        builder.Property(item => item.FromStatus).HasMaxLength(20);
        builder.Property(item => item.ToStatus).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);
        builder.HasOne(item => item.InvoicePayment)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.InvoicePaymentId, item.SalonId, item.BranchId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_payment_status_history_from_status", "[from_status] IS NULL OR [from_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
            table.HasCheckConstraint("ck_invoice_payment_status_history_to_status", "[to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
        });
    }
}

internal sealed class InvoiceStatusHistoryConfiguration : IEntityTypeConfiguration<InvoiceStatusHistory>
{
    public void Configure(EntityTypeBuilder<InvoiceStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.ChangedAtUtc });
        builder.Property(item => item.EventType).HasMaxLength(20).IsRequired();
        builder.Property(item => item.FromCommercialStatus).HasMaxLength(30);
        builder.Property(item => item.ToCommercialStatus).HasMaxLength(30);
        builder.Property(item => item.FromSettlementStatus).HasMaxLength(30);
        builder.Property(item => item.ToSettlementStatus).HasMaxLength(30);
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);
        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_status_history_event_type", "[event_type] IN ('COMMERCIAL','SETTLEMENT')");
            table.HasCheckConstraint(
                "ck_invoice_status_history_dimension",
                "([event_type] = 'COMMERCIAL' AND [to_commercial_status] IS NOT NULL AND [from_settlement_status] IS NULL AND [to_settlement_status] IS NULL) OR " +
                "([event_type] = 'SETTLEMENT' AND [to_settlement_status] IS NOT NULL AND [from_commercial_status] IS NULL AND [to_commercial_status] IS NULL)");
            table.HasCheckConstraint(
                "ck_invoice_status_history_commercial_status",
                "([from_commercial_status] IS NULL OR [from_commercial_status] IN ('DRAFT','POSTED','VOIDED')) AND " +
                "([to_commercial_status] IS NULL OR [to_commercial_status] IN ('DRAFT','POSTED','VOIDED'))");
            table.HasCheckConstraint(
                "ck_invoice_status_history_settlement_status",
                "([from_settlement_status] IS NULL OR [from_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')) AND " +
                "([to_settlement_status] IS NULL OR [to_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED'))");
        });
    }
}
