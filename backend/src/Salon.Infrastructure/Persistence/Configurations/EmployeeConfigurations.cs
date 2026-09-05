using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class EmployeeProfileConfiguration : IEntityTypeConfiguration<EmployeeProfile>
{
    public void Configure(EntityTypeBuilder<EmployeeProfile> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(item => new { item.Id, item.SalonId });
        builder.HasIndex(item => new { item.SalonId, item.Code })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.MobileNormalized })
            .IsUnique()
            .HasFilter("[mobile_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.EmailNormalized })
            .IsUnique()
            .HasFilter("[email_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.NameEnglish });
        builder.Property(item => item.Code).HasMaxLength(50).IsRequired();
        builder.Property(item => item.NameEnglish).HasMaxLength(160).IsRequired();
        builder.Property(item => item.NameArabic).HasMaxLength(160).IsRequired();
        builder.Property(item => item.PhotoUrl).HasMaxLength(500);
        builder.Property(item => item.MobileNormalized).HasMaxLength(30);
        builder.Property(item => item.EmailNormalized).HasMaxLength(254);
        builder.Property(item => item.JobTitleEnglish).HasMaxLength(120);
        builder.Property(item => item.JobTitleArabic).HasMaxLength(120);
        builder.Property(item => item.Notes).HasMaxLength(2000);
        builder.HasOne(item => item.Salon)
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany<AppUser>()
            .WithOne()
            .HasForeignKey(item => new { item.EmployeeId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
            table.HasCheckConstraint("ck_employee_profiles_target", "[target] >= 0"));
    }
}

internal sealed class EmployeeBranchAssignmentConfiguration
    : IEntityTypeConfiguration<EmployeeBranchAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeBranchAssignment> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new { item.SalonId, item.EmployeeId, item.BranchId })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(item => new { item.SalonId, item.EmployeeId, item.IsActive, item.IsPrimary });
        builder.HasOne(item => item.Employee)
            .WithMany(item => item.BranchAssignments)
            .HasForeignKey(item => new { item.EmployeeId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class EmployeeSkillConfiguration : IEntityTypeConfiguration<EmployeeSkill>
{
    public void Configure(EntityTypeBuilder<EmployeeSkill> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new { item.SalonId, item.EmployeeId, item.ServiceId })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasOne(item => item.Employee)
            .WithMany(item => item.Skills)
            .HasForeignKey(item => new { item.EmployeeId, item.SalonId })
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
                "ck_employee_skills_proficiency",
                "[proficiency_level] BETWEEN 1 AND 5");
            table.HasCheckConstraint(
                "ck_employee_skills_custom_duration",
                "[custom_duration_minutes] IS NULL OR [custom_duration_minutes] BETWEEN 5 AND 720");
        });
    }
}

internal sealed class EmployeeAvailabilityRuleConfiguration
    : IEntityTypeConfiguration<EmployeeAvailabilityRule>
{
    public void Configure(EntityTypeBuilder<EmployeeAvailabilityRule> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new
        {
            item.SalonId,
            item.EmployeeId,
            item.BranchId,
            item.DayOfWeek,
            item.EffectiveFrom
        });
        builder.HasOne(item => item.Employee)
            .WithMany(item => item.AvailabilityRules)
            .HasForeignKey(item => new { item.EmployeeId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_employee_availability_day",
                "[day_of_week] BETWEEN 0 AND 6");
            table.HasCheckConstraint(
                "ck_employee_availability_time",
                "[start_time] < [end_time]");
            table.HasCheckConstraint(
                "ck_employee_availability_dates",
                "[effective_to] IS NULL OR [effective_to] >= [effective_from]");
        });
    }
}

internal sealed class EmployeeShiftConfiguration : IEntityTypeConfiguration<EmployeeShift>
{
    public void Configure(EntityTypeBuilder<EmployeeShift> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(item => new { item.SalonId, item.EmployeeId, item.ShiftDate, item.StartTime });
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.ShiftDate });
        builder.HasOne(item => item.Employee)
            .WithMany(item => item.Shifts)
            .HasForeignKey(item => new { item.EmployeeId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Branch)
            .WithMany()
            .HasForeignKey(item => new { item.BranchId, item.SalonId })
            .HasPrincipalKey(item => new { item.Id, item.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_employee_shifts_time",
                "[start_time] < [end_time]");
            table.HasCheckConstraint(
                "ck_employee_shifts_break",
                "[break_minutes] BETWEEN 0 AND 720");
        });
    }
}
