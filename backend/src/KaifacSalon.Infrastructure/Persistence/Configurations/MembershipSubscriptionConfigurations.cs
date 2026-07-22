using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class CustomerMembershipKeyConfiguration
    : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder) =>
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
}

internal sealed class MembershipSubscriptionConfiguration
    : IEntityTypeConfiguration<MembershipSubscription>
{
    public void Configure(EntityTypeBuilder<MembershipSubscription> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.CustomerId, item.MembershipPlanId });

        builder.HasIndex(item => new
        {
            item.SalonId,
            item.CustomerId,
            item.StartDate,
            item.ExpiryDate
        });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.PurchaseBranchId,
            item.PurchaseDate
        });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.MembershipPlanId,
            item.PurchaseDate
        });
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.RenewedFromSubscriptionId
        })
            .IsUnique()
            .HasFilter("[renewed_from_subscription_id] IS NOT NULL");
        builder.HasIndex(item => new { item.SalonId, item.PurchaseInvoiceLineId })
            .IsUnique()
            .HasFilter("[purchase_invoice_line_id] IS NOT NULL");

        builder.Property(item => item.PlanCodeSnapshot)
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(item => item.PlanNameEnglishSnapshot)
            .HasMaxLength(160)
            .IsRequired();
        builder.Property(item => item.PlanNameArabicSnapshot)
            .HasMaxLength(160)
            .IsRequired();
        builder.Property(item => item.PlanPriceSnapshot)
            .HasPrecision(19, 4)
            .IsRequired();
        builder.Property(item => item.PurchasedPrice)
            .HasPrecision(19, 4)
            .IsRequired();
        builder.Property(item => item.PaidAmount)
            .HasPrecision(19, 4)
            .IsRequired();
        builder.Property(item => item.DiscountPercentageSnapshot)
            .HasPrecision(7, 4)
            .IsRequired();
        builder.Property(item => item.CancellationReason).HasMaxLength(500);
        builder.Property(item => item.PurchaseInvoiceLineType).HasMaxLength(30);

        builder.HasOne(item => item.Customer)
            .WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.MembershipPlan)
            .WithMany()
            .HasForeignKey(item => new { item.MembershipPlanId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PurchaseBranch)
            .WithMany()
            .HasForeignKey(item => new { item.PurchaseBranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.RenewedFromSubscription)
            .WithMany(item => item.Renewals)
            .HasForeignKey(item => new
            {
                item.RenewedFromSubscriptionId,
                item.SalonId,
                item.CustomerId,
                item.MembershipPlanId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.CustomerId, item.MembershipPlanId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PurchaseInvoice)
            .WithMany()
            .HasForeignKey(item => new
            {
                item.PurchaseInvoiceId,
                item.SalonId,
                item.PurchaseBranchId
            })
            .HasPrincipalKey(item => new { item.Id, item.SalonId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PurchaseInvoiceLine)
            .WithMany()
            .HasForeignKey(item => new
            {
                item.PurchaseInvoiceLineId,
                item.SalonId,
                item.PurchaseInvoiceId,
                item.PurchaseInvoiceLineType,
                item.MembershipPlanId
            })
            .HasPrincipalKey(item => new
            {
                item.Id,
                item.SalonId,
                item.InvoiceId,
                item.LineType,
                item.ItemReferenceId
            })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_membership_subscriptions_plan_price",
                "[plan_price_snapshot] >= 0");
            table.HasCheckConstraint(
                "ck_membership_subscriptions_purchased_price",
                "[purchased_price] >= 0");
            table.HasCheckConstraint(
                "ck_membership_subscriptions_paid_amount",
                "[paid_amount] = [purchased_price]");
            table.HasCheckConstraint(
                "ck_membership_subscriptions_validity_days",
                "[validity_days_snapshot] BETWEEN 1 AND 3650");
            table.HasCheckConstraint(
                "ck_membership_subscriptions_discount",
                "[discount_percentage_snapshot] BETWEEN 0 AND 100");
            table.HasCheckConstraint(
                "ck_membership_subscriptions_dates",
                "[purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]");
            table.HasCheckConstraint(
                "ck_membership_subscriptions_cancellation",
                "([cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL) OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_membership_subscriptions_purchase_source",
                "([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL AND [purchase_invoice_line_type] IS NULL) OR ([purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL AND [purchase_invoice_line_type] IS NOT NULL AND [purchase_invoice_line_type] = 'MEMBERSHIP')");
        });
    }
}
