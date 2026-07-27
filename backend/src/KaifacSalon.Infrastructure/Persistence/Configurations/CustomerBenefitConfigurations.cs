using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class MembershipPlanConfiguration
    : IEntityTypeConfiguration<MembershipPlan>
{
    public void Configure(EntityTypeBuilder<MembershipPlan> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.Code })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.DisplayOrder, item.NameEnglish });

        builder.Property(item => item.Code).HasMaxLength(50).IsRequired();
        builder.Property(item => item.NameEnglish).HasMaxLength(160).IsRequired();
        builder.Property(item => item.NameArabic).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ArtworkUrl).HasMaxLength(500);
        builder.Property(item => item.DescriptionEnglish).HasMaxLength(1000);
        builder.Property(item => item.DescriptionArabic).HasMaxLength(1000);
        builder.Property(item => item.Price).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.DiscountPercentage).HasPrecision(7, 4).IsRequired();

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_membership_plans_price", "[price] >= 0");
            table.HasCheckConstraint(
                "ck_membership_plans_validity_days",
                "[validity_days] BETWEEN 1 AND 3650");
            table.HasCheckConstraint(
                "ck_membership_plans_discount",
                "[discount_percentage] BETWEEN 0 AND 100");
            table.HasCheckConstraint(
                "ck_membership_plans_display_order",
                "[display_order] BETWEEN 0 AND 9999");
        });
    }
}

internal sealed class BranchMembershipPlanConfiguration
    : IEntityTypeConfiguration<BranchMembershipPlan>
{
    public void Configure(EntityTypeBuilder<BranchMembershipPlan> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new
            {
                item.SalonId,
                item.BranchId,
                item.MembershipPlanId
            })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.Property(item => item.OverridePrice).HasPrecision(19, 4);

        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.MembershipPlan)
            .WithMany(item => item.BranchAvailability)
            .HasForeignKey(item => new { item.MembershipPlanId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
            table.HasCheckConstraint(
                "ck_branch_membership_plans_price",
                "[override_price] IS NULL OR [override_price] >= 0"));
    }
}
