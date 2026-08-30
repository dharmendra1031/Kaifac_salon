using System.Data;
using Salon.Application.Abstractions;
using Salon.Application.Features.EmployeeOperations;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.EmployeeOperations;

public sealed class PayrollManagementService(
    SalonDbContext db,
    ICurrentUserContext currentUser
) : IPayrollManagementService
{
    private const decimal MaximumMoney = 999_999_999_999_999.9999m;

    public async Task<IReadOnlyCollection<PayrollPeriodResult>> GetPeriodsAsync(
        CancellationToken token = default
    )
    {
        var s = await Scope(PayrollPermissionCodes.View, token);
        return await db
            .PayrollPeriods.AsNoTracking()
            .Where(x => x.SalonId == s.SalonId)
            .OrderByDescending(x => x.StartDate)
            .Select(x => Map(x, new List<PayrollEntryResult>()))
            .ToListAsync(token);
    }

    public async Task<PayrollPeriodResult> GetPeriodAsync(
        Guid id,
        CancellationToken token = default
    )
    {
        var s = await Scope(PayrollPermissionCodes.View, token);
        return Map(await Period(s.SalonId, id, false, token));
    }

    public async Task<PayrollPeriodResult> CreatePeriodAsync(
        DateOnly start,
        DateOnly end,
        string? notes,
        CancellationToken token = default
    )
    {
        if (end < start || end.DayNumber - start.DayNumber > 366)
            throw new PayrollValidationException("Invalid payroll period dates.");
        if (!string.IsNullOrWhiteSpace(notes) && notes.Trim().Length > 2000)
            throw new PayrollValidationException("Payroll notes cannot exceed 2000 characters.");

        var scope = await Scope(PayrollPermissionCodes.Manage, token);
        var executionStrategy = db.Database.CreateExecutionStrategy();
        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                token
            );
            try
            {
                if (
                    await db.PayrollPeriods.AnyAsync(
                        x =>
                            x.SalonId == scope.SalonId
                            && x.Status != PayrollStatuses.Cancelled
                            && x.StartDate <= end
                            && x.EndDate >= start,
                        token
                    )
                )
                    throw new PayrollConflictException(
                        "Payroll period overlaps an existing active period."
                    );

                var settings = await db.SalonSettings.SingleAsync(
                    x => x.SalonId == scope.SalonId,
                    token
                );
                var sequence = await db.DocumentSequences.SingleOrDefaultAsync(
                    x =>
                        x.SalonId == scope.SalonId
                        && x.ScopeType == "SALON"
                        && x.ScopeId == scope.SalonId
                        && x.DocumentType == "PAYROLL",
                    token
                );
                if (sequence is null)
                {
                    sequence = new DocumentSequence
                    {
                        SalonId = scope.SalonId,
                        ScopeType = "SALON",
                        ScopeId = scope.SalonId,
                        DocumentType = "PAYROLL",
                        Prefix = "PAY",
                        ResetPolicy = "NEVER",
                        CreatedByUserId = scope.UserId,
                    };
                    db.DocumentSequences.Add(sequence);
                }

                sequence.CurrentValue++;
                sequence.UpdatedByUserId = scope.UserId;
                var period = new PayrollPeriod
                {
                    SalonId = scope.SalonId,
                    PeriodNumber = $"{sequence.Prefix}-{sequence.CurrentValue:D8}",
                    StartDate = start,
                    EndDate = end,
                    Status = PayrollStatuses.Draft,
                    CurrencyCodeSnapshot = settings.CurrencyCode,
                    CurrencyDecimalDigitsSnapshot = settings.CurrencyDecimalDigits,
                    Notes = Clean(notes),
                    CreatedByUserId = scope.UserId,
                };
                db.PayrollPeriods.Add(period);
                await db.SaveChangesAsync(token);

                var result = await RecalculateCore(period, scope, token);
                await transaction.CommitAsync(token);
                return result;
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                db.ChangeTracker.Clear();
                throw;
            }
        });
    }

    public async Task<PayrollPeriodResult> RecalculateAsync(
        Guid id,
        CancellationToken token = default
    )
    {
        var s = await Scope(PayrollPermissionCodes.Manage, token);
        var p = await Period(s.SalonId, id, true, token);
        Draft(p);
        return await RecalculateCore(p, s, token);
    }

    public async Task<PayrollEntryResult> UpdateEntryAsync(
        Guid periodId,
        Guid entryId,
        UpdatePayrollEntryCommand c,
        CancellationToken token = default
    )
    {
        ValidateEntryMoney(c);
        if (!string.IsNullOrWhiteSpace(c.Notes) && c.Notes.Trim().Length > 1000)
            throw new PayrollValidationException("Payroll entry notes cannot exceed 1000 characters.");

        var s = await Scope(PayrollPermissionCodes.Manage, token);
        var p = await Period(s.SalonId, periodId, true, token);
        Draft(p);
        var e =
            p.Entries.SingleOrDefault(x => x.Id == entryId)
            ?? throw new PayrollNotFoundException("Payroll entry not found.");
        if (e.VersionNumber != c.VersionNumber)
            throw new PayrollConflictException("Payroll entry changed. Refresh and retry.");
        e.BaseSalaryAmount = Round(c.BaseSalaryAmount, p);
        e.AttendanceDeductionAmount = Round(c.AttendanceDeductionAmount, p);
        e.AdjustmentAmount = Round(c.AdjustmentAmount, p);
        e.Notes = Clean(c.Notes);
        e.UpdatedByUserId = s.UserId;
        Calculate(e, p);
        Totals(p);
        await db.SaveChangesAsync(token);
        return Map(e);
    }

    public async Task<PayrollPeriodResult> ApproveAsync(
        Guid id,
        long version,
        CancellationToken token = default
    )
    {
        var s = await Scope(PayrollPermissionCodes.Approve, token);
        var p = await Period(s.SalonId, id, true, token);
        Draft(p);
        Version(p, version);
        if (p.Entries.Count == 0)
            throw new PayrollConflictException("Payroll period has no entries.");
        Totals(p);
        p.Status = PayrollStatuses.Approved;
        p.ApprovedAtUtc = DateTime.UtcNow;
        p.ApprovedByUserId = s.UserId;
        p.UpdatedByUserId = s.UserId;
        foreach (var e in p.Entries)
        {
            e.Status = PayrollStatuses.Approved;
            e.UpdatedByUserId = s.UserId;
        }
        await db.SaveChangesAsync(token);
        return Map(p);
    }

    public async Task<PayrollPeriodResult> PayAsync(
        Guid id,
        string reference,
        long version,
        CancellationToken token = default
    )
    {
        if (string.IsNullOrWhiteSpace(reference) || reference.Trim().Length > 160)
            throw new PayrollValidationException(
                "Payment reference is required and cannot exceed 160 characters."
            );
        var s = await Scope(PayrollPermissionCodes.Approve, token);
        var p = await Period(s.SalonId, id, true, token);
        if (p.Status != PayrollStatuses.Approved)
            throw new PayrollConflictException("Only approved payroll can be paid.");
        Version(p, version);
        p.Status = PayrollStatuses.Paid;
        p.PaidAtUtc = DateTime.UtcNow;
        p.PaidByUserId = s.UserId;
        p.PaymentReference = reference.Trim();
        p.UpdatedByUserId = s.UserId;
        foreach (var e in p.Entries)
        {
            e.Status = PayrollStatuses.Paid;
            e.UpdatedByUserId = s.UserId;
        }
        await db.SaveChangesAsync(token);
        return Map(p);
    }

    public async Task<PayrollPeriodResult> CancelAsync(
        Guid id,
        long version,
        CancellationToken token = default
    )
    {
        var s = await Scope(PayrollPermissionCodes.Manage, token);
        var p = await Period(s.SalonId, id, true, token);
        Draft(p);
        Version(p, version);
        p.Status = PayrollStatuses.Cancelled;
        p.UpdatedByUserId = s.UserId;
        foreach (var e in p.Entries)
        {
            e.Status = PayrollStatuses.Cancelled;
            e.UpdatedByUserId = s.UserId;
        }
        await db.SaveChangesAsync(token);
        return Map(p);
    }

    private async Task<PayrollPeriodResult> RecalculateCore(
        PayrollPeriod p,
        PayrollScope s,
        CancellationToken token
    )
    {
        var employees = await db
            .Employees.Where(x =>
                x.SalonId == s.SalonId
                && x.IsActive
                && x.DeletedAtUtc == null
                && x.HireDate <= p.EndDate
            )
            .OrderBy(x => x.Code)
            .ToListAsync(token);
        var existing = p.Entries.ToDictionary(x => x.EmployeeId);
        var created = new List<PayrollEntry>();
        foreach (var emp in employees)
        {
            if (!existing.TryGetValue(emp.Id, out var e))
            {
                e = new PayrollEntry
                {
                    SalonId = s.SalonId,
                    PayrollPeriodId = p.Id,
                    EmployeeId = emp.Id,
                    EmployeeCodeSnapshot = emp.Code,
                    EmployeeNameSnapshot = emp.NameEnglish,
                    Status = PayrollStatuses.Draft,
                    CreatedByUserId = s.UserId,
                };
                p.Entries.Add(e);
                created.Add(e);
            }
            var attendance = await db
                .AttendanceRecords.Where(x =>
                    x.SalonId == s.SalonId
                    && x.EmployeeId == emp.Id
                    && x.LocalAttendanceDate >= p.StartDate
                    && x.LocalAttendanceDate <= p.EndDate
                )
                .ToListAsync(token);
            e.ScheduledMinutes = attendance.Sum(x => x.ScheduledMinutes);
            e.WorkedMinutes = attendance.Sum(x => x.WorkedMinutes);
            e.AbsentDays = attendance.Count(x => x.Status == AttendanceStatuses.Absent);
            e.CommissionAmount = Round(
                await db
                    .EmployeeCommissions.Where(x =>
                        x.SalonId == s.SalonId
                        && x.EmployeeId == emp.Id
                        && x.LocalBusinessDate >= p.StartDate
                        && x.LocalBusinessDate <= p.EndDate
                    )
                    .SumAsync(x => (decimal?)x.CommissionAmount, token)
                    ?? 0,
                p
            );
            EnsureMoneyRange(e.CommissionAmount, "Commission amount");
            e.Status = PayrollStatuses.Draft;
            e.UpdatedByUserId = s.UserId;
            Calculate(e, p);
        }
        foreach (
            var stale in p.Entries.Where(x => !employees.Any(e => e.Id == x.EmployeeId)).ToList()
        )
            db.PayrollEntries.Remove(stale);
        foreach (var entry in created)
            db.Entry(entry).State = EntityState.Added;
        Totals(p);
        p.UpdatedByUserId = s.UserId;
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PayrollConflictException(
                "Payroll was changed concurrently. Refresh and retry."
            );
        }
        return Map(p);
    }

    private async Task<PayrollScope> Scope(string permission, CancellationToken token)
    {
        if (
            !currentUser.IsAuthenticated
            || currentUser.UserId is not Guid user
            || currentUser.SalonId is not Guid salon
        )
            throw new PayrollNotFoundException("Payroll workspace not found.");
        var allowed = await (
            from a in db.UserRoleAssignments.AsNoTracking()
            join r in db.Roles.AsNoTracking() on a.RoleId equals r.Id
            join rp in db.RolePermissions.AsNoTracking() on r.Id equals rp.RoleId
            join p in db.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where
                a.UserId == user
                && a.SalonId == salon
                && a.IsActive
                && a.ScopeType == "SALON"
                && a.ScopeId == salon
                && r.IsActive
                && r.DeletedAtUtc == null
                && p.Code == permission
                && p.IsActive
                && p.DeletedAtUtc == null
            select p.Id
        ).AnyAsync(token);
        if (!allowed)
            throw new PayrollNotFoundException("Salon-scoped payroll permission is required.");
        var all = await db.Branches.CountAsync(
            x => x.SalonId == salon && x.IsActive && x.DeletedAtUtc == null,
            token
        );
        var accessible = await db.UserBranchAccess.CountAsync(
            x =>
                x.UserId == user
                && x.IsActive
                && x.Branch.SalonId == salon
                && x.Branch.IsActive
                && x.Branch.DeletedAtUtc == null,
            token
        );
        if (all != accessible)
            throw new PayrollNotFoundException(
                "Access to every active salon branch is required for payroll."
            );
        return new(user, salon);
    }

    private async Task<PayrollPeriod> Period(
        Guid salon,
        Guid id,
        bool tracking,
        CancellationToken token
    )
    {
        var q = tracking ? db.PayrollPeriods.AsQueryable() : db.PayrollPeriods.AsNoTracking();
        return await q.Include(x => x.Entries)
                .SingleOrDefaultAsync(x => x.Id == id && x.SalonId == salon, token)
            ?? throw new PayrollNotFoundException("Payroll period not found.");
    }

    private static void ValidateEntryMoney(UpdatePayrollEntryCommand c)
    {
        if (c.BaseSalaryAmount < 0 || c.AttendanceDeductionAmount < 0)
            throw new PayrollValidationException(
                "Salary and attendance deduction cannot be negative."
            );
        if (c.BaseSalaryAmount > MaximumMoney || c.AttendanceDeductionAmount > MaximumMoney ||
            c.AdjustmentAmount < -MaximumMoney || c.AdjustmentAmount > MaximumMoney)
            throw new PayrollValidationException(
                "Payroll values exceed the supported database money range."
            );
        if (decimal.Round(c.BaseSalaryAmount, 4) != c.BaseSalaryAmount ||
            decimal.Round(c.AttendanceDeductionAmount, 4) != c.AttendanceDeductionAmount ||
            decimal.Round(c.AdjustmentAmount, 4) != c.AdjustmentAmount)
            throw new PayrollValidationException(
                "Payroll values cannot exceed four decimal places."
            );
    }

    private static void Calculate(PayrollEntry e, PayrollPeriod p)
    {
        e.GrossAmount = Round(
            e.BaseSalaryAmount + e.CommissionAmount + Math.Max(e.AdjustmentAmount, 0),
            p
        );
        e.NetAmount = Round(
            e.BaseSalaryAmount
                + e.CommissionAmount
                + e.AdjustmentAmount
                - e.AttendanceDeductionAmount,
            p
        );
        if (e.NetAmount < 0)
            throw new PayrollValidationException("Payroll net amount cannot be negative.");
        EnsureMoneyRange(e.GrossAmount, "Payroll gross amount");
        EnsureMoneyRange(e.NetAmount, "Payroll net amount");
    }

    private static void Totals(PayrollPeriod p)
    {
        p.GrossAmount = Round(p.Entries.Sum(x => x.GrossAmount), p);
        p.CommissionAmount = Round(p.Entries.Sum(x => x.CommissionAmount), p);
        p.DeductionAmount = Round(
            p.Entries.Sum(x => x.AttendanceDeductionAmount + Math.Max(-x.AdjustmentAmount, 0)),
            p
        );
        p.NetAmount = Round(p.Entries.Sum(x => x.NetAmount), p);
        EnsureMoneyRange(p.GrossAmount, "Payroll period gross amount");
        EnsureMoneyRange(p.CommissionAmount, "Payroll period commission amount");
        EnsureMoneyRange(p.DeductionAmount, "Payroll period deduction amount");
        EnsureMoneyRange(p.NetAmount, "Payroll period net amount");
    }

    private static void EnsureMoneyRange(decimal value, string field)
    {
        // DB decimal(19,4) se pehle friendly validation deni hai, generic SQL overflow nahi.
        if (value < 0 || value > MaximumMoney)
            throw new PayrollValidationException($"{field} exceeds the supported database money range.");
    }

    private static decimal Round(decimal value, PayrollPeriod p) =>
        decimal.Round(value, p.CurrencyDecimalDigitsSnapshot, MidpointRounding.AwayFromZero);

    private static void Draft(PayrollPeriod p)
    {
        if (p.Status != PayrollStatuses.Draft)
            throw new PayrollConflictException("Only draft payroll can be changed.");
    }

    private static void Version(PayrollPeriod p, long v)
    {
        if (p.VersionNumber != v)
            throw new PayrollConflictException("Payroll period changed. Refresh and retry.");
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static PayrollPeriodResult Map(PayrollPeriod p) =>
        Map(p, p.Entries.OrderBy(x => x.EmployeeCodeSnapshot).Select(Map).ToArray());

    private static PayrollPeriodResult Map(
        PayrollPeriod p,
        IReadOnlyCollection<PayrollEntryResult> entries
    ) =>
        new(
            p.Id,
            p.PeriodNumber,
            p.StartDate,
            p.EndDate,
            p.Status,
            p.CurrencyCodeSnapshot,
            p.CurrencyDecimalDigitsSnapshot,
            p.GrossAmount,
            p.DeductionAmount,
            p.CommissionAmount,
            p.NetAmount,
            p.ApprovedAtUtc,
            p.PaidAtUtc,
            p.PaymentReference,
            p.Notes,
            p.VersionNumber,
            entries
        );

    private static PayrollEntryResult Map(PayrollEntry e) =>
        new(
            e.Id,
            e.EmployeeId,
            e.EmployeeCodeSnapshot,
            e.EmployeeNameSnapshot,
            e.BaseSalaryAmount,
            e.AttendanceDeductionAmount,
            e.CommissionAmount,
            e.AdjustmentAmount,
            e.GrossAmount,
            e.NetAmount,
            e.ScheduledMinutes,
            e.WorkedMinutes,
            e.AbsentDays,
            e.Status,
            e.Notes,
            e.VersionNumber
        );

    private sealed record PayrollScope(Guid UserId, Guid SalonId);
}
