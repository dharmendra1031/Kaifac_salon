using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class InvoicePaymentConfiguration : IEntityTypeConfiguration<InvoicePayment>
{
    public void Configure(EntityTypeBuilder<InvoicePayment> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.PaymentNumber }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey }).IsUnique();
        builder.HasIndex(item => new { item.PaymentMethodId, item.ProviderTransactionId })
            .IsUnique()
            .HasFilter("[provider_transaction_id] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.Status });
        builder.HasIndex(item => new { item.SalonId, item.SalesReturnId });
        builder.HasIndex(item => new { item.SalonId, item.ParentPaymentId });

        builder.Property(item => item.PaymentNumber).HasMaxLength(60).IsRequired();
        builder.Property(item => item.MethodCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.MethodNameSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.ProviderCodeSnapshot).HasMaxLength(80);
        builder.Property(item => item.Direction).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(20).IsRequired();
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.Amount));
        PosConfigurationHelpers.ConfigureOptionalMoney(builder.Property(item => item.CashTenderedAmount));
        PosConfigurationHelpers.ConfigureOptionalMoney(builder.Property(item => item.CashChangeReturnedAmount));
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.ExternalReference).HasMaxLength(160);
        builder.Property(item => item.ProviderTransactionId).HasMaxLength(160);
        builder.Property(item => item.MaskedDisplayData).HasMaxLength(160);
        builder.Property(item => item.IdempotencyKey).HasMaxLength(160).IsRequired();
        builder.Property(item => item.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.FailureReason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.Payments)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SalesReturn)
            .WithMany(item => item.RefundPayments)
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
            .HasForeignKey(item => new
            {
                item.SalonPaymentMethodId,
                item.SalonId,
                item.PaymentMethodId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.PaymentMethodId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PaymentMethod)
            .WithMany()
            .HasForeignKey(item => item.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_payments_direction",
                "[direction] IN ('PAYMENT','REFUND')");
            table.HasCheckConstraint(
                "ck_invoice_payments_status",
                "[status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
            table.HasCheckConstraint(
                "ck_invoice_payments_amount",
                "[amount] > 0");
            table.HasCheckConstraint(
                "ck_invoice_payments_currency_digits",
                "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint(
                "ck_invoice_payments_relationship",
                "([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL) OR " +
                "([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_invoice_payments_refund_source",
                "[direction] <> 'REFUND' OR [sales_return_id] IS NOT NULL OR ([reason] IS NOT NULL AND [reason] = 'INVOICE_VOID')");
            table.HasCheckConstraint(
                "ck_invoice_payments_cash",
                "([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH' AND " +
                "[cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND " +
                "[cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR " +
                "(NOT ([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH') AND " +
                "[cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL)");
            table.HasCheckConstraint(
                "ck_invoice_payments_cash_terminal",
                "[method_code_snapshot] <> 'CASH' OR [status] = 'SUCCEEDED'");
            table.HasCheckConstraint(
                "ck_invoice_payments_method_code",
                "[method_code_snapshot] IN ('CASH','CARD','UPI','WAMD')");
            table.HasCheckConstraint(
                "ck_invoice_payments_processed",
                "[status] = 'PENDING' OR [processed_at_utc] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_invoice_payments_failure_reason",
                "[status] <> 'FAILED' OR ([failure_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([failure_reason]))) > 0)");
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
        builder.Property(item => item.ProviderReference).HasMaxLength(160);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.InvoicePayment)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new
            {
                item.InvoicePaymentId,
                item.SalonId,
                item.BranchId,
                item.InvoiceId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_payment_status_history_from",
                "[from_status] IS NULL OR [from_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
            table.HasCheckConstraint(
                "ck_invoice_payment_status_history_to",
                "[to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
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
        builder.Property(item => item.PreviousCommercialStatus).HasMaxLength(30);
        builder.Property(item => item.NewCommercialStatus).HasMaxLength(30);
        builder.Property(item => item.PreviousSettlementStatus).HasMaxLength(30);
        builder.Property(item => item.NewSettlementStatus).HasMaxLength(30);
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_status_history_event_type",
                "[event_type] IN ('COMMERCIAL','SETTLEMENT')");
            table.HasCheckConstraint(
                "ck_invoice_status_history_commercial",
                "([event_type] = 'COMMERCIAL' AND [new_commercial_status] IS NOT NULL AND [new_settlement_status] IS NULL AND [previous_settlement_status] IS NULL) OR " +
                "([event_type] = 'SETTLEMENT' AND [new_settlement_status] IS NOT NULL AND [new_commercial_status] IS NULL AND [previous_commercial_status] IS NULL)");
        });
    }
}

internal sealed class SalesReturnConfiguration : IEntityTypeConfiguration<SalesReturn>
{
    public void Configure(EntityTypeBuilder<SalesReturn> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.ReturnNumber })
            .IsUnique()
            .HasFilter("[return_number] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.Status });
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.LocalBusinessDate, item.Status });

        builder.Property(item => item.ReturnNumber).HasMaxLength(60);
        builder.Property(item => item.CountryCodeSnapshot).HasMaxLength(2).IsRequired();
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(item => item.IdempotencyKey).HasMaxLength(160).IsRequired();
        builder.Property(item => item.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(item => item.VoidReason).HasMaxLength(1000);
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.GrossAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.AdjustmentAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.TaxAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.ReturnTotalAmount));

        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.SalesReturns)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_sales_returns_status",
                "[status] IN ('DRAFT','POSTED','VOIDED')");
            table.HasCheckConstraint(
                "ck_sales_returns_currency_digits",
                "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint(
                "ck_sales_returns_amounts",
                "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND " +
                "[adjustment_amount] <= [gross_amount]");
            table.HasCheckConstraint(
                "ck_sales_returns_posted",
                "[status] <> 'POSTED' OR ([return_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [voided_at_utc] IS NULL)");
            table.HasCheckConstraint(
                "ck_sales_returns_voided",
                "[status] <> 'VOIDED' OR ([return_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NOT NULL AND " +
                "[void_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([void_reason]))) > 0)");
        });
    }
}

internal sealed class SalesReturnLineConfiguration : IEntityTypeConfiguration<SalesReturnLine>
{
    public void Configure(EntityTypeBuilder<SalesReturnLine> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.SalesReturnId });
        builder.HasIndex(item => new { item.SalonId, item.SalesReturnId, item.InvoiceLineId }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceLineId });
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.ReturnedQuantity));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.GrossAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.LineAdjustmentAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.InvoiceAdjustmentAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.TaxAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.ReturnTotalAmount));
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.RestockQuantity));
        builder.Property(item => item.Disposition).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);

        builder.HasOne(item => item.SalesReturn)
            .WithMany(item => item.Lines)
            .HasForeignKey(item => new { item.SalesReturnId, item.SalonId, item.BranchId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InvoiceLine)
            .WithMany(item => item.ReturnLines)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_sales_return_lines_quantities",
                "[returned_quantity] > 0 AND [restock_quantity] >= 0 AND [restock_quantity] <= [returned_quantity]");
            table.HasCheckConstraint(
                "ck_sales_return_lines_amounts",
                "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND " +
                "[tax_amount] >= 0 AND [return_total_amount] >= 0");
            table.HasCheckConstraint(
                "ck_sales_return_lines_disposition",
                "[disposition] IN ('RESTOCK','DAMAGED','NO_STOCK_EFFECT')");
            table.HasCheckConstraint(
                "ck_sales_return_lines_restock",
                "[disposition] = 'RESTOCK' OR [restock_quantity] = 0");
            table.HasCheckConstraint(
                "ck_sales_return_lines_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class SalesReturnStatusHistoryConfiguration : IEntityTypeConfiguration<SalesReturnStatusHistory>
{
    public void Configure(EntityTypeBuilder<SalesReturnStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.SalesReturnId, item.ChangedAtUtc });
        builder.Property(item => item.FromStatus).HasMaxLength(30);
        builder.Property(item => item.ToStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.SalesReturn)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.SalesReturnId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_sales_return_status_history_from",
                "[from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')");
            table.HasCheckConstraint(
                "ck_sales_return_status_history_to",
                "[to_status] IN ('DRAFT','POSTED','VOIDED')");
        });
    }
}
