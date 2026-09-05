using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class SalonInvoiceConfiguration : IEntityTypeConfiguration<SalonInvoice>
{
    public void Configure(EntityTypeBuilder<SalonInvoice> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceNumber }).IsUnique().HasFilter("[invoice_number] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.AppointmentId }).IsUnique()
            .HasFilter("[appointment_id] IS NOT NULL AND [commercial_status] <> 'VOIDED'");
        builder.HasIndex(item => new { item.SalonId, item.CompletionIdempotencyKey }).IsUnique()
            .HasFilter("[completion_idempotency_key] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.LocalBusinessDate, item.Status });
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.LocalBusinessDate });
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.SettlementStatus, item.LocalBusinessDate });

        builder.Property(item => item.PosNo).HasDefaultValue(1).IsRequired();
        builder.Property(item => item.InvoiceNumber).HasMaxLength(60);
        builder.Property(item => item.Source).HasMaxLength(30).IsRequired();
        builder.Property(item => item.CompletionIdempotencyKey).HasMaxLength(160);
        builder.Property(item => item.CompletionRequestHash).HasMaxLength(64);
        builder.Property(item => item.CountryCodeSnapshot).HasMaxLength(2).IsRequired();
        builder.Property(item => item.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.CashierNameSnapshot).HasMaxLength(200);
        builder.Property(item => item.SalonNameSnapshot).HasMaxLength(200);
        builder.Property(item => item.BranchCodeSnapshot).HasMaxLength(50);
        builder.Property(item => item.BranchNameSnapshot).HasMaxLength(200);
        builder.Property(item => item.BranchPhoneSnapshot).HasMaxLength(30);
        builder.Property(item => item.BranchEmailSnapshot).HasMaxLength(320);
        builder.Property(item => item.BranchAddressLine1Snapshot).HasMaxLength(300);
        builder.Property(item => item.BranchAddressLine2Snapshot).HasMaxLength(300);
        builder.Property(item => item.BranchLocalitySnapshot).HasMaxLength(160);
        builder.Property(item => item.BranchAdministrativeAreaSnapshot).HasMaxLength(160);
        builder.Property(item => item.BranchPostalCodeSnapshot).HasMaxLength(30);
        builder.Property(item => item.CustomerCodeSnapshot).HasMaxLength(50);
        builder.Property(item => item.CustomerNameSnapshot).HasMaxLength(200);
        builder.Property(item => item.CustomerMobileSnapshot).HasMaxLength(30);
        builder.Property(item => item.GuestName).HasMaxLength(160);
        builder.Property(item => item.GuestMobileNormalized).HasMaxLength(30);
        builder.Property(item => item.Status).HasColumnName("commercial_status").HasMaxLength(30).IsRequired();
        builder.Property(item => item.SettlementStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Notes).HasMaxLength(2000);
        builder.Property(item => item.VoidReason).HasMaxLength(1000);
        ConfigureMoney(builder, item => item.GrossAmount);
        ConfigureMoney(builder, item => item.LineAdjustmentAmount);
        ConfigureMoney(builder, item => item.InvoiceAdjustmentAmount);
        ConfigureMoney(builder, item => item.TaxableAmount);
        ConfigureMoney(builder, item => item.TaxAmount);
        ConfigureMoney(builder, item => item.RoundingAmount);
        ConfigureMoney(builder, item => item.GrandTotalAmount);
        ConfigureMoney(builder, item => item.PaidAmount);
        ConfigureMoney(builder, item => item.RefundedAmount);
        ConfigureMoney(builder, item => item.BalanceDueAmount);

        builder.HasOne(item => item.Salon).WithMany().HasForeignKey(item => item.SalonId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch).WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Appointment).WithMany()
            .HasForeignKey(item => new { item.AppointmentId, item.SalonId, item.BranchId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Customer).WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_salon_invoices_pos_no", "[pos_no] > 0");
            table.HasCheckConstraint("ck_salon_invoices_source", "[source] IN ('POS','APPOINTMENT')");
            table.HasCheckConstraint("ck_salon_invoices_commercial_status", "[commercial_status] IN ('DRAFT','POSTED','VOIDED')");
            table.HasCheckConstraint("ck_salon_invoices_settlement_status", "[settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')");
            table.HasCheckConstraint("ck_salon_invoices_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            table.HasCheckConstraint("ck_salon_invoices_identity", "[commercial_status] = 'DRAFT' OR [customer_id] IS NOT NULL OR ([guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
            table.HasCheckConstraint("ck_salon_invoices_customer_snapshots", "[customer_id] IS NULL OR ([customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL)");
            table.HasCheckConstraint("ck_salon_invoices_totals_nonnegative", "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND [taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 AND [refunded_amount] >= 0 AND [balance_due_amount] >= 0");
            table.HasCheckConstraint("ck_salon_invoices_adjustment_limits", "[line_adjustment_amount] + [invoice_adjustment_amount] <= [gross_amount]");
            table.HasCheckConstraint("ck_salon_invoices_payment_totals", "[refunded_amount] <= [paid_amount] AND [balance_due_amount] = [grand_total_amount] - [paid_amount]");
            table.HasCheckConstraint(
                "ck_salon_invoices_settlement_totals",
                "([settlement_status] = 'UNPAID' AND [commercial_status] = 'DRAFT' AND [paid_amount] = 0 AND [refunded_amount] = 0) OR " +
                "([settlement_status] = 'PAID' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = 0) OR " +
                "([settlement_status] = 'PARTIALLY_REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] > 0 AND [refunded_amount] < [paid_amount]) OR " +
                "([settlement_status] = 'REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = [paid_amount])");
            table.HasCheckConstraint("ck_salon_invoices_draft_state", "[commercial_status] <> 'DRAFT' OR ([invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount] = 0 AND [refunded_amount] = 0 AND [settlement_status] = 'UNPAID')");
            table.HasCheckConstraint("ck_salon_invoices_posted_state", "[commercial_status] = 'DRAFT' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [balance_due_amount] = 0)");
            table.HasCheckConstraint("ck_salon_invoices_zero_total", "[grand_total_amount] <> 0 OR ([paid_amount] = 0 AND ([commercial_status] = 'DRAFT' OR [settlement_status] = 'PAID'))");
            table.HasCheckConstraint("ck_salon_invoices_void_state", "([commercial_status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL) OR ([commercial_status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)");
            table.HasCheckConstraint("ck_salon_invoices_completion_idempotency", "([completion_idempotency_key] IS NULL AND [completion_request_hash] IS NULL) OR ([completion_idempotency_key] IS NOT NULL AND [completion_request_hash] IS NOT NULL)");
        });
    }

    private static void ConfigureMoney(EntityTypeBuilder<SalonInvoice> builder, System.Linq.Expressions.Expression<Func<SalonInvoice, decimal>> property) =>
        builder.Property(property).HasPrecision(19, 4).IsRequired();
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.DisplayOrder }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.ServiceId });
        builder.HasIndex(item => new { item.SalonId, item.ProductId });
        builder.HasIndex(item => new { item.SalonId, item.MembershipPlanId });
        builder.HasIndex(item => new { item.SalonId, item.ServicePackageId });
        builder.HasIndex(item => new { item.SalonId, item.AppointmentServiceId });

        builder.Property(item => item.LineType).HasMaxLength(30).IsRequired();
        builder.Property(item => item.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ItemNameEnglishSnapshot).HasMaxLength(200).IsRequired();
        builder.Property(item => item.ItemNameArabicSnapshot).HasMaxLength(200).IsRequired();
        builder.Property(item => item.UnitOfMeasureSnapshot).HasMaxLength(30);
        builder.Property(item => item.PriceOverrideReason).HasMaxLength(1000);
        ConfigureMoney(builder, item => item.Quantity);
        ConfigureMoney(builder, item => item.CatalogUnitPriceSnapshot);
        ConfigureMoney(builder, item => item.ChargedUnitPriceSnapshot);
        builder.Property(item => item.ProductUnitCostSnapshot).HasPrecision(19, 4);
        builder.Property(item => item.ProductTotalCostSnapshot).HasPrecision(19, 4);
        ConfigureMoney(builder, item => item.GrossAmount);
        ConfigureMoney(builder, item => item.LineAdjustmentAmount);
        ConfigureMoney(builder, item => item.AllocatedInvoiceAdjustmentAmount);
        ConfigureMoney(builder, item => item.DiscountedAmount);
        ConfigureMoney(builder, item => item.TaxableBaseAmount);
        ConfigureMoney(builder, item => item.TaxAmount);
        ConfigureMoney(builder, item => item.LineTotalAmount);

        builder.HasOne(item => item.Invoice).WithMany(item => item.Lines)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Service).WithMany()
            .HasForeignKey(item => new { item.ServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product).WithMany()
            .HasForeignKey(item => new { item.ProductId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.MembershipPlan).WithMany()
            .HasForeignKey(item => new { item.MembershipPlanId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ServicePackage).WithMany()
            .HasForeignKey(item => new { item.ServicePackageId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.AppointmentService).WithMany()
            .HasForeignKey(item => new { item.AppointmentServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_lines_type", "[line_type] IN ('SERVICE','PRODUCT','MEMBERSHIP','PACKAGE')");
            table.HasCheckConstraint(
                "ck_invoice_lines_catalog_reference",
                "([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR " +
                "([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR " +
                "([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL) OR " +
                "([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL)");
            table.HasCheckConstraint("ck_invoice_lines_quantity", "[quantity] > 0 AND ([line_type] NOT IN ('MEMBERSHIP','PACKAGE') OR [quantity] = 1)");
            table.HasCheckConstraint("ck_invoice_lines_appointment_service", "[appointment_service_id] IS NULL OR [line_type] = 'SERVICE'");
            table.HasCheckConstraint("ck_invoice_lines_cost_snapshots", "([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL AND [product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] = [quantity] * [product_unit_cost_snapshot]) OR ([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL)");
            table.HasCheckConstraint("ck_invoice_lines_money", "[catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0 AND [gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND [discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0");
            table.HasCheckConstraint(
                "ck_invoice_lines_formulas",
                "[gross_amount] = [quantity] * [charged_unit_price_snapshot] AND [discounted_amount] = [gross_amount] - [line_adjustment_amount] - [allocated_invoice_adjustment_amount] AND " +
                "(([prices_include_tax_snapshot] = 1 AND [line_total_amount] = [discounted_amount] AND [taxable_base_amount] = [discounted_amount] - [tax_amount]) OR " +
                "([prices_include_tax_snapshot] = 0 AND [taxable_base_amount] = [discounted_amount] AND [line_total_amount] = [discounted_amount] + [tax_amount]))");
            table.HasCheckConstraint("ck_invoice_lines_price_override_reason", "[catalog_unit_price_snapshot] = [charged_unit_price_snapshot] OR ([price_override_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([price_override_reason]))) > 0)");
            table.HasCheckConstraint("ck_invoice_lines_display_order", "[display_order] BETWEEN 0 AND 9999");
        });
    }

    private static void ConfigureMoney(EntityTypeBuilder<InvoiceLine> builder, System.Linq.Expressions.Expression<Func<InvoiceLine, decimal>> property) =>
        builder.Property(property).HasPrecision(19, 4).IsRequired();
}

internal sealed class InvoiceAdjustmentConfiguration : IEntityTypeConfiguration<InvoiceAdjustment>
{
    public void Configure(EntityTypeBuilder<InvoiceAdjustment> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.DisplayOrder }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceLineId });
        builder.Property(item => item.Scope).HasMaxLength(20).IsRequired();
        builder.Property(item => item.AdjustmentType).HasMaxLength(40).IsRequired();
        builder.Property(item => item.CalculationMethod).HasMaxLength(20).IsRequired();
        builder.Property(item => item.RequestedValue).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.CalculatedAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.LoyaltyConversionRateSnapshot).HasPrecision(19, 4);
        builder.Property(item => item.PackageCoveredQuantitySnapshot).HasPrecision(19, 4);

        builder.HasOne(item => item.Invoice).WithMany(item => item.Adjustments)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId }).HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InvoiceLine).WithMany(item => item.LineAdjustments)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId }).HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.MembershipSubscription).WithMany()
            .HasForeignKey(item => new { item.MembershipSubscriptionId, item.SalonId }).HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.LoyaltyTransaction).WithMany()
            .HasForeignKey(item => new { item.LoyaltyTransactionId, item.SalonId }).HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.CustomerPackage).WithMany()
            .HasForeignKey(item => new { item.CustomerPackageId, item.SalonId }).HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_adjustments_scope", "([scope] = 'LINE' AND [invoice_line_id] IS NOT NULL) OR ([scope] = 'INVOICE' AND [invoice_line_id] IS NULL)");
            table.HasCheckConstraint("ck_invoice_adjustments_type", "[adjustment_type] IN ('MANUAL_DISCOUNT','MEMBERSHIP_DISCOUNT','LOYALTY_REDEMPTION','PACKAGE_CREDIT')");
            table.HasCheckConstraint("ck_invoice_adjustments_method", "[calculation_method] IN ('AMOUNT','PERCENTAGE')");
            table.HasCheckConstraint("ck_invoice_adjustments_values", "[requested_value] >= 0 AND [calculated_amount] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100)");
            table.HasCheckConstraint(
                "ck_invoice_adjustments_source",
                "([adjustment_type] = 'MANUAL_DISCOUNT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR " +
                "([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [source_membership_subscription_id] IS NOT NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR " +
                "([adjustment_type] = 'LOYALTY_REDEMPTION' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NOT NULL AND [source_customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NOT NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] IS NOT NULL AND [loyalty_conversion_rate_snapshot] > 0) OR " +
                "([adjustment_type] = 'PACKAGE_CREDIT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NOT NULL AND [package_covered_quantity_snapshot] IS NOT NULL AND [package_covered_quantity_snapshot] > 0)");
            table.HasCheckConstraint("ck_invoice_adjustments_display_order", "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class InvoiceAdjustmentAllocationConfiguration : IEntityTypeConfiguration<InvoiceAdjustmentAllocation>
{
    public void Configure(EntityTypeBuilder<InvoiceAdjustmentAllocation> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceAdjustmentId, item.InvoiceLineId }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.DisplayOrder });
        builder.Property(item => item.AllocatedAmount).HasPrecision(19, 4).IsRequired();
        builder.HasOne(item => item.Adjustment).WithMany(item => item.Allocations)
            .HasForeignKey(item => new { item.InvoiceAdjustmentId, item.SalonId, item.InvoiceId }).HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InvoiceLine).WithMany(item => item.AdjustmentAllocations)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId }).HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_adjustment_allocations_amount", "[allocated_amount] >= 0");
            table.HasCheckConstraint("ck_invoice_adjustment_allocations_display_order", "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class InvoiceLineEmployeeConfiguration : IEntityTypeConfiguration<InvoiceLineEmployee>
{
    public void Configure(EntityTypeBuilder<InvoiceLineEmployee> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.InvoiceId, item.InvoiceLineId, item.EmployeeId });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceLineId, item.EmployeeId }).IsUnique();
        builder.HasIndex(item => new { item.InvoiceLineId, item.IsPrimary }).IsUnique().HasFilter("[is_primary] = 1");
        builder.Property(item => item.EmployeeCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.EmployeeNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.EmployeeNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ContributionMethod).HasMaxLength(30).IsRequired();
        builder.Property(item => item.ContributionValue).HasPrecision(9, 4);
        builder.HasOne(item => item.InvoiceLine).WithMany(item => item.Employees)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId }).HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Employee).WithMany()
            .HasForeignKey(item => new { item.EmployeeId, item.SalonId }).HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_line_employees_contribution_method", "[contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')");
            table.HasCheckConstraint("ck_invoice_line_employees_contribution_value", "([contribution_method] = 'PERCENTAGE' AND [contribution_value] BETWEEN 0 AND 100) OR ([contribution_method] <> 'PERCENTAGE' AND ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100))");
        });
    }
}

internal sealed class InvoiceLineTaxComponentConfiguration : IEntityTypeConfiguration<InvoiceLineTaxComponent>
{
    public void Configure(EntityTypeBuilder<InvoiceLineTaxComponent> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceLineId, item.ComponentCodeSnapshot }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.DisplayOrder });
        builder.Property(item => item.ComponentCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ComponentNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ComponentNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.TaxRatePercentage).HasPrecision(7, 4).IsRequired();
        builder.Property(item => item.TaxableAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.TaxAmount).HasPrecision(19, 4).IsRequired();
        builder.HasOne(item => item.InvoiceLine).WithMany(item => item.TaxComponents)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId }).HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SourceTaxScheme).WithMany()
            .HasForeignKey(item => new { item.SourceTaxSchemeId, item.SalonId }).HasPrincipalKey(item => new { item.Id, item.SalonId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SourceTaxComponent).WithMany()
            .HasForeignKey(item => new { item.SourceTaxComponentId, item.SourceTaxSchemeId }).HasPrincipalKey(item => new { item.Id, item.TaxSchemeId }).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_line_tax_components_source", "([source_tax_scheme_id] IS NULL AND [source_tax_component_id] IS NULL) OR ([source_tax_scheme_id] IS NOT NULL AND [source_tax_component_id] IS NOT NULL)");
            table.HasCheckConstraint("ck_invoice_line_tax_components_rate", "[tax_rate_percentage] BETWEEN 0 AND 100");
            table.HasCheckConstraint("ck_invoice_line_tax_components_amounts", "[taxable_amount] >= 0 AND [tax_amount] >= 0");
            table.HasCheckConstraint("ck_invoice_line_tax_components_order", "[calculation_order] BETWEEN 0 AND 9999 AND [display_order] BETWEEN 0 AND 9999");
        });
    }
}
