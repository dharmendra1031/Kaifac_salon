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
        builder.HasIndex(item => new { item.SalonId, item.CompletionIdempotencyKey })
            .IsUnique()
            .HasFilter("[completion_idempotency_key] IS NOT NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.LocalBusinessDate,
            item.Status
        });
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.LocalBusinessDate });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.SettlementStatus,
            item.LocalBusinessDate
        });

        builder.Property(item => item.InvoiceNumber).HasMaxLength(60);
        builder.Property(item => item.Source).HasMaxLength(30).IsRequired();
        builder.Property(item => item.CompletionIdempotencyKey).HasMaxLength(160);
        builder.Property(item => item.CompletionRequestHash).HasMaxLength(64);
        builder.Property(item => item.CountryCodeSnapshot).HasMaxLength(2).IsRequired();
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.CustomerCodeSnapshot).HasMaxLength(50);
        builder.Property(item => item.CustomerNameSnapshot).HasMaxLength(200);
        builder.Property(item => item.CustomerMobileSnapshot).HasMaxLength(30);
        builder.Property(item => item.GuestName).HasMaxLength(160);
        builder.Property(item => item.GuestMobileNormalized).HasMaxLength(30);
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.SettlementStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.VoidReason).HasMaxLength(1000);
        builder.Property(item => item.Notes).HasMaxLength(2000);
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.GrossAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.LineAdjustmentAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.InvoiceAdjustmentAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.TaxableAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.TaxAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.RoundingAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.GrandTotalAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.PaidAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.RefundedAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.BalanceDueAmount));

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
            .HasForeignKey(item => new { item.AppointmentId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Customer)
            .WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_salon_invoices_source",
                "[source] IN ('POS','APPOINTMENT')");
            table.HasCheckConstraint(
                "ck_salon_invoices_status",
                "[status] IN ('DRAFT','POSTED','VOIDED')");
            table.HasCheckConstraint(
                "ck_salon_invoices_settlement_status",
                "[settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')");
            table.HasCheckConstraint(
                "ck_salon_invoices_currency_digits",
                "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint(
                "ck_salon_invoices_amounts",
                "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND " +
                "[taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND " +
                "[paid_amount] >= 0 AND [refunded_amount] >= 0 AND [balance_due_amount] >= 0");
            table.HasCheckConstraint(
                "ck_salon_invoices_adjustment_limits",
                "[line_adjustment_amount] <= [gross_amount] AND " +
                "[invoice_adjustment_amount] <= [gross_amount] - [line_adjustment_amount]");
            table.HasCheckConstraint(
                "ck_salon_invoices_payment_totals",
                "[paid_amount] <= [grand_total_amount] AND [refunded_amount] <= [paid_amount] AND " +
                "[balance_due_amount] = [grand_total_amount] - [paid_amount]");
            table.HasCheckConstraint(
                "ck_salon_invoices_draft_settlement",
                "[status] <> 'DRAFT' OR ([settlement_status] = 'UNPAID' AND [paid_amount] = 0 AND [refunded_amount] = 0)");
            table.HasCheckConstraint(
                "ck_salon_invoices_posted",
                "[status] <> 'POSTED' OR ([invoice_number] IS NOT NULL AND LEN(LTRIM(RTRIM([invoice_number]))) > 0 AND " +
                "[posted_at_utc] IS NOT NULL AND [balance_due_amount] = 0 AND [settlement_status] <> 'UNPAID')");
            table.HasCheckConstraint(
                "ck_salon_invoices_voided",
                "[status] <> 'VOIDED' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND " +
                "[voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([void_reason]))) > 0 AND " +
                "[balance_due_amount] = 0)");
            table.HasCheckConstraint(
                "ck_salon_invoices_identity",
                "[status] = 'DRAFT' OR [customer_id] IS NOT NULL OR " +
                "([guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
            table.HasCheckConstraint(
                "ck_salon_invoices_customer_snapshots",
                "[customer_id] IS NULL OR ([customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_salon_invoices_guest_snapshots",
                "[customer_id] IS NOT NULL OR [status] = 'DRAFT' OR ([guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
            table.HasCheckConstraint(
                "ck_salon_invoices_appointment_source",
                "[appointment_id] IS NULL OR [source] = 'APPOINTMENT'");
        });
    }
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.DisplayOrder }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.LineType });
        builder.HasIndex(item => new { item.SalonId, item.ProductId });
        builder.HasIndex(item => new { item.SalonId, item.ServiceId });

        builder.Property(item => item.LineType).HasMaxLength(30).IsRequired();
        builder.Property(item => item.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ItemNameEnglishSnapshot).HasMaxLength(200).IsRequired();
        builder.Property(item => item.ItemNameArabicSnapshot).HasMaxLength(200).IsRequired();
        builder.Property(item => item.UnitOfMeasureSnapshot).HasMaxLength(30).IsRequired();
        builder.Property(item => item.PriceOverrideReason).HasMaxLength(1000);
        builder.Property(item => item.Notes).HasMaxLength(1000);
        PosConfigurationHelpers.ConfigureQuantity(builder.Property(item => item.Quantity));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.CatalogUnitPriceSnapshot));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.ChargedUnitPriceSnapshot));
        PosConfigurationHelpers.ConfigureOptionalMoney(builder.Property(item => item.ProductUnitCostSnapshot));
        PosConfigurationHelpers.ConfigureOptionalMoney(builder.Property(item => item.ProductTotalCostSnapshot));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.GrossAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.LineAdjustmentAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.AllocatedInvoiceAdjustmentAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.DiscountedAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.TaxableBaseAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.TaxAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.LineTotalAmount));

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
        builder.HasOne(item => item.MembershipPlan)
            .WithMany()
            .HasForeignKey(item => new { item.MembershipPlanId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ServicePackage)
            .WithMany()
            .HasForeignKey(item => new { item.ServicePackageId, item.SalonId })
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
                "[line_type] IN ('SERVICE','PRODUCT','MEMBERSHIP','PACKAGE')");
            table.HasCheckConstraint(
                "ck_invoice_lines_reference",
                "([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR " +
                "([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL AND [appointment_service_id] IS NULL) OR " +
                "([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL AND [appointment_service_id] IS NULL) OR " +
                "([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL AND [appointment_service_id] IS NULL)");
            table.HasCheckConstraint(
                "ck_invoice_lines_quantity",
                "[quantity] > 0 AND ([line_type] NOT IN ('MEMBERSHIP','PACKAGE') OR [quantity] = 1)");
            table.HasCheckConstraint(
                "ck_invoice_lines_prices",
                "[catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0");
            table.HasCheckConstraint(
                "ck_invoice_lines_price_override",
                "[catalog_unit_price_snapshot] = [charged_unit_price_snapshot] OR ([price_override_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([price_override_reason]))) > 0)");
            table.HasCheckConstraint(
                "ck_invoice_lines_product_cost",
                "([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL AND " +
                "[product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] = [quantity] * [product_unit_cost_snapshot]) OR " +
                "([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL)");
            table.HasCheckConstraint(
                "ck_invoice_lines_amounts",
                "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND " +
                "[discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0");
            table.HasCheckConstraint(
                "ck_invoice_lines_gross_formula",
                "[gross_amount] = [quantity] * [charged_unit_price_snapshot]");
            table.HasCheckConstraint(
                "ck_invoice_lines_discount_formula",
                "[discounted_amount] = [gross_amount] - [line_adjustment_amount] - [allocated_invoice_adjustment_amount]");
            table.HasCheckConstraint(
                "ck_invoice_lines_tax_formula",
                "([prices_include_tax_snapshot] = 1 AND [line_total_amount] = [discounted_amount] AND [taxable_base_amount] = [discounted_amount] - [tax_amount]) OR " +
                "([prices_include_tax_snapshot] = 0 AND [taxable_base_amount] = [discounted_amount] AND [line_total_amount] = [discounted_amount] + [tax_amount])");
            table.HasCheckConstraint(
                "ck_invoice_lines_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}
