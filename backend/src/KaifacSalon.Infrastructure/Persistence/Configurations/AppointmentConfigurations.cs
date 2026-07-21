using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class SalonAppointmentConfiguration
    : IEntityTypeConfiguration<SalonAppointment>
{
    public void Configure(EntityTypeBuilder<SalonAppointment> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.BranchId });
        builder.HasIndex(item => new { item.SalonId, item.AppointmentNumber })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.BranchId,
            item.LocalAppointmentDate,
            item.Status
        });
        builder.HasIndex(item => new { item.SalonId, item.CustomerId, item.StartAtUtc });
        builder.HasIndex(item => new { item.SalonId, item.StartAtUtc, item.EndAtUtc });

        builder.Property(item => item.AppointmentNumber).HasMaxLength(50).IsRequired();
        builder.Property(item => item.GuestName).HasMaxLength(160);
        builder.Property(item => item.GuestMobileNormalized).HasMaxLength(30);
        builder.Property(item => item.Source).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.TimeZoneIdSnapshot).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Notes).HasMaxLength(2000);
        builder.Property(item => item.CustomerNotesSnapshot).HasMaxLength(1000);
        builder.Property(item => item.CancellationReason).HasMaxLength(1000);
        builder.Property(item => item.NoShowReason).HasMaxLength(1000);

        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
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
                "ck_salon_appointments_time",
                "[start_at_utc] < [end_at_utc]");
            table.HasCheckConstraint(
                "ck_salon_appointments_source",
                "[source] IN ('ADMIN','WALK_IN','CUSTOMER_APP','ONLINE_BOOKING')");
            table.HasCheckConstraint(
                "ck_salon_appointments_status",
                "[status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')");
            table.HasCheckConstraint(
                "ck_salon_appointments_guest_identity",
                "[customer_id] IS NOT NULL OR ([source] = 'WALK_IN' AND [guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
            table.HasCheckConstraint(
                "ck_salon_appointments_completed_timestamp",
                "[status] <> 'COMPLETED' OR [completed_at_utc] IS NOT NULL");
            table.HasCheckConstraint(
                "ck_salon_appointments_cancelled_timestamp",
                "[status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL)");
        });
    }
}

internal sealed class AppointmentServiceConfiguration
    : IEntityTypeConfiguration<AppointmentService>
{
    public void Configure(EntityTypeBuilder<AppointmentService> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasAlternateKey(item => new { item.Id, item.SalonId, item.AppointmentId, item.ServiceId });
        builder.HasIndex(item => new { item.SalonId, item.AppointmentId, item.DisplayOrder })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.ServiceId });

        builder.Property(item => item.ServiceCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ServiceNameEnglishSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.ServiceNameArabicSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(item => item.UnitPriceSnapshot).HasPrecision(19, 4).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Notes).HasMaxLength(1000);

        builder.HasOne(item => item.Appointment)
            .WithMany(item => item.Services)
            .HasForeignKey(item => new { item.AppointmentId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Service)
            .WithMany()
            .HasForeignKey(item => new { item.ServiceId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_appointment_services_time",
                "[line_start_at_utc] < [line_end_at_utc]");
            table.HasCheckConstraint(
                "ck_appointment_services_duration",
                "[duration_minutes_snapshot] BETWEEN 5 AND 720");
            table.HasCheckConstraint(
                "ck_appointment_services_price",
                "[unit_price_snapshot] >= 0");
            table.HasCheckConstraint(
                "ck_appointment_services_quantity",
                "[quantity] BETWEEN 1 AND 999");
            table.HasCheckConstraint(
                "ck_appointment_services_display_order",
                "[display_order] BETWEEN 0 AND 9999");
            table.HasCheckConstraint(
                "ck_appointment_services_status",
                "[status] IN ('PENDING','IN_SERVICE','COMPLETED','CANCELLED')");
        });
    }
}

internal sealed class AppointmentServiceEmployeeConfiguration
    : IEntityTypeConfiguration<AppointmentServiceEmployee>
{
    public void Configure(EntityTypeBuilder<AppointmentServiceEmployee> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.SalonId, item.AppointmentServiceId, item.EmployeeId })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.AppointmentServiceId, item.IsPrimary })
            .IsUnique()
            .HasFilter("[is_primary] = 1 AND [deleted_at_utc] IS NULL");
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.EmployeeId,
            item.AssignedStartAtUtc,
            item.AssignedEndAtUtc
        });

        builder.Property(item => item.RoleCode).HasMaxLength(50);
        builder.Property(item => item.ContributionMethod).HasMaxLength(30).IsRequired();
        builder.Property(item => item.ContributionValue).HasPrecision(9, 4);

        builder.HasOne(item => item.AppointmentService)
            .WithMany(item => item.Employees)
            .HasForeignKey(item => new { item.AppointmentServiceId, item.SalonId })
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
                "ck_appointment_service_employees_time",
                "[assigned_start_at_utc] < [assigned_end_at_utc]");
            table.HasCheckConstraint(
                "ck_appointment_service_employees_contribution_method",
                "[contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')");
            table.HasCheckConstraint(
                "ck_appointment_service_employees_contribution_value",
                "[contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100");
            table.HasCheckConstraint(
                "ck_appointment_service_employees_percentage_required",
                "[contribution_method] <> 'PERCENTAGE' OR [contribution_value] IS NOT NULL");
        });
    }
}

internal sealed class AppointmentStatusHistoryConfiguration
    : IEntityTypeConfiguration<AppointmentStatusHistory>
{
    public void Configure(EntityTypeBuilder<AppointmentStatusHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(item => new { item.SalonId, item.AppointmentId, item.ChangedAtUtc });
        builder.Property(item => item.FromStatus).HasMaxLength(30);
        builder.Property(item => item.ToStatus).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(1000);
        builder.Property(item => item.MetadataJson).HasMaxLength(4000);

        builder.HasOne(item => item.Appointment)
            .WithMany(item => item.StatusHistory)
            .HasForeignKey(item => new { item.AppointmentId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_appointment_status_history_from_status",
                "[from_status] IS NULL OR [from_status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')");
            table.HasCheckConstraint(
                "ck_appointment_status_history_to_status",
                "[to_status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')");
        });
    }
}
