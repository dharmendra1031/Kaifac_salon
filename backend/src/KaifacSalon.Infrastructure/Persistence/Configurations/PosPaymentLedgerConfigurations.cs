using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class InvoicePaymentConfiguration : IEntityTypeConfiguration<InvoicePayment>
{
    public void Configure(EntityTypeBuilder<InvoicePayment> b)
    {
        b.ConfigureAuditableEntity();
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.BranchId, x.InvoiceId });
        b.HasIndex(x => new { x.SalonId, x.PaymentNumber }).IsUnique().HasFilter("[payment_number] IS NOT NULL");
        b.HasIndex(x => new { x.SalonId, x.IdempotencyKey }).IsUnique();
        b.HasIndex(x => new { x.SalonId, x.ProviderCodeSnapshot, x.ProviderReference }).IsUnique().HasFilter("[provider_reference] IS NOT NULL");
        b.HasIndex(x => new { x.SalonId, x.InvoiceId, x.Status });
        PosMap.Strings(b, (x => x.PaymentNumber, 60), (x => x.MethodCodeSnapshot, 30),
            (x => x.MethodNameSnapshot, 100), (x => x.ProviderCodeSnapshot, 80),
            (x => x.Direction, 20), (x => x.RefundSourceType, 30), (x => x.Status, 20), (x => x.CurrencyCodeSnapshot, 3),
            (x => x.ExternalReference, 200), (x => x.ProviderReference, 200),
            (x => x.MaskedDisplayData, 200), (x => x.IdempotencyKey, 100),
            (x => x.RequestHash, 64), (x => x.Reason, 1000), (x => x.FailureReason, 1000),
            (x => x.MetadataJson, 4000));
        PosMap.Money(b, x => x.Amount); PosMap.OptionalMoney(b, x => x.CashTenderedAmount, x => x.CashChangeReturnedAmount);
        b.HasOne(x => x.Invoice).WithMany(x => x.Payments)
            .HasForeignKey(x => new { x.InvoiceId, x.SalonId, x.BranchId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.SalesReturn).WithMany(x => x.Refunds)
            .HasForeignKey(x => new { x.SalesReturnId, x.SalonId, x.BranchId, x.InvoiceId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId, x.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ParentPayment).WithMany(x => x.Refunds)
            .HasForeignKey(x => new { x.ParentPaymentId, x.SalonId, x.BranchId, x.InvoiceId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId, x.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.SalonPaymentMethod).WithMany()
            .HasForeignKey(x => new { x.SalonPaymentMethodId, x.SalonId, x.PaymentMethodId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.PaymentMethodId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PaymentMethod).WithMany().HasForeignKey(x => x.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_invoice_payments_direction", "[direction] IN ('PAYMENT','REFUND')");
            t.HasCheckConstraint("ck_invoice_payments_status", "[status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
            t.HasCheckConstraint("ck_invoice_payments_amount", "[amount] > 0");
            t.HasCheckConstraint("ck_invoice_payments_source", "([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL AND [refund_source_type] IS NULL) OR ([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL AND [refund_source_type] IS NOT NULL AND (([refund_source_type] = 'SALES_RETURN' AND [sales_return_id] IS NOT NULL) OR ([refund_source_type] = 'INVOICE_VOID' AND [sales_return_id] IS NULL)))");
            t.HasCheckConstraint("ck_invoice_payments_cash", "([method_code_snapshot] = 'CASH' AND [direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND [cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR ([method_code_snapshot] <> 'CASH' OR [direction] <> 'PAYMENT' OR [status] <> 'SUCCEEDED') AND [cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL");
            t.HasCheckConstraint("ck_invoice_payments_lifecycle", "([status] = 'PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL)");
            t.HasCheckConstraint("ck_invoice_payments_pending_method", "[status] <> 'PENDING' OR [method_code_snapshot] <> 'CASH'");
            t.HasCheckConstraint("ck_invoice_payments_number", "[status] <> 'SUCCEEDED' OR [payment_number] IS NOT NULL");
        });
    }
}

internal sealed class InvoicePaymentStatusHistoryConfiguration : IEntityTypeConfiguration<InvoicePaymentStatusHistory>
{
    public void Configure(EntityTypeBuilder<InvoicePaymentStatusHistory> b)
    {
        b.ConfigureEntity(); b.HasIndex(x => new { x.SalonId, x.InvoicePaymentId, x.ChangedAtUtc });
        PosMap.Strings(b, (x => x.FromStatus, 20), (x => x.ToStatus, 20), (x => x.Reason, 1000), (x => x.MetadataJson, 4000));
        b.HasOne(x => x.InvoicePayment).WithMany(x => x.StatusHistory)
            .HasForeignKey(x => new { x.InvoicePaymentId, x.SalonId, x.BranchId, x.InvoiceId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId, x.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_invoice_payment_history_from", "[from_status] IS NULL OR [from_status] = 'PENDING'");
            t.HasCheckConstraint("ck_invoice_payment_history_to", "[to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
            t.HasCheckConstraint("ck_invoice_payment_history_transition", "[from_status] IS NULL OR [from_status] <> [to_status]");
        });
    }
}

internal sealed class InvoiceStatusHistoryConfiguration : IEntityTypeConfiguration<InvoiceStatusHistory>
{
    public void Configure(EntityTypeBuilder<InvoiceStatusHistory> b)
    {
        b.ConfigureEntity(); b.HasIndex(x => new { x.SalonId, x.InvoiceId, x.ChangedAtUtc });
        PosMap.Strings(b, (x => x.EventType, 20), (x => x.FromStatus, 30), (x => x.ToStatus, 30), (x => x.Reason, 1000), (x => x.MetadataJson, 4000));
        b.HasOne(x => x.Invoice).WithMany(x => x.StatusHistory)
            .HasForeignKey(x => new { x.InvoiceId, x.SalonId, x.BranchId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_invoice_status_history_event", "([event_type] = 'COMMERCIAL' AND ([from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')) AND [to_status] IN ('DRAFT','POSTED','VOIDED')) OR ([event_type] = 'SETTLEMENT' AND ([from_status] IS NULL OR [from_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')) AND [to_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED'))");
            t.HasCheckConstraint("ck_invoice_status_history_transition", "[from_status] IS NULL OR [from_status] <> [to_status]");
        });
    }
}

internal sealed class SalesReturnConfiguration : IEntityTypeConfiguration<SalesReturn>
{
    public void Configure(EntityTypeBuilder<SalesReturn> b)
    {
        b.ConfigureAuditableEntity();
        b.HasAlternateKey(x => new { x.Id, x.SalonId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.BranchId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.InvoiceId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.BranchId, x.InvoiceId });
        b.HasIndex(x => new { x.SalonId, x.ReturnNumber }).IsUnique().HasFilter("[return_number] IS NOT NULL");
        b.HasIndex(x => new { x.SalonId, x.IdempotencyKey }).IsUnique().HasFilter("[idempotency_key] IS NOT NULL");
        b.HasIndex(x => new { x.SalonId, x.BranchId, x.LocalBusinessDate, x.Status });
        PosMap.Strings(b, (x => x.ReturnNumber, 60), (x => x.CountryCodeSnapshot, 2),
            (x => x.CurrencyCodeSnapshot, 3), (x => x.TimeZoneIdSnapshot, 100),
            (x => x.Status, 20), (x => x.Reason, 1000), (x => x.IdempotencyKey, 100),
            (x => x.RequestHash, 64), (x => x.VoidReason, 1000));
        PosMap.Money(b, x => x.GrossAmount, x => x.AdjustmentAmount, x => x.TaxAmount, x => x.ReturnTotalAmount);
        b.HasOne(x => x.Invoice).WithMany(x => x.Returns)
            .HasForeignKey(x => new { x.InvoiceId, x.SalonId, x.BranchId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sales_returns_status", "[status] IN ('DRAFT','POSTED','VOIDED')");
            t.HasCheckConstraint("ck_sales_returns_amounts", "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0");
            t.HasCheckConstraint("ck_sales_returns_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            t.HasCheckConstraint("ck_sales_returns_idempotency", "([idempotency_key] IS NULL AND [request_hash] IS NULL) OR ([idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL)");
            t.HasCheckConstraint("ck_sales_returns_lifecycle", "([status] = 'DRAFT' AND [return_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [void_reason] IS NULL) OR ([status] = 'POSTED' AND [return_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL AND [voided_at_utc] IS NULL AND [void_reason] IS NULL) OR ([status] = 'VOIDED' AND [return_number] IS NULL AND [posted_at_utc] IS NULL AND [idempotency_key] IS NULL AND [request_hash] IS NULL AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([void_reason]))) > 0)");
        });
    }
}

internal sealed class SalesReturnLineConfiguration : IEntityTypeConfiguration<SalesReturnLine>
{
    public void Configure(EntityTypeBuilder<SalesReturnLine> b)
    {
        b.ConfigureEntity(); b.HasIndex(x => new { x.SalonId, x.SalesReturnId, x.InvoiceLineId }).IsUnique();
        b.Property(x => x.ReturnedQuantity).HasPrecision(19, 4); b.Property(x => x.RestockQuantity).HasPrecision(19, 4);
        PosMap.Money(b, x => x.GrossAmount, x => x.AdjustmentAmount, x => x.TaxAmount, x => x.ReturnTotalAmount);
        PosMap.Strings(b, (x => x.InvoiceLineType, 30), (x => x.Disposition, 30), (x => x.Reason, 1000));
        b.HasOne(x => x.SalesReturn).WithMany(x => x.Lines)
            .HasForeignKey(x => new { x.SalesReturnId, x.SalonId, x.InvoiceId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InvoiceLine).WithMany(x => x.ReturnLines)
            .HasForeignKey(x => new { x.InvoiceLineId, x.SalonId, x.InvoiceId, x.InvoiceLineType })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId, x.LineType }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sales_return_lines_quantities", "[returned_quantity] > 0 AND [restock_quantity] >= 0 AND [restock_quantity] <= [returned_quantity]");
            t.HasCheckConstraint("ck_sales_return_lines_disposition", "[disposition] IN ('RESTOCK','DAMAGED','NO_STOCK_EFFECT')");
            t.HasCheckConstraint("ck_sales_return_lines_stock_effect", "([invoice_line_type] = 'PRODUCT' AND (([disposition] = 'RESTOCK' AND [restock_quantity] > 0) OR ([disposition] IN ('DAMAGED','NO_STOCK_EFFECT') AND [restock_quantity] = 0))) OR ([invoice_line_type] <> 'PRODUCT' AND [disposition] = 'NO_STOCK_EFFECT' AND [restock_quantity] = 0)");
            t.HasCheckConstraint("ck_sales_return_lines_amounts", "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0");
        });
    }
}

internal sealed class SalesReturnStatusHistoryConfiguration : IEntityTypeConfiguration<SalesReturnStatusHistory>
{
    public void Configure(EntityTypeBuilder<SalesReturnStatusHistory> b)
    {
        b.ConfigureEntity(); PosMap.Strings(b, (x => x.FromStatus, 20), (x => x.ToStatus, 20), (x => x.Reason, 1000), (x => x.MetadataJson, 4000));
        b.HasIndex(x => new { x.SalonId, x.SalesReturnId, x.ChangedAtUtc });
        b.HasOne(x => x.SalesReturn).WithMany(x => x.StatusHistory)
            .HasForeignKey(x => new { x.SalesReturnId, x.SalonId, x.BranchId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("ck_sales_return_history_transition", "([from_status] IS NULL AND [to_status] = 'DRAFT') OR ([from_status] = 'DRAFT' AND [to_status] IN ('POSTED','VOIDED'))"));
    }
}

internal sealed class CustomerPackageConfiguration : IEntityTypeConfiguration<CustomerPackage>
{
    public void Configure(EntityTypeBuilder<CustomerPackage> b)
    {
        b.ConfigureAuditableEntity(); b.HasAlternateKey(x => new { x.Id, x.SalonId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.ServicePackageId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.CustomerId });
        b.HasIndex(x => new { x.SalonId, x.PurchaseInvoiceLineId }).IsUnique();
        b.HasIndex(x => new { x.SalonId, x.CustomerId, x.Status, x.ExpiryDate });
        PosMap.Strings(b, (x => x.PurchaseInvoiceLineType, 30), (x => x.PackageCodeSnapshot, 50), (x => x.PackageNameEnglishSnapshot, 200),
            (x => x.PackageNameArabicSnapshot, 200), (x => x.Status, 20), (x => x.CancellationReason, 1000));
        PosMap.Money(b, x => x.PackagePriceSnapshot, x => x.PurchasedPrice);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => new { x.CustomerId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ServicePackage).WithMany().HasForeignKey(x => new { x.ServicePackageId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PurchaseBranch).WithMany().HasForeignKey(x => new { x.PurchaseBranchId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PurchaseInvoice).WithMany()
            .HasForeignKey(x => new { x.PurchaseInvoiceId, x.SalonId, x.PurchaseBranchId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PurchaseInvoiceLine).WithMany()
            .HasForeignKey(x => new { x.PurchaseInvoiceLineId, x.SalonId, x.PurchaseInvoiceId, x.PurchaseInvoiceLineType, x.ServicePackageId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId, x.LineType, x.ItemReferenceId })
            .OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_customer_packages_status", "[status] IN ('ACTIVE','CONSUMED','EXPIRED','CANCELLED')");
            t.HasCheckConstraint("ck_customer_packages_dates", "[purchase_date] <= [start_date] AND [expiry_date] >= [start_date]");
            t.HasCheckConstraint("ck_customer_packages_amounts", "[package_price_snapshot] >= 0 AND [purchased_price] >= 0");
            t.HasCheckConstraint("ck_customer_packages_purchase_line", "[purchase_invoice_line_type] = 'PACKAGE'");
            t.HasCheckConstraint("ck_customer_packages_cancellation", "([status] = 'CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0) OR ([status] <> 'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL)");
        });
    }
}

internal sealed class CustomerPackageBalanceConfiguration : IEntityTypeConfiguration<CustomerPackageBalance>
{
    public void Configure(EntityTypeBuilder<CustomerPackageBalance> b)
    {
        b.ConfigureAuditableEntity(); b.HasAlternateKey(x => new { x.Id, x.SalonId, x.CustomerPackageId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.CustomerPackageId, x.ServiceId });
        b.HasIndex(x => new { x.SalonId, x.CustomerPackageId, x.ServicePackageItemId }).IsUnique();
        b.Property(x => x.AllowedQuantitySnapshot).HasPrecision(19, 4); b.Property(x => x.ConsumedQuantity).HasPrecision(19, 4);
        b.Property(x => x.ExpiredQuantity).HasPrecision(19, 4); b.Property(x => x.CancelledQuantity).HasPrecision(19, 4); b.Property(x => x.RemainingQuantity).HasPrecision(19, 4);
        b.HasOne(x => x.CustomerPackage).WithMany(x => x.Balances)
            .HasForeignKey(x => new { x.CustomerPackageId, x.SalonId, x.ServicePackageId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.ServicePackageId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ServicePackageItem).WithMany()
            .HasForeignKey(x => new { x.ServicePackageItemId, x.SalonId, x.ServicePackageId, x.ServiceId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.ServicePackageId, x.ServiceId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => new { x.ServiceId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("ck_customer_package_balances", "[allowed_quantity_snapshot] > 0 AND [consumed_quantity] >= 0 AND [expired_quantity] >= 0 AND [cancelled_quantity] >= 0 AND [remaining_quantity] >= 0 AND [allowed_quantity_snapshot] = [consumed_quantity] + [expired_quantity] + [cancelled_quantity] + [remaining_quantity]"));
    }
}

internal sealed class CustomerPackageUsageTransactionConfiguration : IEntityTypeConfiguration<CustomerPackageUsageTransaction>
{
    public void Configure(EntityTypeBuilder<CustomerPackageUsageTransaction> b)
    {
        b.ConfigureAuditableEntity(); b.HasAlternateKey(x => new { x.Id, x.SalonId });
        b.HasAlternateKey(x => new
        {
            x.Id,
            x.SalonId,
            x.CustomerPackageId,
            x.CustomerPackageBalanceId,
            x.CustomerId,
            x.ServiceId
        });
        b.HasIndex(x => new { x.SalonId, x.IdempotencyKey }).IsUnique();
        b.HasIndex(x => new { x.SalonId, x.ReversesTransactionId }).IsUnique().HasFilter("[reverses_transaction_id] IS NOT NULL");
        b.HasIndex(x => new { x.SalonId, x.CustomerPackageId, x.OccurredAtUtc });
        PosMap.Strings(b, (x => x.TransactionType, 20), (x => x.InvoiceLineType, 30),
            (x => x.IdempotencyKey, 100), (x => x.RequestHash, 64), (x => x.Reason, 1000));
        b.Property(x => x.QuantityDelta).HasPrecision(19, 4); b.Property(x => x.BalanceBefore).HasPrecision(19, 4); b.Property(x => x.BalanceAfter).HasPrecision(19, 4);
        b.HasOne(x => x.CustomerPackage).WithMany(x => x.UsageTransactions)
            .HasForeignKey(x => new { x.CustomerPackageId, x.SalonId, x.CustomerId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.CustomerId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CustomerPackageBalance).WithMany(x => x.UsageTransactions)
            .HasForeignKey(x => new { x.CustomerPackageBalanceId, x.SalonId, x.CustomerPackageId, x.ServiceId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.CustomerPackageId, x.ServiceId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Branch).WithMany().HasForeignKey(x => new { x.BranchId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => new { x.CustomerId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => new { x.ServiceId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Invoice).WithMany()
            .HasForeignKey(x => new { x.InvoiceId, x.SalonId, x.BranchId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InvoiceLine).WithMany()
            .HasForeignKey(x => new
            {
                x.InvoiceLineId,
                x.SalonId,
                x.InvoiceId,
                x.InvoiceLineType,
                x.InvoiceLineItemReferenceId
            })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId, x.LineType, x.ItemReferenceId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.SalesReturn).WithMany()
            .HasForeignKey(x => new { x.SalesReturnId, x.SalonId, x.BranchId, x.InvoiceId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId, x.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ReversesTransaction).WithMany(x => x.ReversalTransactions)
            .HasForeignKey(x => new
            {
                x.ReversesTransactionId,
                x.SalonId,
                x.CustomerPackageId,
                x.CustomerPackageBalanceId,
                x.CustomerId,
                x.ServiceId
            })
            .HasPrincipalKey(x => new
            {
                x.Id,
                x.SalonId,
                x.CustomerPackageId,
                x.CustomerPackageBalanceId,
                x.CustomerId,
                x.ServiceId
            })
            .OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_customer_package_usage_type", "[transaction_type] IN ('OPENING','CONSUME','REVERSAL','EXPIRE','CANCEL')");
            t.HasCheckConstraint("ck_customer_package_usage_balance", "[quantity_delta] <> 0 AND [balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [quantity_delta]");
            t.HasCheckConstraint("ck_customer_package_usage_delta", "([transaction_type] IN ('OPENING','REVERSAL') AND [quantity_delta] > 0) OR ([transaction_type] IN ('CONSUME','EXPIRE','CANCEL') AND [quantity_delta] < 0)");
            t.HasCheckConstraint("ck_customer_package_usage_reversal", "([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR ([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)");
            t.HasCheckConstraint("ck_customer_package_usage_invoice_line", "([invoice_id] IS NULL AND [invoice_line_id] IS NULL AND [invoice_line_type] IS NULL AND [invoice_line_item_reference_id] IS NULL) OR ([invoice_id] IS NOT NULL AND [invoice_line_id] IS NOT NULL AND [invoice_line_type] IS NOT NULL AND [invoice_line_type] IN ('SERVICE','PACKAGE') AND [invoice_line_item_reference_id] IS NOT NULL AND ([invoice_line_type] <> 'SERVICE' OR [invoice_line_item_reference_id] = [service_id]))");
            t.HasCheckConstraint("ck_customer_package_usage_return_source", "[sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [invoice_line_id] IS NOT NULL)");
        });
    }
}
