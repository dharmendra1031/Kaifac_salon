using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class SalonInvoiceConfiguration : IEntityTypeConfiguration<SalonInvoice>
{
    public void Configure(EntityTypeBuilder<SalonInvoice> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId });

        builder.HasIndex(item => new { item.SalonId, item.InvoiceNumber })
            .IsUnique()
            .HasFilter("[invoice_number] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.AppointmentId })
            .IsUnique()
            .HasFilter("[appointment_id] IS NOT NULL AND [status] <> 'VOIDED'");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.LocalBusinessDate,
            item.Status
        });
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.LocalBusinessDate });
        builder.HasIndex(item => new { item.SalonId, item.PaymentStatus, item.LocalBusinessDate });

        builder.Property(item => item.InvoiceNumber).HasMaxLength(60);
        builder.Property(item => item.Source).HasMaxLength(30).IsRequired();
        builder.Property(item => item.CustomerCodeSnapshot).HasMaxLength(50);
        builder.Property(item => item.CustomerNameSnapshot).HasMaxLength(200);
        builder.Property(item => item.CustomerMobileSnapshot).HasMaxLength(30);
        builder.Property(item => item.GuestName).HasMaxLength(160);
        builder.Property(item => item.GuestMobileNormalized).HasMaxLength(30);
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.PaymentStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.InvoiceDiscountMethodSnapshot).HasMaxLength(30);
        builder.Property(item => item.InvoiceDiscountValueSnapshot).HasPrecision(19, 4);
        builder.Property(item => item.InvoiceDiscountReason).HasMaxLength(1000);
        builder.Property(item => item.Notes).HasMaxLength(2000);
        builder.Property(item => item.VoidReason).HasMaxLength(1000);

        ConfigureMoney(builder.Property(item => item.SubtotalAmount));
        ConfigureMoney(builder.Property(item => item.LineDiscountAmount));
        ConfigureMoney(builder.Property(item => item.InvoiceDiscountAmount));
        ConfigureMoney(builder.Property(item => item.TaxAmount));
        ConfigureMoney(builder.Property(item => item.RoundingAmount));
        ConfigureMoney(builder.Property(item => item.GrandTotalAmount));
        ConfigureMoney(builder.Property(item => item.PaidAmount));
        ConfigureMoney(builder.Property(item => item.RefundedAmount));
        ConfigureMoney(builder.Property(item => item.TipAmount));
        ConfigureMoney(builder.Property(item => item.BalanceDueAmount));

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Appointment)
            .WithMany()
            .HasForeignKey(item => new { item.AppointmentId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Customer)
            .WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoices_source",
                "[source] IN ('POS','APPOINTMENT')");
            table.HasCheckConstraint(
                "ck_invoices_source_reference",
                "([source] = 'POS' AND [appointment_id] IS NULL) OR ([source] = 'APPOINTMENT' AND [appointment_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_invoices_status",
                "[status] IN ('DRAFT','POSTED','PAID','VOIDED')");
            table.HasCheckConstraint(
                "ck_invoices_payment_status",
                "[payment_status] IN ('UNPAID','PARTIALLY_PAID','PAID','PARTIALLY_REFUNDED','REFUNDED')");
            table.HasCheckConstraint(
                "ck_invoices_customer_identity",
                "[customer_id] IS NOT NULL OR ([guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
            table.HasCheckConstraint(
                "ck_invoices_currency_digits",
                "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint(
                "ck_invoices_non_negative_amounts",
                "[subtotal_amount] >= 0 AND [line_discount_amount] >= 0 AND [invoice_discount_amount] >= 0 " +
                "AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 " +
                "AND [refunded_amount] >= 0 AND [tip_amount] >= 0 AND [balance_due_amount] >= 0");
            table.HasCheckConstraint(
                "ck_invoices_discount_limit",
                "[line_discount_amount] + [invoice_discount_amount] <= [subtotal_amount]");
            table.HasCheckConstraint(
                "ck_invoices_discount_snapshot",
                "([invoice_discount_method_snapshot] IS NULL AND [invoice_discount_value_snapshot] IS NULL AND [invoice_discount_amount] = 0) " +
                "OR ([invoice_discount_method_snapshot] IN ('AMOUNT','PERCENTAGE') AND [invoice_discount_value_snapshot] IS NOT NULL AND [invoice_discount_value_snapshot] >= 0)");
            table.HasCheckConstraint(
                "ck_invoices_percentage_discount",
                "[invoice_discount_method_snapshot] <> 'PERCENTAGE' OR [invoice_discount_value_snapshot] <= 100");
            table.HasCheckConstraint(
                "ck_invoices_paid_limit",
                "[paid_amount] <= [grand_total_amount]");
            table.HasCheckConstraint(
                "ck_invoices_refund_limit",
                "[refunded_amount] <= [paid_amount]");
            table.HasCheckConstraint(
                "ck_invoices_balance",
                "[balance_due_amount] = [grand_total_amount] - [paid_amount]");
            table.HasCheckConstraint(
                "ck_invoices_posted_fields",
                "[status] NOT IN ('POSTED','PAID') OR ([invoice_number] IS NOT NULL AND LEN(LTRIM(RTRIM([invoice_number]))) > 0 AND [posted_at_utc] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_invoices_paid_fields",
                "[status] <> 'PAID' OR ([paid_at_utc] IS NOT NULL AND [balance_due_amount] = 0 AND [payment_status] IN ('PAID','PARTIALLY_REFUNDED','REFUNDED'))");
            table.HasCheckConstraint(
                "ck_invoices_void_fields",
                "[status] <> 'VOIDED' OR ([voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([void_reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_invoices_draft_fields",
                "[status] <> 'DRAFT' OR ([invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [paid_at_utc] IS NULL AND [voided_at_utc] IS NULL " +
                "AND [payment_status] = 'UNPAID' AND [paid_amount] = 0 AND [refunded_amount] = 0 AND [tip_amount] = 0)");
        });
    }

    private static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.DisplayOrder }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.ServiceId });
        builder.HasIndex(item => new { item.SalonId, item.ProductId });
        builder.HasIndex(item => new { item.SalonId, item.AppointmentServiceId });

        builder.Property(item => item.LineType).HasMaxLength(30).IsRequired();
        builder.Property(item => item.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ItemNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ItemNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.UnitOfMeasureSnapshot).HasMaxLength(30);
        builder.Property(item => item.PriceOverrideReason).HasMaxLength(1000);
        builder.Property(item => item.DiscountMethodSnapshot).HasMaxLength(30);
        builder.Property(item => item.DiscountValueSnapshot).HasPrecision(19, 4);
        builder.Property(item => item.DiscountReason).HasMaxLength(1000);
        builder.Property(item => item.Notes).HasMaxLength(1000);

        ConfigureMoney(builder.Property(item => item.Quantity));
        ConfigureMoney(builder.Property(item => item.CatalogUnitPriceSnapshot));
        ConfigureMoney(builder.Property(item => item.UnitPriceSnapshot));
        ConfigureMoney(builder.Property(item => item.GrossAmount));
        ConfigureMoney(builder.Property(item => item.DiscountAmount));
        ConfigureMoney(builder.Property(item => item.TaxAmount));
        ConfigureMoney(builder.Property(item => item.NetAmount));

        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.Lines)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Service)
            .WithMany()
            .HasForeignKey(item => new { item.ServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.AppointmentService)
            .WithMany()
            .HasForeignKey(item => new { item.AppointmentServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_lines_type",
                "[line_type] IN ('SERVICE','PRODUCT')");
            table.HasCheckConstraint(
                "ck_invoice_lines_reference",
                "([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL) " +
                "OR ([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [appointment_service_id] IS NULL)");
            table.HasCheckConstraint(
                "ck_invoice_lines_quantity",
                "[quantity] > 0 AND [quantity] <= 999999");
            table.HasCheckConstraint(
                "ck_invoice_lines_amounts",
                "[catalog_unit_price_snapshot] >= 0 AND [unit_price_snapshot] >= 0 AND [gross_amount] >= 0 " +
                "AND [discount_amount] >= 0 AND [tax_amount] >= 0 AND [net_amount] >= 0");
            table.HasCheckConstraint(
                "ck_invoice_lines_price_override_reason",
                "[unit_price_snapshot] = [catalog_unit_price_snapshot] OR ([price_override_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([price_override_reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_invoice_lines_discount_limit",
                "[discount_amount] <= [gross_amount]");
            table.HasCheckConstraint(
                "ck_invoice_lines_discount_snapshot",
                "([discount_method_snapshot] IS NULL AND [discount_value_snapshot] IS NULL AND [discount_amount] = 0) " +
                "OR ([discount_method_snapshot] IN ('AMOUNT','PERCENTAGE') AND [discount_value_snapshot] IS NOT NULL AND [discount_value_snapshot] >= 0)");
            table.HasCheckConstraint(
                "ck_invoice_lines_percentage_discount",
                "[discount_method_snapshot] <> 'PERCENTAGE' OR [discount_value_snapshot] <= 100");
            table.HasCheckConstraint(
                "ck_invoice_lines_net_total",
                "[net_amount] = [gross_amount] - [discount_amount] + [tax_amount]");
            table.HasCheckConstraint(
                "ck_invoice_lines_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }

    private static void ConfigureMoney(PropertyBuilder<decimal> property) =>
        property.HasPrecision(19, 4).IsRequired();
}

internal sealed class InvoiceLineEmployeeConfiguration : IEntityTypeConfiguration<InvoiceLineEmployee>
{
    public void Configure(EntityTypeBuilder<InvoiceLineEmployee> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceLineId, item.EmployeeId }).IsUnique();
        builder.HasIndex(item => new { item.InvoiceLineId, item.IsPrimary })
            .IsUnique()
            .HasFilter("[is_primary] = 1");

        builder.Property(item => item.EmployeeCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.EmployeeNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.EmployeeNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ContributionMethodSnapshot).HasMaxLength(30).IsRequired();
        builder.Property(item => item.ContributionValueSnapshot).HasPrecision(9, 4);

        builder.HasOne(item => item.InvoiceLine)
            .WithMany(item => item.Employees)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Employee)
            .WithMany()
            .HasForeignKey(item => new { item.EmployeeId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_line_employees_contribution_method",
                "[contribution_method_snapshot] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')");
            table.HasCheckConstraint(
                "ck_invoice_line_employees_contribution_value",
                "[contribution_value_snapshot] IS NULL OR [contribution_value_snapshot] BETWEEN 0 AND 100");
            table.HasCheckConstraint(
                "ck_invoice_line_employees_percentage_required",
                "[contribution_method_snapshot] <> 'PERCENTAGE' OR [contribution_value_snapshot] IS NOT NULL");
        });
    }
}

internal sealed class InvoiceLineTaxComponentConfiguration
    : IEntityTypeConfiguration<InvoiceLineTaxComponent>
{
    public void Configure(EntityTypeBuilder<InvoiceLineTaxComponent> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceLineId, item.DisplayOrder }).IsUnique();
        builder.Property(item => item.TaxCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.TaxNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.TaxNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.RateSnapshot).HasPrecision(9, 4).IsRequired();
        builder.Property(item => item.TaxableAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.TaxAmount).HasPrecision(19, 4).IsRequired();

        builder.HasOne(item => item.InvoiceLine)
            .WithMany(item => item.TaxComponents)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TaxScheme>()
            .WithMany()
            .HasForeignKey(item => item.TaxSchemeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TaxComponent>()
            .WithMany()
            .HasForeignKey(item => item.TaxComponentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_line_tax_ids",
                "([tax_scheme_id] IS NULL AND [tax_component_id] IS NULL) OR ([tax_scheme_id] IS NOT NULL AND [tax_component_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_invoice_line_tax_rate",
                "[rate_snapshot] BETWEEN 0 AND 100");
            table.HasCheckConstraint(
                "ck_invoice_line_tax_amounts",
                "[taxable_amount] >= 0 AND [tax_amount] >= 0");
            table.HasCheckConstraint(
                "ck_invoice_line_tax_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class InvoicePaymentConfiguration : IEntityTypeConfiguration<InvoicePayment>
{
    public void Configure(EntityTypeBuilder<InvoicePayment> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.PaymentNumber }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.IdempotencyKey })
            .IsUnique()
            .HasFilter("[idempotency_key] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.ProviderCodeSnapshot, item.ExternalReference })
            .IsUnique()
            .HasFilter("[provider_code_snapshot] IS NOT NULL AND [external_reference] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.ReceivedAtUtc });

        builder.Property(item => item.PaymentNumber).HasMaxLength(60).IsRequired();
        builder.Property(item => item.PaymentMethodCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.PaymentMethodNameSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Direction).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(20).IsRequired();
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.ProviderCodeSnapshot).HasMaxLength(80);
        builder.Property(item => item.ExternalReference).HasMaxLength(160);
        builder.Property(item => item.IdempotencyKey).HasMaxLength(160);
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.FailureReason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasColumnType("nvarchar(max)");
        builder.Property(item => item.Amount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.TipAmount).HasPrecision(19, 4).IsRequired();

        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.Payments)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PaymentMethodCatalog>()
            .WithMany()
            .HasForeignKey(item => item.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ParentPayment)
            .WithMany(item => item.Reversals)
            .HasForeignKey(item => new { item.ParentPaymentId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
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
                "ck_invoice_payments_tip",
                "[tip_amount] >= 0 AND ([direction] = 'PAYMENT' OR [tip_amount] = 0)");
            table.HasCheckConstraint(
                "ck_invoice_payments_parent",
                "([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL) OR ([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_invoice_payments_refund_reason",
                "[direction] <> 'REFUND' OR ([reason] IS NOT NULL AND LEN(LTRIM(RTRIM([reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_invoice_payments_failure_reason",
                "[status] <> 'FAILED' OR ([failure_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([failure_reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_invoice_payments_settled",
                "([status] = 'SUCCEEDED' AND [settled_at_utc] IS NOT NULL) OR ([status] <> 'SUCCEEDED' AND [settled_at_utc] IS NULL)");
        });
    }
}

internal sealed class InvoiceStatusHistoryConfiguration
    : IEntityTypeConfiguration<InvoiceStatusHistory>
{
    public void Configure(EntityTypeBuilder<InvoiceStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.ChangedAtUtc });
        builder.Property(item => item.FromStatus).HasMaxLength(30);
        builder.Property(item => item.ToStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_status_history_from_status",
                "[from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','PAID','VOIDED')");
            table.HasCheckConstraint(
                "ck_invoice_status_history_to_status",
                "[to_status] IN ('DRAFT','POSTED','PAID','VOIDED')");
        });
    }
}
