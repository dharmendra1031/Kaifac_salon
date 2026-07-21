using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class SalonInvoiceConfiguration : IEntityTypeConfiguration<SalonInvoice>
{
    public void Configure(EntityTypeBuilder<SalonInvoice> b)
    {
        b.ConfigureAuditableEntity();
        b.HasAlternateKey(x => new { x.Id, x.SalonId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.BranchId });
        b.HasIndex(x => new { x.SalonId, x.InvoiceNumber }).IsUnique().HasFilter("[invoice_number] IS NOT NULL");
        b.HasIndex(x => new { x.SalonId, x.CompletionIdempotencyKey }).IsUnique().HasFilter("[completion_idempotency_key] IS NOT NULL");
        b.HasIndex(x => new { x.SalonId, x.AppointmentId }).IsUnique().HasFilter("[appointment_id] IS NOT NULL AND [status] <> 'VOIDED'");
        b.HasIndex(x => new { x.SalonId, x.BranchId, x.LocalBusinessDate, x.Status });
        b.HasIndex(x => new { x.SalonId, x.CustomerId, x.LocalBusinessDate });
        b.HasIndex(x => new { x.SalonId, x.BranchId, x.SettlementStatus, x.LocalBusinessDate });
        PosMap.Strings(b, (x => x.InvoiceNumber, 60), (x => x.Source, 20),
            (x => x.CompletionIdempotencyKey, 100), (x => x.CompletionRequestHash, 64),
            (x => x.CountryCodeSnapshot, 2), (x => x.CurrencyCodeSnapshot, 3),
            (x => x.TimeZoneIdSnapshot, 100), (x => x.CustomerCodeSnapshot, 50),
            (x => x.CustomerNameSnapshot, 200), (x => x.CustomerMobileSnapshot, 30),
            (x => x.GuestName, 200), (x => x.GuestMobileNormalized, 30),
            (x => x.Status, 30), (x => x.SettlementStatus, 30), (x => x.Notes, 2000),
            (x => x.VoidReason, 1000));
        PosMap.Money(b, x => x.GrossAmount, x => x.LineAdjustmentAmount, x => x.InvoiceAdjustmentAmount,
            x => x.TaxableAmount, x => x.TaxAmount, x => x.RoundingAmount, x => x.GrandTotalAmount,
            x => x.PaidAmount, x => x.RefundedAmount, x => x.BalanceDueAmount);
        b.HasOne(x => x.Salon).WithMany().HasForeignKey(x => x.SalonId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Branch).WithMany().HasForeignKey(x => new { x.BranchId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Appointment).WithMany()
            .HasForeignKey(x => new { x.AppointmentId, x.SalonId, x.BranchId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => new { x.CustomerId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_salon_invoices_source", "[source] IN ('POS','APPOINTMENT')");
            t.HasCheckConstraint("ck_salon_invoices_status", "[status] IN ('DRAFT','POSTED','VOIDED')");
            t.HasCheckConstraint("ck_salon_invoices_settlement", "[settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')");
            t.HasCheckConstraint("ck_salon_invoices_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
            t.HasCheckConstraint("ck_salon_invoices_nonnegative_totals", "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND [taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 AND [refunded_amount] >= 0 AND [refunded_amount] <= [paid_amount] AND [balance_due_amount] >= 0");
            t.HasCheckConstraint("ck_salon_invoices_balance", "[balance_due_amount] = [grand_total_amount] - [paid_amount]");
            t.HasCheckConstraint("ck_salon_invoices_completion_idempotency", "([completion_idempotency_key] IS NULL AND [completion_request_hash] IS NULL) OR ([completion_idempotency_key] IS NOT NULL AND [completion_request_hash] IS NOT NULL)");
            t.HasCheckConstraint("ck_salon_invoices_posted_identity", "[status] = 'DRAFT' OR ([customer_id] IS NOT NULL AND [customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL AND [guest_name] IS NULL AND [guest_mobile_normalized] IS NULL) OR ([customer_id] IS NULL AND [customer_code_snapshot] IS NULL AND [customer_name_snapshot] IS NULL AND [customer_mobile_snapshot] IS NULL AND [guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
            t.HasCheckConstraint("ck_salon_invoices_posting", "[status] = 'DRAFT' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL)");
            t.HasCheckConstraint("ck_salon_invoices_draft_state", "[status] <> 'DRAFT' OR ([settlement_status] = 'UNPAID' AND [invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount] = 0 AND [refunded_amount] = 0)");
            t.HasCheckConstraint("ck_salon_invoices_settled_posting", "[status] = 'DRAFT' OR ([paid_amount] = [grand_total_amount] AND [balance_due_amount] = 0)");
            t.HasCheckConstraint("ck_salon_invoices_settlement_amounts", "([status] = 'DRAFT' AND [settlement_status] = 'UNPAID') OR ([status] = 'POSTED' AND (([settlement_status] = 'PAID' AND [refunded_amount] = 0) OR ([settlement_status] = 'PARTIALLY_REFUNDED' AND [refunded_amount] > 0 AND [refunded_amount] < [paid_amount]) OR ([settlement_status] = 'REFUNDED' AND [paid_amount] > 0 AND [refunded_amount] = [paid_amount]))) OR ([status] = 'VOIDED' AND [settlement_status] = 'REFUNDED' AND [refunded_amount] = [paid_amount])");
            t.HasCheckConstraint("ck_salon_invoices_void_state", "([status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([void_reason]))) > 0 AND [settlement_status] = 'REFUNDED' AND [refunded_amount] = [paid_amount]) OR ([status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)");
        });
    }
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> b)
    {
        b.ConfigureAuditableEntity();
        b.HasAlternateKey(x => new { x.Id, x.SalonId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.InvoiceId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.InvoiceId, x.LineType });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.InvoiceId, x.LineType, x.ItemReferenceId });
        b.HasIndex(x => new { x.SalonId, x.InvoiceId, x.DisplayOrder }).IsUnique();
        PosMap.Strings(b, (x => x.LineType, 30), (x => x.ItemCodeSnapshot, 50),
            (x => x.ItemNameEnglishSnapshot, 200), (x => x.ItemNameArabicSnapshot, 200),
            (x => x.UnitOfMeasureSnapshot, 30), (x => x.PriceOverrideReason, 1000), (x => x.Notes, 1000));
        PosMap.Money(b, x => x.CatalogUnitPriceSnapshot, x => x.ChargedUnitPriceSnapshot,
            x => x.GrossAmount, x => x.LineAdjustmentAmount, x => x.AllocatedInvoiceAdjustmentAmount,
            x => x.DiscountedAmount, x => x.TaxableBaseAmount, x => x.TaxAmount, x => x.LineTotalAmount);
        PosMap.OptionalMoney(b, x => x.ProductUnitCostSnapshot, x => x.ProductTotalCostSnapshot);
        b.Property(x => x.Quantity).HasPrecision(19, 4);
        b.HasOne(x => x.Invoice).WithMany(x => x.Lines).HasForeignKey(x => new { x.InvoiceId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => new { x.ServiceId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => new { x.ProductId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.MembershipPlan).WithMany().HasForeignKey(x => new { x.MembershipPlanId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ServicePackage).WithMany().HasForeignKey(x => new { x.ServicePackageId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.AppointmentService).WithMany()
            .HasForeignKey(x => new { x.AppointmentServiceId, x.SalonId, x.AppointmentId, x.ItemReferenceId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.AppointmentId, x.ServiceId })
            .OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_invoice_lines_type", "[line_type] IN ('SERVICE','PRODUCT','MEMBERSHIP','PACKAGE')");
            t.HasCheckConstraint("ck_invoice_lines_reference", "([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL)");
            t.HasCheckConstraint("ck_invoice_lines_item_identity", "([line_type] = 'SERVICE' AND [item_reference_id] = [service_id]) OR ([line_type] = 'PRODUCT' AND [item_reference_id] = [product_id]) OR ([line_type] = 'MEMBERSHIP' AND [item_reference_id] = [membership_plan_id]) OR ([line_type] = 'PACKAGE' AND [item_reference_id] = [service_package_id])");
            t.HasCheckConstraint("ck_invoice_lines_quantity", "[quantity] > 0 AND ([line_type] NOT IN ('MEMBERSHIP','PACKAGE') OR [quantity] = 1)");
            t.HasCheckConstraint("ck_invoice_lines_amounts", "[catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0 AND [gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND [discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0");
            t.HasCheckConstraint("ck_invoice_lines_product_cost", "([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL) OR ([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL)");
            t.HasCheckConstraint("ck_invoice_lines_product_cost_amounts", "[product_unit_cost_snapshot] IS NULL OR ([product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] >= 0)");
            t.HasCheckConstraint("ck_invoice_lines_appointment_service", "([appointment_service_id] IS NULL AND [appointment_id] IS NULL) OR ([appointment_service_id] IS NOT NULL AND [appointment_id] IS NOT NULL AND [line_type] = 'SERVICE')");
        });
    }
}

internal sealed class InvoiceAdjustmentConfiguration : IEntityTypeConfiguration<InvoiceAdjustment>
{
    public void Configure(EntityTypeBuilder<InvoiceAdjustment> b)
    {
        b.ConfigureEntity();
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.InvoiceId });
        b.HasAlternateKey(x => new { x.Id, x.SalonId, x.InvoiceId, x.Scope });
        b.HasIndex(x => new { x.SalonId, x.InvoiceId, x.DisplayOrder }).IsUnique();
        PosMap.Strings(b, (x => x.Scope, 20), (x => x.AdjustmentType, 40), (x => x.CalculationMethod, 20), (x => x.Reason, 1000));
        PosMap.Money(b, x => x.RequestedValue, x => x.CalculatedAmount);
        PosMap.OptionalMoney(b, x => x.LoyaltyConversionRateSnapshot, x => x.PackageCoveredQuantitySnapshot);
        b.HasOne(x => x.Invoice).WithMany(x => x.Adjustments).HasForeignKey(x => new { x.InvoiceId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InvoiceLine).WithMany(x => x.LineAdjustments).HasForeignKey(x => new { x.InvoiceLineId, x.SalonId, x.InvoiceId }).HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.MembershipSubscription).WithMany().HasForeignKey(x => new { x.MembershipSubscriptionId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.LoyaltyTransaction).WithMany().HasForeignKey(x => new { x.LoyaltyTransactionId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CustomerPackage).WithMany().HasForeignKey(x => new { x.CustomerPackageId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_invoice_adjustments_scope", "([scope] = 'LINE' AND [invoice_line_id] IS NOT NULL) OR ([scope] = 'INVOICE' AND [invoice_line_id] IS NULL)");
            t.HasCheckConstraint("ck_invoice_adjustments_type", "[adjustment_type] IN ('MANUAL_DISCOUNT','MEMBERSHIP_DISCOUNT','LOYALTY_REDEMPTION','PACKAGE_CREDIT')");
            t.HasCheckConstraint("ck_invoice_adjustments_method", "[calculation_method] IN ('AMOUNT','PERCENTAGE')");
            t.HasCheckConstraint("ck_invoice_adjustments_amount", "[requested_value] >= 0 AND [calculated_amount] >= 0");
            t.HasCheckConstraint("ck_invoice_adjustments_percentage", "[calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100");
            t.HasCheckConstraint("ck_invoice_adjustments_source", "([adjustment_type] = 'MANUAL_DISCOUNT' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [membership_subscription_id] IS NOT NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'LOYALTY_REDEMPTION' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NOT NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NOT NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] IS NOT NULL AND [loyalty_conversion_rate_snapshot] > 0 AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'PACKAGE_CREDIT' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NOT NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] IS NOT NULL AND [package_covered_quantity_snapshot] > 0)");
        });
    }
}

internal sealed class InvoiceAdjustmentAllocationConfiguration : IEntityTypeConfiguration<InvoiceAdjustmentAllocation>
{
    public void Configure(EntityTypeBuilder<InvoiceAdjustmentAllocation> b)
    {
        b.ConfigureEntity();
        b.HasIndex(x => new { x.SalonId, x.InvoiceAdjustmentId, x.InvoiceLineId }).IsUnique();
        b.Property(x => x.AdjustmentScope).HasMaxLength(20).IsRequired();
        b.Property(x => x.AllocatedAmount).HasPrecision(19, 4);
        b.HasOne(x => x.Invoice).WithMany().HasForeignKey(x => new { x.InvoiceId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InvoiceAdjustment).WithMany(x => x.Allocations)
            .HasForeignKey(x => new { x.InvoiceAdjustmentId, x.SalonId, x.InvoiceId, x.AdjustmentScope })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId, x.Scope })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InvoiceLine).WithMany(x => x.AdjustmentAllocations).HasForeignKey(x => new { x.InvoiceLineId, x.SalonId, x.InvoiceId }).HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_invoice_adjustment_allocations_amount", "[allocated_amount] >= 0");
            t.HasCheckConstraint("ck_invoice_adjustment_allocations_scope", "[adjustment_scope] = 'INVOICE'");
        });
    }
}

internal sealed class InvoiceLineEmployeeConfiguration : IEntityTypeConfiguration<InvoiceLineEmployee>
{
    public void Configure(EntityTypeBuilder<InvoiceLineEmployee> b)
    {
        b.ConfigureEntity(); b.HasIndex(x => new { x.SalonId, x.InvoiceLineId, x.EmployeeId }).IsUnique();
        b.HasIndex(x => new { x.SalonId, x.InvoiceLineId, x.IsPrimary }).IsUnique().HasFilter("[is_primary] = 1");
        PosMap.Strings(b, (x => x.InvoiceLineType, 30), (x => x.EmployeeCodeSnapshot, 50), (x => x.EmployeeNameSnapshot, 200), (x => x.ContributionMethod, 30));
        b.Property(x => x.ContributionValue).HasPrecision(7, 4);
        b.HasOne(x => x.InvoiceLine).WithMany(x => x.Employees)
            .HasForeignKey(x => new { x.InvoiceLineId, x.SalonId, x.InvoiceId, x.InvoiceLineType })
            .HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId, x.LineType })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => new { x.EmployeeId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_invoice_line_employees_service_line", "[invoice_line_type] = 'SERVICE'");
            t.HasCheckConstraint("ck_invoice_line_employees_contribution", "([contribution_method] = 'PERCENTAGE' AND [contribution_value] IS NOT NULL AND [contribution_value] BETWEEN 0 AND 100) OR ([contribution_method] IN ('ROLE_BASED','INDIVIDUAL') AND ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100))");
        });
    }
}

internal sealed class InvoiceLineTaxComponentConfiguration : IEntityTypeConfiguration<InvoiceLineTaxComponent>
{
    public void Configure(EntityTypeBuilder<InvoiceLineTaxComponent> b)
    {
        b.ConfigureEntity(); b.HasIndex(x => new { x.SalonId, x.InvoiceLineId, x.ComponentCodeSnapshot }).IsUnique();
        PosMap.Strings(b, (x => x.ComponentCodeSnapshot, 50), (x => x.ComponentNameEnglishSnapshot, 160), (x => x.ComponentNameArabicSnapshot, 160));
        b.Property(x => x.RatePercentageSnapshot).HasPrecision(9, 4); PosMap.Money(b, x => x.TaxableAmount, x => x.TaxAmount);
        b.HasOne(x => x.InvoiceLine).WithMany(x => x.TaxComponents).HasForeignKey(x => new { x.InvoiceLineId, x.SalonId, x.InvoiceId }).HasPrincipalKey(x => new { x.Id, x.SalonId, x.InvoiceId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.TaxScheme).WithMany().HasForeignKey(x => new { x.TaxSchemeId, x.SalonId }).HasPrincipalKey(x => new { x.Id, x.SalonId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.TaxComponent).WithMany()
            .HasForeignKey(x => new { x.TaxComponentId, x.TaxSchemeId })
            .HasPrincipalKey(x => new { x.Id, x.TaxSchemeId })
            .OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("ck_invoice_line_tax_components_amounts", "[rate_percentage_snapshot] BETWEEN 0 AND 100 AND [taxable_amount] >= 0 AND [tax_amount] >= 0"));
        b.ToTable(t => t.HasCheckConstraint("ck_invoice_line_tax_components_source", "([tax_scheme_id] IS NULL AND [tax_component_id] IS NULL) OR ([tax_scheme_id] IS NOT NULL AND [tax_component_id] IS NOT NULL)"));
    }
}

internal static class PosMap
{
    public static void Money<T>(EntityTypeBuilder<T> b, params System.Linq.Expressions.Expression<Func<T, decimal>>[] properties) where T : class
    { foreach (var property in properties) b.Property(property).HasPrecision(19, 4).IsRequired(); }
    public static void OptionalMoney<T>(EntityTypeBuilder<T> b, params System.Linq.Expressions.Expression<Func<T, decimal?>>[] properties) where T : class
    { foreach (var property in properties) b.Property(property).HasPrecision(19, 4); }
    public static void Strings<T>(EntityTypeBuilder<T> b, params (System.Linq.Expressions.Expression<Func<T, string?>> Property, int Length)[] properties) where T : class
    { foreach (var (property, length) in properties) b.Property(property).HasMaxLength(length); }
}
