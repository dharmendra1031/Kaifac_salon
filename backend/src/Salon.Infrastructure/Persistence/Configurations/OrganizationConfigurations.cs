using Salon.Domain.Entities;
using SalonEntity = global::Salon.Domain.Entities.Salon;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class CountryProfileConfiguration : IEntityTypeConfiguration<CountryProfile>
{
    public void Configure(EntityTypeBuilder<CountryProfile> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => x.CountryCode).IsUnique();
        builder.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
        builder.Property(x => x.CountryName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.DefaultCurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.DefaultCurrencySymbol).HasMaxLength(12).IsRequired();
        builder.Property(x => x.DefaultTimeZoneId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DefaultLanguageCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.PhoneCountryCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.DateFormat).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TimeFormat).HasMaxLength(40).IsRequired();
        builder.Property(x => x.DefaultTaxSystemCode).HasMaxLength(40);
    }
}

internal sealed class LanguageConfiguration : IEntityTypeConfiguration<Language>
{
    public void Configure(EntityTypeBuilder<Language> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.NativeName).HasMaxLength(80).IsRequired();
    }
}

internal sealed class SalonConfiguration : IEntityTypeConfiguration<SalonEntity>
{
    public void Configure(EntityTypeBuilder<SalonEntity> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.LogoUrl).HasMaxLength(500);
        builder.Property(x => x.BusinessPhone).HasMaxLength(30);
        builder.Property(x => x.BusinessEmail).HasMaxLength(254);
        builder.HasOne(x => x.CountryProfile)
            .WithMany(x => x.Salons)
            .HasForeignKey(x => x.CountryProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Settings)
            .WithOne(x => x.Salon)
            .HasForeignKey<SalonSettings>(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SalonSettingsConfiguration : IEntityTypeConfiguration<SalonSettings>
{
    public void Configure(EntityTypeBuilder<SalonSettings> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => x.SalonId).IsUnique();
        builder.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.CurrencySymbol).HasMaxLength(12).IsRequired();
        builder.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DefaultLanguageCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.DateFormat).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TimeFormat).HasMaxLength(40).IsRequired();
        builder.Property(x => x.InvoiceRoundingMode).HasMaxLength(30).IsRequired();
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_salon_settings_currency_decimal_digits", "[currency_decimal_digits] BETWEEN 0 AND 4");
            table.HasCheckConstraint("ck_salon_settings_rounding_decimal_digits", "[invoice_rounding_decimal_digits] BETWEEN 0 AND 4");
            table.HasCheckConstraint("ck_salon_settings_week_start_day", "[week_start_day] BETWEEN 0 AND 6");
            table.HasCheckConstraint("ck_salon_settings_fiscal_month", "[fiscal_year_start_month] BETWEEN 1 AND 12");
            table.HasCheckConstraint("ck_salon_settings_fiscal_day", "[fiscal_year_start_day] BETWEEN 1 AND 31");
        });
    }
}

internal sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(x => new { x.Id, x.SalonId });
        builder.HasIndex(x => new { x.SalonId, x.Code }).IsUnique();
        builder.HasIndex(x => new { x.SalonId, x.Name })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.PosNo).HasDefaultValue(1).IsRequired();
        builder.Property(x => x.MonthlySalesTarget).HasPrecision(18, 3);
        builder.ToTable(table => table.HasCheckConstraint("ck_branches_pos_no", "[pos_no] > 0"));
        builder.ToTable(table => table.HasCheckConstraint("ck_branches_monthly_sales_target",
            "[monthly_sales_target] IS NULL OR [monthly_sales_target] >= 0"));
        builder.Property(x => x.CoverImageUrl).HasMaxLength(500);
        builder.Property(x => x.GalleryImageUrlsJson).HasMaxLength(4000);
        builder.Property(x => x.Phone).HasMaxLength(30);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.AddressLine1).HasMaxLength(250);
        builder.Property(x => x.AddressLine2).HasMaxLength(250);
        builder.Property(x => x.Locality).HasMaxLength(120);
        builder.Property(x => x.AdministrativeArea).HasMaxLength(120);
        builder.Property(x => x.PostalCode).HasMaxLength(20);
        builder.Property(x => x.CountryCode).HasMaxLength(2);
        builder.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired();
        builder.HasOne(x => x.Salon)
            .WithMany(x => x.Branches)
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Settings)
            .WithOne(x => x.Branch)
            .HasForeignKey<BranchSettings>(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BranchSettingsConfiguration : IEntityTypeConfiguration<BranchSettings>
{
    public void Configure(EntityTypeBuilder<BranchSettings> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => x.BranchId).IsUnique();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3);
        builder.Property(x => x.CurrencySymbol).HasMaxLength(12);
        builder.Property(x => x.TimeZoneId).HasMaxLength(100);
        builder.Property(x => x.DateFormat).HasMaxLength(40);
        builder.Property(x => x.TimeFormat).HasMaxLength(40);
        builder.Property(x => x.InvoiceRoundingMode).HasMaxLength(30);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_branch_settings_currency_decimal_digits", "[currency_decimal_digits] IS NULL OR [currency_decimal_digits] BETWEEN 0 AND 4");
            table.HasCheckConstraint("ck_branch_settings_rounding_decimal_digits", "[invoice_rounding_decimal_digits] IS NULL OR [invoice_rounding_decimal_digits] BETWEEN 0 AND 4");
        });
    }
}

internal sealed class SalonLanguageConfiguration : IEntityTypeConfiguration<SalonLanguage>
{
    public void Configure(EntityTypeBuilder<SalonLanguage> builder)
    {
        builder.HasKey(x => new { x.SalonId, x.LanguageId });
        builder.HasOne(x => x.Salon)
            .WithMany(x => x.Languages)
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Language)
            .WithMany(x => x.Salons)
            .HasForeignKey(x => x.LanguageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
