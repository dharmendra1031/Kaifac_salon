using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class CustomerNotificationConfiguration
    : IEntityTypeConfiguration<CustomerNotification>
{
    public void Configure(EntityTypeBuilder<CustomerNotification> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.Property(item => item.Type).HasMaxLength(50).IsRequired();
        builder.Property(item => item.Title).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Message).HasMaxLength(1000).IsRequired();
        builder.Property(item => item.ActionType).HasMaxLength(50);
        builder.Property(item => item.ActionReferenceId).HasMaxLength(100);
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.OccurredAtUtc });
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.ReadAtUtc });
        builder.HasOne(item => item.Customer).WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerDeviceRegistrationConfiguration
    : IEntityTypeConfiguration<CustomerDeviceRegistration>
{
    public void Configure(EntityTypeBuilder<CustomerDeviceRegistration> builder)
    {
        builder.ConfigureMasterEntity();
        builder.Property(item => item.InstallationId).HasMaxLength(160).IsRequired();
        builder.Property(item => item.Platform).HasMaxLength(30).IsRequired();
        builder.Property(item => item.PushToken).HasMaxLength(500).IsRequired();
        builder.Property(item => item.AppVersion).HasMaxLength(50);
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.InstallationId }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.PushToken });
        builder.HasOne(item => item.Customer).WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerPasswordResetChallengeConfiguration
    : IEntityTypeConfiguration<CustomerPasswordResetChallenge>
{
    public void Configure(EntityTypeBuilder<CustomerPasswordResetChallenge> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.Property(item => item.LoginNormalized).HasMaxLength(255).IsRequired();
        builder.Property(item => item.CodeHash).HasMaxLength(64).IsRequired();
        builder.Property(item => item.ResetTokenHash).HasMaxLength(64);
        builder.HasIndex(item => new { item.SalonId, item.LoginNormalized, item.CreatedAtUtc });
        builder.HasIndex(item => new { item.UserId, item.ExpiresAtUtc });
        builder.HasOne(item => item.User).WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerSignupChallengeConfiguration
    : IEntityTypeConfiguration<CustomerSignupChallenge>
{
    public void Configure(EntityTypeBuilder<CustomerSignupChallenge> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.Property(item => item.MobileNormalized).HasMaxLength(30).IsRequired();
        builder.Property(item => item.CodeHash).HasMaxLength(64).IsRequired();
        builder.Property(item => item.RegistrationTokenHash).HasMaxLength(64);
        builder.HasIndex(item => new { item.SalonId, item.MobileNormalized, item.CreatedAtUtc });
        builder.HasIndex(item => new { item.SalonId, item.MobileNormalized })
            .HasFilter("[consumed_at_utc] IS NULL AND [revoked_at_utc] IS NULL");
        builder.HasOne(item => item.Salon).WithMany()
            .HasForeignKey(item => item.SalonId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.DefaultBranch).WithMany()
            .HasForeignKey(item => new { item.DefaultBranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerAppointmentReviewConfiguration
    : IEntityTypeConfiguration<CustomerAppointmentReview>
{
    public void Configure(EntityTypeBuilder<CustomerAppointmentReview> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.Property(item => item.Comment).HasMaxLength(2000);
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.AppointmentId }).IsUnique();
        builder.ToTable("customer_appointment_reviews", table =>
            table.HasCheckConstraint("CK_customer_appointment_reviews_rating", "[rating] >= 1 AND [rating] <= 5"));
        builder.HasOne(item => item.Customer).WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Appointment).WithMany()
            .HasForeignKey(item => item.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerFavouriteConfiguration
    : IEntityTypeConfiguration<CustomerFavourite>
{
    public void Configure(EntityTypeBuilder<CustomerFavourite> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.Property(item => item.TargetType).HasMaxLength(20).IsRequired();
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.TargetType, item.TargetId }).IsUnique();
        builder.ToTable("customer_favourites", table =>
            table.HasCheckConstraint("CK_customer_favourites_target_type", "[target_type] IN ('SERVICE','EMPLOYEE')"));
        builder.HasOne(item => item.Customer).WithMany()
            .HasForeignKey(item => new { item.CustomerId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerOfferConfiguration : IEntityTypeConfiguration<CustomerOffer>
{
    public void Configure(EntityTypeBuilder<CustomerOffer> builder)
    {
        builder.ConfigureMasterEntity();
        builder.Property(item => item.Code).HasMaxLength(50).IsRequired();
        builder.Property(item => item.NameEnglish).HasMaxLength(200).IsRequired();
        builder.Property(item => item.NameArabic).HasMaxLength(200).IsRequired();
        builder.Property(item => item.DescriptionEnglish).HasMaxLength(1000);
        builder.Property(item => item.DescriptionArabic).HasMaxLength(1000);
        builder.Property(item => item.DiscountType).HasMaxLength(20).IsRequired();
        builder.Property(item => item.DiscountValue).HasPrecision(18, 3);
        builder.Property(item => item.MaximumDiscount).HasPrecision(18, 3);
        builder.Property(item => item.MinimumSpend).HasPrecision(18, 3);
        builder.HasIndex(item => new { item.SalonId, item.Code }).IsUnique();
        builder.ToTable("customer_offers", table =>
            table.HasCheckConstraint("CK_customer_offers_discount_type", "[discount_type] IN ('PERCENTAGE','FIXED')"));
    }
}

internal sealed class CustomerOfferBranchConfiguration : IEntityTypeConfiguration<CustomerOfferBranch>
{
    public void Configure(EntityTypeBuilder<CustomerOfferBranch> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.OfferId, item.BranchId }).IsUnique();
        builder.HasOne(item => item.Offer).WithMany(item => item.Branches)
            .HasForeignKey(item => item.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Branch).WithMany()
            .HasForeignKey(item => item.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerOfferServiceConfiguration : IEntityTypeConfiguration<CustomerOfferService>
{
    public void Configure(EntityTypeBuilder<CustomerOfferService> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.OfferId, item.ServiceId }).IsUnique();
        builder.HasOne(item => item.Offer).WithMany(item => item.Services)
            .HasForeignKey(item => item.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Service).WithMany()
            .HasForeignKey(item => item.ServiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerOfferRedemptionConfiguration
    : IEntityTypeConfiguration<CustomerOfferRedemption>
{
    public void Configure(EntityTypeBuilder<CustomerOfferRedemption> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.Property(item => item.EligibleSubtotalSnapshot).HasPrecision(18, 3);
        builder.Property(item => item.DiscountAmountSnapshot).HasPrecision(18, 3);
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.OfferId, item.RedeemedAtUtc });
        builder.HasIndex(item => item.InvoiceId).IsUnique().HasFilter("[invoice_id] IS NOT NULL");
        builder.HasOne<CustomerOffer>().WithMany().HasForeignKey(item => item.OfferId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany().HasForeignKey(item => item.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(item => item.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
