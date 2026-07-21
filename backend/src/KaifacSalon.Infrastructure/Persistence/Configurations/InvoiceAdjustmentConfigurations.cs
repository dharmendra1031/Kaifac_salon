using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceAdjustmentConfiguration : IEntityTypeConfiguration<InvoiceAdjustment>
{
    public void Configure(EntityTypeBuilder<InvoiceAdjustment> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.InvoiceId });
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.DisplayOrder }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.MembershipSubscriptionId });
        builder.HasIndex(item => new { item.SalonId, item.LoyaltyTransactionId });
        builder.HasIndex(item => new { item.SalonId, item.CustomerPackageId });

        builder.Property(item => item.Scope).HasMaxLength(20).IsRequired();
        builder.Property(item => item.AdjustmentType).HasMaxLength(40).IsRequired();
        builder.Property(item => item.CalculationMethod).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.RequestedValue));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.CalculatedAmount));
        builder.Property(item => item.LoyaltyConversionRateSnapshot).HasPrecision(19, 8);
        PosConfigurationHelpers.ConfigureOptionalQuantity(builder.Property(item => item.PackageCoveredQuantitySnapshot));

        builder.HasOne(item => item.Invoice)
            .WithMany(item => item.Adjustments)
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InvoiceLine)
            .WithMany(item => item.LineAdjustments)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.MembershipSubscription)
            .WithMany()
            .HasForeignKey(item => new { item.MembershipSubscriptionId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.LoyaltyTransaction)
            .WithMany()
            .HasForeignKey(item => new { item.LoyaltyTransactionId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.CustomerPackage)
            .WithMany()
            .HasForeignKey(item => new { item.CustomerPackageId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_adjustments_scope",
                "([scope] = 'LINE' AND [invoice_line_id] IS NOT NULL) OR ([scope] = 'INVOICE' AND [invoice_line_id] IS NULL)");
            table.HasCheckConstraint(
                "ck_invoice_adjustments_type",
                "[adjustment_type] IN ('MANUAL_DISCOUNT','MEMBERSHIP_DISCOUNT','LOYALTY_REDEMPTION','PACKAGE_CREDIT')");
            table.HasCheckConstraint(
                "ck_invoice_adjustments_calculation_method",
                "[calculation_method] IN ('AMOUNT','PERCENTAGE')");
            table.HasCheckConstraint(
                "ck_invoice_adjustments_values",
                "[requested_value] >= 0 AND [calculated_amount] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100)");
            table.HasCheckConstraint(
                "ck_invoice_adjustments_source",
                "([adjustment_type] = 'MANUAL_DISCOUNT' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NULL) OR " +
                "([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [membership_subscription_id] IS NOT NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NULL) OR " +
                "([adjustment_type] = 'LOYALTY_REDEMPTION' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NOT NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NOT NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] IS NOT NULL AND [loyalty_conversion_rate_snapshot] > 0) OR " +
                "([adjustment_type] = 'PACKAGE_CREDIT' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NOT NULL AND [package_covered_quantity_snapshot] IS NOT NULL AND [package_covered_quantity_snapshot] > 0)");
            table.HasCheckConstraint(
                "ck_invoice_adjustments_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class InvoiceAdjustmentAllocationConfiguration : IEntityTypeConfiguration<InvoiceAdjustmentAllocation>
{
    public void Configure(EntityTypeBuilder<InvoiceAdjustmentAllocation> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.InvoiceId,
            item.InvoiceAdjustmentId,
            item.InvoiceLineId
        }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceId, item.InvoiceLineId });
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.AllocatedAmount));

        builder.HasOne(item => item.Invoice)
            .WithMany()
            .HasForeignKey(item => new { item.InvoiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InvoiceAdjustment)
            .WithMany(item => item.Allocations)
            .HasForeignKey(item => new { item.InvoiceAdjustmentId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.InvoiceLine)
            .WithMany(item => item.AdjustmentAllocations)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_adjustment_allocations_amount",
                "[allocated_amount] >= 0");
            table.HasCheckConstraint(
                "ck_invoice_adjustment_allocations_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class InvoiceLineEmployeeConfiguration : IEntityTypeConfiguration<InvoiceLineEmployee>
{
    public void Configure(EntityTypeBuilder<InvoiceLineEmployee> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceLineId, item.EmployeeId }).IsUnique();
        builder.HasIndex(item => new { item.InvoiceLineId, item.IsPrimary })
            .IsUnique()
            .HasFilter("[is_primary] = 1");
        builder.Property(item => item.EmployeeCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.EmployeeNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.EmployeeNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ContributionMethod).HasMaxLength(30).IsRequired();
        builder.Property(item => item.ContributionValue).HasPrecision(9, 4);

        builder.HasOne(item => item.InvoiceLine)
            .WithMany(item => item.Employees)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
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
                "[contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')");
            table.HasCheckConstraint(
                "ck_invoice_line_employees_contribution_value",
                "[contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100");
            table.HasCheckConstraint(
                "ck_invoice_line_employees_percentage_required",
                "[contribution_method] <> 'PERCENTAGE' OR [contribution_value] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_invoice_line_employees_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class InvoiceLineTaxComponentConfiguration : IEntityTypeConfiguration<InvoiceLineTaxComponent>
{
    public void Configure(EntityTypeBuilder<InvoiceLineTaxComponent> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.SalonId, item.InvoiceLineId, item.TaxCodeSnapshot }).IsUnique();
        builder.Property(item => item.TaxCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.TaxNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.TaxNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.RatePercentageSnapshot).HasPrecision(9, 6).IsRequired();
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.TaxableAmount));
        PosConfigurationHelpers.ConfigureMoney(builder.Property(item => item.TaxAmount));

        builder.HasOne(item => item.InvoiceLine)
            .WithMany(item => item.TaxComponents)
            .HasForeignKey(item => new { item.InvoiceLineId, item.SalonId, item.InvoiceId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.InvoiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.TaxScheme)
            .WithMany()
            .HasForeignKey(item => new { item.TaxSchemeId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.TaxComponent)
            .WithMany()
            .HasForeignKey(item => new { item.TaxComponentId, item.TaxSchemeId })
            .HasPrincipalKey(item => new { item.Id, item.TaxSchemeId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_invoice_line_tax_components_sources",
                "([tax_scheme_id] IS NULL AND [tax_component_id] IS NULL) OR ([tax_scheme_id] IS NOT NULL AND [tax_component_id] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_invoice_line_tax_components_values",
                "[rate_percentage_snapshot] BETWEEN 0 AND 100 AND [taxable_amount] >= 0 AND [tax_amount] >= 0");
            table.HasCheckConstraint(
                "ck_invoice_line_tax_components_order",
                "[calculation_order] BETWEEN 0 AND 9999 AND [display_order] BETWEEN 0 AND 9999");
        });
    }
}
