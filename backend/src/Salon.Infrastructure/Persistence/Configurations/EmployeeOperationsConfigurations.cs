using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class EmployeeTimeOffConfiguration : IEntityTypeConfiguration<EmployeeTimeOff>
{
    public void Configure(EntityTypeBuilder<EmployeeTimeOff> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => new
        {
            x.SalonId,
            x.EmployeeId,
            x.StartDate,
            x.EndDate,
        });
        builder.Property(x => x.Type).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder
            .HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => new { x.EmployeeId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => new { x.BranchId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(
            "employee_time_off",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_employee_time_off_dates",
                    "[end_date] >= [start_date]"
                );
                table.HasCheckConstraint(
                    "ck_employee_time_off_times",
                    "([start_time] IS NULL AND [end_time] IS NULL) OR ([start_time] IS NOT NULL AND [end_time] IS NOT NULL AND [start_time] < [end_time])"
                );
                table.HasCheckConstraint(
                    "ck_employee_time_off_type",
                    "[type] IN ('ANNUAL_LEAVE','SICK_LEAVE','UNPAID_LEAVE','OTHER')"
                );
                table.HasCheckConstraint(
                    "ck_employee_time_off_status",
                    "[status] IN ('PENDING','APPROVED','REJECTED','CANCELLED')"
                );
                table.HasCheckConstraint(
                    "ck_employee_time_off_approval",
                    "([status] = 'APPROVED' AND [approved_by_user_id] IS NOT NULL AND [approved_at_utc] IS NOT NULL) OR ([status] <> 'APPROVED')"
                );
            }
        );
    }
}

internal sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ConfigureAuditableEntity();
        builder
            .HasIndex(x => new
            {
                x.SalonId,
                x.EmployeeId,
                x.BranchId,
                x.LocalAttendanceDate,
            })
            .IsUnique();
        builder.HasIndex(x => new
        {
            x.SalonId,
            x.BranchId,
            x.LocalAttendanceDate,
            x.Status,
        });
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder
            .HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => new { x.EmployeeId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => new { x.BranchId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(
            "attendance_records",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_attendance_records_status",
                    "[status] IN ('PRESENT','ABSENT','LEAVE','HALF_DAY')"
                );
                table.HasCheckConstraint(
                    "ck_attendance_records_source",
                    "[source] IN ('MANUAL','CLOCK','IMPORT')"
                );
                table.HasCheckConstraint(
                    "ck_attendance_records_times",
                    "[check_out_at_utc] IS NULL OR ([check_in_at_utc] IS NOT NULL AND [check_out_at_utc] >= [check_in_at_utc])"
                );
                table.HasCheckConstraint(
                    "ck_attendance_records_minutes",
                    "[scheduled_minutes] BETWEEN 0 AND 1440 AND [worked_minutes] BETWEEN 0 AND 1440 AND [break_minutes] BETWEEN 0 AND 1440 AND [late_minutes] BETWEEN 0 AND 1440 AND [overtime_minutes] BETWEEN 0 AND 1440"
                );
            }
        );
    }
}

internal sealed class CommissionRuleConfiguration : IEntityTypeConfiguration<CommissionRule>
{
    public void Configure(EntityTypeBuilder<CommissionRule> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(x => new { x.Id, x.SalonId });
        builder
            .HasIndex(x => new { x.SalonId, x.Code })
            .IsUnique()
            .HasFilter("[deleted_at_utc] IS NULL");
        builder.HasIndex(x => new
        {
            x.SalonId,
            x.BranchId,
            x.EmployeeId,
            x.AppliesTo,
            x.EffectiveFrom,
        });
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.AppliesTo).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CalculationMethod).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Basis).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Value).HasPrecision(19, 4).IsRequired();
        builder
            .HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => new { x.BranchId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => new { x.EmployeeId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => new { x.ServiceId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => new { x.ProductId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(
            "commission_rules",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_commission_rules_applies_to",
                    "[applies_to] IN ('SERVICE','PRODUCT','ALL')"
                );
                table.HasCheckConstraint(
                    "ck_commission_rules_method",
                    "[calculation_method] IN ('PERCENTAGE','FIXED')"
                );
                table.HasCheckConstraint(
                    "ck_commission_rules_basis",
                    "[basis] IN ('GROSS','NET_BEFORE_TAX','NET_AFTER_TAX')"
                );
                table.HasCheckConstraint(
                    "ck_commission_rules_value",
                    "[value] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [value] <= 100)"
                );
                table.HasCheckConstraint(
                    "ck_commission_rules_dates",
                    "[effective_to] IS NULL OR [effective_to] >= [effective_from]"
                );
                table.HasCheckConstraint(
                    "ck_commission_rules_target",
                    "([applies_to] = 'SERVICE' AND [product_id] IS NULL) OR ([applies_to] = 'PRODUCT' AND [service_id] IS NULL) OR ([applies_to] = 'ALL' AND [service_id] IS NULL AND [product_id] IS NULL)"
                );
            }
        );
    }
}
