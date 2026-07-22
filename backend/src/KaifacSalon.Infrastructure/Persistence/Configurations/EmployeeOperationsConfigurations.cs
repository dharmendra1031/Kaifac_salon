using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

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

internal sealed class EmployeeCommissionConfiguration : IEntityTypeConfiguration<EmployeeCommission>
{
    public void Configure(EntityTypeBuilder<EmployeeCommission> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(x => new { x.Id, x.SalonId });
        builder
            .HasIndex(x => new { x.SalonId, x.InvoiceLineEmployeeId })
            .IsUnique()
            .HasFilter("[reverses_commission_id] IS NULL");
        builder
            .HasIndex(x => new { x.ReversesCommissionId, x.SalonId })
            .IsUnique()
            .HasFilter("[reverses_commission_id] IS NOT NULL");
        builder.HasIndex(x => new
        {
            x.SalonId,
            x.EmployeeId,
            x.LocalBusinessDate,
            x.Status,
        });
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CalculationMethodSnapshot).HasMaxLength(30).IsRequired();
        builder.Property(x => x.BasisSnapshot).HasMaxLength(30).IsRequired();
        builder.Property(x => x.BasisAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.RuleValue).HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.ContributionPercentage).HasPrecision(9, 4).IsRequired();
        builder.Property(x => x.CommissionAmount).HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder
            .HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => new { x.EmployeeId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.Invoice)
            .WithMany()
            .HasForeignKey(x => new
            {
                x.InvoiceId,
                x.SalonId,
                x.BranchId,
            })
            .HasPrincipalKey(x => new
            {
                x.Id,
                x.SalonId,
                x.BranchId,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.InvoiceLine)
            .WithMany()
            .HasForeignKey(x => new
            {
                x.InvoiceLineId,
                x.SalonId,
                x.InvoiceId,
            })
            .HasPrincipalKey(x => new
            {
                x.Id,
                x.SalonId,
                x.InvoiceId,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.InvoiceLineEmployee)
            .WithMany()
            .HasForeignKey(x => new
            {
                x.InvoiceLineEmployeeId,
                x.SalonId,
                x.InvoiceId,
                x.InvoiceLineId,
                x.EmployeeId,
            })
            .HasPrincipalKey(x => new
            {
                x.Id,
                x.SalonId,
                x.InvoiceId,
                x.InvoiceLineId,
                x.EmployeeId,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.CommissionRule)
            .WithMany()
            .HasForeignKey(x => new { x.CommissionRuleId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.ReversesCommission)
            .WithMany()
            .HasForeignKey(x => new { x.ReversesCommissionId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(
            "employee_commissions",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_employee_commissions_status",
                    "[status] IN ('EARNED','REVERSED')"
                );
                table.HasCheckConstraint(
                    "ck_employee_commissions_method",
                    "[calculation_method_snapshot] IN ('PERCENTAGE','FIXED')"
                );
                table.HasCheckConstraint(
                    "ck_employee_commissions_basis",
                    "[basis_snapshot] IN ('GROSS','NET_BEFORE_TAX','NET_AFTER_TAX')"
                );
                table.HasCheckConstraint(
                    "ck_employee_commissions_amounts",
                    "[basis_amount] >= 0 AND [rule_value] >= 0 AND [contribution_percentage] BETWEEN 0 AND 100 AND [commission_amount] <> 0"
                );
                table.HasCheckConstraint(
                    "ck_employee_commissions_reversal",
                    "([status] = 'EARNED' AND [reverses_commission_id] IS NULL AND [commission_amount] > 0) OR ([status] = 'REVERSED' AND [reverses_commission_id] IS NOT NULL AND [commission_amount] < 0)"
                );
            }
        );
    }
}

internal sealed class PayrollPeriodConfiguration : IEntityTypeConfiguration<PayrollPeriod>
{
    public void Configure(EntityTypeBuilder<PayrollPeriod> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasAlternateKey(x => new { x.Id, x.SalonId });
        builder.HasIndex(x => new { x.SalonId, x.PeriodNumber }).IsUnique();
        builder.HasIndex(x => new
        {
            x.SalonId,
            x.StartDate,
            x.EndDate,
        });
        builder.Property(x => x.PeriodNumber).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CurrencyCodeSnapshot).HasMaxLength(3).IsRequired();
        builder.Property(x => x.PaymentReference).HasMaxLength(160);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        ConfigureMoney(builder, x => x.GrossAmount);
        ConfigureMoney(builder, x => x.DeductionAmount);
        ConfigureMoney(builder, x => x.CommissionAmount);
        ConfigureMoney(builder, x => x.NetAmount);
        builder.ToTable(
            "payroll_periods",
            table =>
            {
                table.HasCheckConstraint("ck_payroll_periods_dates", "[end_date] >= [start_date]");
                table.HasCheckConstraint(
                    "ck_payroll_periods_status",
                    "[status] IN ('DRAFT','APPROVED','PAID','CANCELLED')"
                );
                table.HasCheckConstraint(
                    "ck_payroll_periods_currency_digits",
                    "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4"
                );
                table.HasCheckConstraint(
                    "ck_payroll_periods_amounts",
                    "[gross_amount] >= 0 AND [deduction_amount] >= 0 AND [commission_amount] >= 0 AND [net_amount] >= 0"
                );
                table.HasCheckConstraint(
                    "ck_payroll_periods_approval",
                    "([status] IN ('APPROVED','PAID') AND [approved_at_utc] IS NOT NULL AND [approved_by_user_id] IS NOT NULL) OR ([status] NOT IN ('APPROVED','PAID'))"
                );
                table.HasCheckConstraint(
                    "ck_payroll_periods_payment",
                    "([status] = 'PAID' AND [paid_at_utc] IS NOT NULL AND [paid_by_user_id] IS NOT NULL AND [payment_reference] IS NOT NULL) OR ([status] <> 'PAID' AND [paid_at_utc] IS NULL AND [paid_by_user_id] IS NULL)"
                );
            }
        );
    }

    private static void ConfigureMoney(
        EntityTypeBuilder<PayrollPeriod> builder,
        System.Linq.Expressions.Expression<Func<PayrollPeriod, decimal>> property
    ) => builder.Property(property).HasPrecision(19, 4).IsRequired();
}

internal sealed class PayrollEntryConfiguration : IEntityTypeConfiguration<PayrollEntry>
{
    public void Configure(EntityTypeBuilder<PayrollEntry> builder)
    {
        builder.ConfigureAuditableEntity();
        builder
            .HasIndex(x => new
            {
                x.SalonId,
                x.PayrollPeriodId,
                x.EmployeeId,
            })
            .IsUnique();
        builder.Property(x => x.EmployeeCodeSnapshot).HasMaxLength(50).IsRequired();
        builder.Property(x => x.EmployeeNameSnapshot).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);
        ConfigureMoney(builder, x => x.BaseSalaryAmount);
        ConfigureMoney(builder, x => x.AttendanceDeductionAmount);
        ConfigureMoney(builder, x => x.CommissionAmount);
        ConfigureMoney(builder, x => x.AdjustmentAmount);
        ConfigureMoney(builder, x => x.GrossAmount);
        ConfigureMoney(builder, x => x.NetAmount);
        builder
            .HasOne(x => x.PayrollPeriod)
            .WithMany(x => x.Entries)
            .HasForeignKey(x => new { x.PayrollPeriodId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => new { x.EmployeeId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(
            "payroll_entries",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_payroll_entries_status",
                    "[status] IN ('DRAFT','APPROVED','PAID','CANCELLED')"
                );
                table.HasCheckConstraint(
                    "ck_payroll_entries_amounts",
                    "[base_salary_amount] >= 0 AND [attendance_deduction_amount] >= 0 AND [commission_amount] >= 0 AND [gross_amount] >= 0 AND [net_amount] >= 0"
                );
                table.HasCheckConstraint(
                    "ck_payroll_entries_minutes",
                    "[scheduled_minutes] >= 0 AND [worked_minutes] >= 0 AND [absent_days] >= 0"
                );
            }
        );
    }

    private static void ConfigureMoney(
        EntityTypeBuilder<PayrollEntry> builder,
        System.Linq.Expressions.Expression<Func<PayrollEntry, decimal>> property
    ) => builder.Property(property).HasPrecision(19, 4).IsRequired();
}
