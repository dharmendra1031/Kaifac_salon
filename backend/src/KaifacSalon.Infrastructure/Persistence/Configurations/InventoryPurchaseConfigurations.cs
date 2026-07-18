using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.Code })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.NameEnglish });
        builder.HasIndex(item => new { item.SalonId, item.MobileNormalized });
        builder.HasIndex(item => new { item.SalonId, item.EmailNormalized });
        builder.HasIndex(item => new { item.SalonId, item.TaxRegistrationNumber });

        builder.Property(item => item.Code).HasMaxLength(50).IsRequired();
        builder.Property(item => item.NameEnglish).HasMaxLength(200).IsRequired();
        builder.Property(item => item.NameArabic).HasMaxLength(200).IsRequired();
        builder.Property(item => item.ContactPerson).HasMaxLength(160);
        builder.Property(item => item.MobileNormalized).HasMaxLength(30);
        builder.Property(item => item.EmailNormalized).HasMaxLength(254);
        builder.Property(item => item.TaxRegistrationNumber).HasMaxLength(80);
        builder.Property(item => item.AddressEnglish).HasMaxLength(1000);
        builder.Property(item => item.AddressArabic).HasMaxLength(1000);
        builder.Property(item => item.Notes).HasMaxLength(2000);

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_suppliers_payment_terms_days",
                "[payment_terms_days] BETWEEN 0 AND 3650");
        });
    }
}

internal sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new
        {
            item.Id,
            item.SalonId,
            item.BranchId,
            item.SupplierId
        });

        builder.HasIndex(item => new { item.SalonId, item.PurchaseOrderNumber })
            .IsUnique()
            .HasFilter("[purchase_order_number] IS NOT NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.LocalOrderDate,
            item.Status
        });
        builder.HasIndex(item => new { item.SalonId, item.SupplierId, item.LocalOrderDate });

        builder.Property(item => item.PurchaseOrderNumber).HasMaxLength(60);
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.SupplierCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.SupplierNameEnglishSnapshot).HasMaxLength(200).IsRequired();
        builder.Property(item => item.SupplierNameArabicSnapshot).HasMaxLength(200).IsRequired();
        builder.Property(item => item.SupplierMobileSnapshot).HasMaxLength(30);
        builder.Property(item => item.SupplierTaxRegistrationSnapshot).HasMaxLength(80);
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Notes).HasMaxLength(2000);
        builder.Property(item => item.RejectionReason).HasMaxLength(1000);
        builder.Property(item => item.CancellationReason).HasMaxLength(1000);
        builder.Property(item => item.CloseReason).HasMaxLength(1000);
        ConfigureMoney(builder.Property(item => item.SubtotalAmount));
        ConfigureMoney(builder.Property(item => item.DiscountAmount));
        ConfigureMoney(builder.Property(item => item.TaxAmount));
        ConfigureMoney(builder.Property(item => item.TotalAmount));

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Supplier)
            .WithMany(item => item.PurchaseOrders)
            .HasForeignKey(item => new { item.SupplierId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_purchase_orders_status",
                "[status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')");
            table.HasCheckConstraint(
                "ck_purchase_orders_currency_digits",
                "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint(
                "ck_purchase_orders_dates",
                "[expected_delivery_date] IS NULL OR [expected_delivery_date] >= [local_order_date]");
            table.HasCheckConstraint(
                "ck_purchase_orders_amounts",
                "[subtotal_amount] >= 0 AND [discount_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0");
            table.HasCheckConstraint(
                "ck_purchase_orders_discount_limit",
                "[discount_amount] <= [subtotal_amount]");
            table.HasCheckConstraint(
                "ck_purchase_orders_number",
                "[status] IN ('DRAFT','CANCELLED') OR ([purchase_order_number] IS NOT NULL AND LEN(LTRIM(RTRIM([purchase_order_number]))) > 0)");
            table.HasCheckConstraint(
                "ck_purchase_orders_submitted",
                "[status] NOT IN ('SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED') OR [submitted_at_utc] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_purchase_orders_approved",
                "[status] NOT IN ('APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED') OR [approved_at_utc] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_purchase_orders_rejected",
                "[status] <> 'REJECTED' OR ([rejected_at_utc] IS NOT NULL AND [rejection_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([rejection_reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_purchase_orders_cancelled",
                "[status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_purchase_orders_closed",
                "[status] <> 'CLOSED' OR [closed_at_utc] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_purchase_orders_draft_fields",
                "[status] <> 'DRAFT' OR ([purchase_order_number] IS NULL AND [submitted_at_utc] IS NULL AND [approved_at_utc] IS NULL AND [rejected_at_utc] IS NULL AND [cancelled_at_utc] IS NULL AND [closed_at_utc] IS NULL)");
        });
    }

    private static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();
}

internal sealed class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new
        {
            item.Id,
            item.SalonId,
            item.PurchaseOrderId,
            item.ProductId
        });
        builder.HasIndex(item => new { item.SalonId, item.PurchaseOrderId, item.DisplayOrder })
            .IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.PurchaseOrderId, item.ProductId })
            .IsUnique();

        builder.Property(item => item.ProductCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ProductNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ProductNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.UnitOfMeasureSnapshot).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Notes).HasMaxLength(1000);
        ConfigureQuantity(builder.Property(item => item.OrderedQuantity));
        ConfigureQuantity(builder.Property(item => item.ReceivedQuantity));
        ConfigureMoney(builder.Property(item => item.UnitCostSnapshot));
        ConfigureMoney(builder.Property(item => item.DiscountAmount));
        ConfigureMoney(builder.Property(item => item.TaxAmount));
        ConfigureMoney(builder.Property(item => item.TotalAmount));

        builder.HasOne(item => item.PurchaseOrder)
            .WithMany(item => item.Lines)
            .HasForeignKey(item => new { item.PurchaseOrderId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_purchase_order_lines_quantities",
                "[ordered_quantity] > 0 AND [received_quantity] >= 0 AND [received_quantity] <= [ordered_quantity]");
            table.HasCheckConstraint(
                "ck_purchase_order_lines_amounts",
                "[unit_cost_snapshot] >= 0 AND [discount_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0");
            table.HasCheckConstraint(
                "ck_purchase_order_lines_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }

    private static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();

    private static void ConfigureQuantity(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();
}

internal sealed class PurchaseOrderStatusHistoryConfiguration
    : IEntityTypeConfiguration<PurchaseOrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.PurchaseOrderId, item.ChangedAtUtc });
        builder.Property(item => item.FromStatus).HasMaxLength(30);
        builder.Property(item => item.ToStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.PurchaseOrder)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.PurchaseOrderId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_purchase_order_history_from_status",
                "[from_status] IS NULL OR [from_status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')");
            table.HasCheckConstraint(
                "ck_purchase_order_history_to_status",
                "[to_status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')");
        });
    }
}

internal sealed class GoodsReceiptConfiguration : IEntityTypeConfiguration<GoodsReceipt>
{
    public void Configure(EntityTypeBuilder<GoodsReceipt> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.PurchaseOrderId });

        builder.HasIndex(item => new { item.SalonId, item.ReceiptNumber })
            .IsUnique()
            .HasFilter("[receipt_number] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey })
            .IsUnique()
            .HasFilter("[idempotency_key] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.SupplierId, item.SupplierInvoiceNumber })
            .IsUnique()
            .HasFilter("[supplier_invoice_number] IS NOT NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.LocalReceiptDate,
            item.Status
        });
        builder.HasIndex(item => new { item.SalonId, item.PurchaseOrderId, item.Status });

        builder.Property(item => item.ReceiptNumber).HasMaxLength(60);
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.SupplierInvoiceNumber).HasMaxLength(100);
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Notes).HasMaxLength(2000);
        builder.Property(item => item.IdempotencyKey).HasMaxLength(160);
        builder.Property(item => item.VoidReason).HasMaxLength(1000);
        ConfigureMoney(builder.Property(item => item.SubtotalAmount));
        ConfigureMoney(builder.Property(item => item.TaxAmount));
        ConfigureMoney(builder.Property(item => item.TotalAmount));

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Supplier)
            .WithMany()
            .HasForeignKey(item => new { item.SupplierId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PurchaseOrder)
            .WithMany(item => item.GoodsReceipts)
            .HasForeignKey(item => new
            {
                item.PurchaseOrderId,
                item.SalonId,
                item.BranchId,
                item.SupplierId
            })
            .HasPrincipalKey(item => new
            {
                item.Id,
                item.SalonId,
                item.BranchId,
                item.SupplierId
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PostedStockTransaction)
            .WithMany()
            .HasForeignKey(item => new
            {
                item.PostedStockTransactionId,
                item.SalonId,
                item.BranchId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ReversalStockTransaction)
            .WithMany()
            .HasForeignKey(item => new
            {
                item.ReversalStockTransactionId,
                item.SalonId,
                item.BranchId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_goods_receipts_status",
                "[status] IN ('DRAFT','POSTED','VOIDED')");
            table.HasCheckConstraint(
                "ck_goods_receipts_currency_digits",
                "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint(
                "ck_goods_receipts_amounts",
                "[subtotal_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0");
            table.HasCheckConstraint(
                "ck_goods_receipts_draft_fields",
                "[status] <> 'DRAFT' OR ([receipt_number] IS NULL AND [posted_at_utc] IS NULL AND [posted_stock_transaction_id] IS NULL AND [voided_at_utc] IS NULL AND [reversal_stock_transaction_id] IS NULL)");
            table.HasCheckConstraint(
                "ck_goods_receipts_posted_fields",
                "[status] = 'DRAFT' OR ([receipt_number] IS NOT NULL AND LEN(LTRIM(RTRIM([receipt_number]))) > 0 AND [posted_at_utc] IS NOT NULL AND [posted_stock_transaction_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_goods_receipts_void_fields",
                "[status] <> 'VOIDED' OR ([voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([void_reason]))) > 0 AND [reversal_stock_transaction_id] IS NOT NULL)");
        });
    }

    private static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();
}

internal sealed class GoodsReceiptLineConfiguration : IEntityTypeConfiguration<GoodsReceiptLine>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptLine> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.GoodsReceiptId, item.DisplayOrder })
            .IsUnique();
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.GoodsReceiptId,
            item.PurchaseOrderLineId
        }).IsUnique();

        builder.Property(item => item.ProductCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ProductNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ProductNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.UnitOfMeasureSnapshot).HasMaxLength(30).IsRequired();
        builder.Property(item => item.RejectionReason).HasMaxLength(1000);
        builder.Property(item => item.Notes).HasMaxLength(1000);
        ConfigureQuantity(builder.Property(item => item.AcceptedQuantity));
        ConfigureQuantity(builder.Property(item => item.RejectedQuantity));
        ConfigureMoney(builder.Property(item => item.UnitCostSnapshot));
        ConfigureMoney(builder.Property(item => item.TaxAmount));
        ConfigureMoney(builder.Property(item => item.TotalAmount));

        builder.HasOne(item => item.GoodsReceipt)
            .WithMany(item => item.Lines)
            .HasForeignKey(item => new
            {
                item.GoodsReceiptId,
                item.SalonId,
                item.PurchaseOrderId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.PurchaseOrderId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PurchaseOrderLine)
            .WithMany(item => item.GoodsReceiptLines)
            .HasForeignKey(item => new
            {
                item.PurchaseOrderLineId,
                item.SalonId,
                item.PurchaseOrderId,
                item.ProductId
            })
            .HasPrincipalKey(item => new
            {
                item.Id,
                item.SalonId,
                item.PurchaseOrderId,
                item.ProductId
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_goods_receipt_lines_quantities",
                "[accepted_quantity] >= 0 AND [rejected_quantity] >= 0 AND ([accepted_quantity] + [rejected_quantity]) > 0");
            table.HasCheckConstraint(
                "ck_goods_receipt_lines_amounts",
                "[unit_cost_snapshot] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0");
            table.HasCheckConstraint(
                "ck_goods_receipt_lines_rejection_reason",
                "[rejected_quantity] = 0 OR ([rejection_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([rejection_reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_goods_receipt_lines_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }

    private static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();

    private static void ConfigureQuantity(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();
}

internal sealed class GoodsReceiptStatusHistoryConfiguration
    : IEntityTypeConfiguration<GoodsReceiptStatusHistory>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.GoodsReceiptId, item.ChangedAtUtc });
        builder.Property(item => item.FromStatus).HasMaxLength(30);
        builder.Property(item => item.ToStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.GoodsReceipt)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.GoodsReceiptId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_goods_receipt_history_from_status",
                "[from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')");
            table.HasCheckConstraint(
                "ck_goods_receipt_history_to_status",
                "[to_status] IN ('DRAFT','POSTED','VOIDED')");
        });
    }
}

internal sealed class StockTransactionConfiguration : IEntityTypeConfiguration<StockTransaction>
{
    public void Configure(EntityTypeBuilder<StockTransaction> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId });

        builder.HasIndex(item => new { item.SalonId, item.TransactionNumber }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey })
            .IsUnique()
            .HasFilter("[idempotency_key] IS NOT NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.TransactionType,
            item.SourceReferenceType,
            item.SourceReferenceId
        })
            .IsUnique()
            .HasFilter("[source_reference_id] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.ReversesTransactionId })
            .IsUnique()
            .HasFilter("[reverses_transaction_id] IS NOT NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.LocalBusinessDate,
            item.TransactionType
        });

        builder.Property(item => item.TransactionNumber).HasMaxLength(60).IsRequired();
        builder.Property(item => item.TransactionType).HasMaxLength(40).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.SourceReferenceType).HasMaxLength(40).IsRequired();
        builder.Property(item => item.SourceReferenceNumber).HasMaxLength(100);
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.IdempotencyKey).HasMaxLength(160);

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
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
                item.BranchId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_stock_transactions_type",
                "[transaction_type] IN ('OPENING_BALANCE','PURCHASE_RECEIPT','PURCHASE_RECEIPT_REVERSAL','MANUAL_ADJUSTMENT','DAMAGE_WASTAGE','TRANSFER_OUT','TRANSFER_IN','SUPPLIER_RETURN','POS_SALE','POS_VOID','CUSTOMER_RETURN')");
            table.HasCheckConstraint(
                "ck_stock_transactions_reference_type",
                "[source_reference_type] IN ('GOODS_RECEIPT','INVENTORY_ADJUSTMENT','INVENTORY_TRANSFER','INVOICE','OPENING_BALANCE')");
            table.HasCheckConstraint(
                "ck_stock_transactions_reversal",
                "[transaction_type] NOT IN ('PURCHASE_RECEIPT_REVERSAL','POS_VOID') OR [reverses_transaction_id] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_stock_transactions_reason",
                "[transaction_type] NOT IN ('PURCHASE_RECEIPT_REVERSAL','MANUAL_ADJUSTMENT','DAMAGE_WASTAGE','SUPPLIER_RETURN','POS_VOID','CUSTOMER_RETURN') OR ([reason] IS NOT NULL AND LEN(LTRIM(RTRIM([reason]))) > 0)");
        });
    }
}

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.StockTransactionId,
            item.ProductId
        }).IsUnique();
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.ProductId,
            item.OccurredAtUtc
        });

        ConfigureQuantity(builder.Property(item => item.QuantityDelta));
        ConfigureQuantity(builder.Property(item => item.QuantityBefore));
        ConfigureQuantity(builder.Property(item => item.QuantityAfter));
        ConfigureMoney(builder.Property(item => item.UnitCostSnapshot));
        ConfigureMoney(builder.Property(item => item.AverageCostBefore));
        ConfigureMoney(builder.Property(item => item.AverageCostAfter));

        builder.HasOne(item => item.StockTransaction)
            .WithMany(item => item.Movements)
            .HasForeignKey(item => new
            {
                item.StockTransactionId,
                item.SalonId,
                item.BranchId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_stock_movements_delta",
                "[quantity_delta] <> 0");
            table.HasCheckConstraint(
                "ck_stock_movements_quantities",
                "[quantity_before] >= 0 AND [quantity_after] >= 0 AND [quantity_after] = [quantity_before] + [quantity_delta]");
            table.HasCheckConstraint(
                "ck_stock_movements_costs",
                "[unit_cost_snapshot] >= 0 AND [average_cost_before] >= 0 AND [average_cost_after] >= 0");
        });
    }

    private static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();

    private static void ConfigureQuantity(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();
}

internal sealed class InventoryTransferConfiguration : IEntityTypeConfiguration<InventoryTransfer>
{
    public void Configure(EntityTypeBuilder<InventoryTransfer> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.TransferNumber })
            .IsUnique()
            .HasFilter("[transfer_number] IS NOT NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.SourceBranchId,
            item.LocalTransferDate,
            item.Status
        });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.DestinationBranchId,
            item.LocalTransferDate,
            item.Status
        });

        builder.Property(item => item.TransferNumber).HasMaxLength(60);
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Notes).HasMaxLength(2000);
        builder.Property(item => item.CancellationReason).HasMaxLength(1000);

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SourceBranch)
            .WithMany()
            .HasForeignKey(item => new { item.SourceBranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.DestinationBranch)
            .WithMany()
            .HasForeignKey(item => new { item.DestinationBranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.OutboundStockTransaction)
            .WithMany()
            .HasForeignKey(item => new
            {
                item.OutboundStockTransactionId,
                item.SalonId,
                item.SourceBranchId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InboundStockTransaction)
            .WithMany()
            .HasForeignKey(item => new
            {
                item.InboundStockTransactionId,
                item.SalonId,
                item.DestinationBranchId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_inventory_transfers_status",
                "[status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')");
            table.HasCheckConstraint(
                "ck_inventory_transfers_branches",
                "[source_branch_id] <> [destination_branch_id]");
            table.HasCheckConstraint(
                "ck_inventory_transfers_number",
                "[status] IN ('DRAFT','CANCELLED') OR ([transfer_number] IS NOT NULL AND LEN(LTRIM(RTRIM([transfer_number]))) > 0)");
            table.HasCheckConstraint(
                "ck_inventory_transfers_approved",
                "[status] NOT IN ('APPROVED','IN_TRANSIT','RECEIVED') OR [approved_at_utc] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_inventory_transfers_shipped",
                "[status] NOT IN ('IN_TRANSIT','RECEIVED') OR ([shipped_at_utc] IS NOT NULL AND [outbound_stock_transaction_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_inventory_transfers_received",
                "[status] <> 'RECEIVED' OR ([received_at_utc] IS NOT NULL AND [inbound_stock_transaction_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_inventory_transfers_cancelled",
                "[status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_inventory_transfers_draft_fields",
                "[status] <> 'DRAFT' OR ([transfer_number] IS NULL AND [approved_at_utc] IS NULL AND [shipped_at_utc] IS NULL AND [received_at_utc] IS NULL AND [cancelled_at_utc] IS NULL AND [outbound_stock_transaction_id] IS NULL AND [inbound_stock_transaction_id] IS NULL)");
        });
    }
}

internal sealed class InventoryTransferLineConfiguration
    : IEntityTypeConfiguration<InventoryTransferLine>
{
    public void Configure(EntityTypeBuilder<InventoryTransferLine> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.InventoryTransferId,
            item.DisplayOrder
        }).IsUnique();
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.InventoryTransferId,
            item.ProductId
        }).IsUnique();

        builder.Property(item => item.ProductCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ProductNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ProductNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.UnitOfMeasureSnapshot).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Notes).HasMaxLength(1000);
        ConfigureQuantity(builder.Property(item => item.RequestedQuantity));
        ConfigureQuantity(builder.Property(item => item.ShippedQuantity));
        ConfigureQuantity(builder.Property(item => item.ReceivedQuantity));
        ConfigureMoney(builder.Property(item => item.UnitCostSnapshot));

        builder.HasOne(item => item.InventoryTransfer)
            .WithMany(item => item.Lines)
            .HasForeignKey(item => new { item.InventoryTransferId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_inventory_transfer_lines_quantities",
                "[requested_quantity] > 0 AND [shipped_quantity] >= 0 AND [received_quantity] >= 0 AND [shipped_quantity] <= [requested_quantity] AND [received_quantity] <= [shipped_quantity]");
            table.HasCheckConstraint(
                "ck_inventory_transfer_lines_cost",
                "[unit_cost_snapshot] >= 0");
            table.HasCheckConstraint(
                "ck_inventory_transfer_lines_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }

    private static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();

    private static void ConfigureQuantity(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();
}

internal sealed class InventoryTransferStatusHistoryConfiguration
    : IEntityTypeConfiguration<InventoryTransferStatusHistory>
{
    public void Configure(EntityTypeBuilder<InventoryTransferStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.InventoryTransferId, item.ChangedAtUtc });
        builder.Property(item => item.FromStatus).HasMaxLength(30);
        builder.Property(item => item.ToStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.InventoryTransfer)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.InventoryTransferId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_inventory_transfer_history_from_status",
                "[from_status] IS NULL OR [from_status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')");
            table.HasCheckConstraint(
                "ck_inventory_transfer_history_to_status",
                "[to_status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')");
        });
    }
}
