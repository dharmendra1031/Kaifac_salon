using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ConfigureMasterEntity();

        builder.HasIndex(item => new { item.SalonId, item.Code })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.MobileNormalized })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.FullName });
        builder.HasIndex(item => new { item.SalonId, item.EmailNormalized });
        builder.HasIndex(item => new { item.SalonId, item.DateOfBirth });
        builder.HasIndex(item => new { item.SalonId, item.LastVisitAtUtc });

        builder.Property(item => item.Code).HasMaxLength(50).IsRequired();
        builder.Property(item => item.FullName).HasMaxLength(160).IsRequired();
        builder.Property(item => item.PhotoUrl).HasMaxLength(500);
        builder.Property(item => item.MobileNormalized).HasMaxLength(30).IsRequired();
        builder.Property(item => item.WhatsAppNormalized).HasMaxLength(30);
        builder.Property(item => item.EmailNormalized).HasMaxLength(254);
        builder.Property(item => item.Gender).HasMaxLength(30);
        builder.Property(item => item.PreferredLanguageCode).HasMaxLength(10);
        builder.Property(item => item.AddressLine1).HasMaxLength(250);
        builder.Property(item => item.AddressLine2).HasMaxLength(250);
        builder.Property(item => item.Locality).HasMaxLength(120);
        builder.Property(item => item.AdministrativeArea).HasMaxLength(120);
        builder.Property(item => item.PostalCode).HasMaxLength(30);
        builder.Property(item => item.Notes).HasMaxLength(2000);

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_customers_gender",
                "[gender] IS NULL OR [gender] IN ('MALE', 'FEMALE', 'OTHER', 'PREFER_NOT_TO_SAY')");
            table.HasCheckConstraint(
                "ck_customers_mobile_normalized",
                "LEN([mobile_normalized]) BETWEEN 1 AND 30 AND [mobile_normalized] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'");
            table.HasCheckConstraint(
                "ck_customers_whatsapp_normalized",
                "[whats_app_normalized] IS NULL OR (LEN([whats_app_normalized]) BETWEEN 1 AND 30 AND [whats_app_normalized] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%')");
        });
    }
}
