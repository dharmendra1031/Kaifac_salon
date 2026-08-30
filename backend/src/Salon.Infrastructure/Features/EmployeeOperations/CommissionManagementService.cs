using Salon.Application.Features.EmployeeOperations;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.EmployeeOperations;

public sealed class CommissionManagementService(
    SalonDbContext db,
    AttendanceAccessService accessService
) : ICommissionManagementService
{
    public async Task<CommissionOptionsResult> GetOptionsAsync(CancellationToken token = default)
    {
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        var branches = await db
            .Branches.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.IsActive
                && x.DeletedAtUtc == null
                && access.ReadableBranchIds.Contains(x.Id)
            )
            .OrderBy(x => x.Name)
            .Select(x => new AttendanceBranchOption(
                x.Id,
                x.Code,
                x.Name,
                access.ManageableBranchIds.Contains(x.Id)
            ))
            .ToListAsync(token);
        var employees = await db
            .Employees.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.IsActive
                && x.DeletedAtUtc == null
                && x.BranchAssignments.Any(a =>
                    a.IsActive
                    && a.DeletedAtUtc == null
                    && access.ReadableBranchIds.Contains(a.BranchId)
                )
            )
            .OrderBy(x => x.NameEnglish)
            .Select(x => new AttendanceEmployeeOption(
                x.Id,
                x.Code,
                x.NameEnglish,
                x.BranchAssignments.Where(a =>
                        a.IsActive
                        && a.DeletedAtUtc == null
                        && access.ReadableBranchIds.Contains(a.BranchId)
                    )
                    .Select(a => a.BranchId)
                    .ToArray()
            ))
            .ToListAsync(token);
        var services = await db
            .Services.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.IsActive
                && x.DeletedAtUtc == null
                && x.Category.IsActive
                && x.Category.DeletedAtUtc == null)
            .OrderBy(x => x.NameEnglish)
            .Select(x => new CommissionItemOption(x.Id, x.Code, x.NameEnglish))
            .ToListAsync(token);
        var products = await db
            .Products.AsNoTracking()
            .Where(x => x.SalonId == scope.SalonId && x.IsActive && x.DeletedAtUtc == null)
            .OrderBy(x => x.NameEnglish)
            .Select(x => new CommissionItemOption(x.Id, x.Code, x.NameEnglish))
            .ToListAsync(token);
        return new(branches, employees, services, products);
    }

    public async Task<IReadOnlyCollection<CommissionRuleResult>> GetRulesAsync(
        bool includeInactive,
        CancellationToken token = default
    )
    {
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        return await db
            .CommissionRules.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.DeletedAtUtc == null
                && (includeInactive || x.IsActive)
                && (x.BranchId == null || access.ReadableBranchIds.Contains(x.BranchId.Value))
            )
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.Code)
            .Select(x => MapRule(x))
            .ToListAsync(token);
    }

    public async Task<CommissionRuleResult> SaveRuleAsync(
        Guid? id,
        SaveCommissionRuleCommand c,
        CancellationToken token = default
    )
    {
        ValidateRule(c);
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        if (c.BranchId is Guid branch)
            AttendanceAccessService.EnsureManageable(access, branch);
        else if (access.ManageableBranchIds.Count == 0)
            throw new CommissionNotFoundException(
                "No manageable commission branch access is available."
            );
        await ValidateReferences(scope.SalonId, c, access, token);
        CommissionRule entity;
        if (id is null)
        {
            entity = new CommissionRule
            {
                SalonId = scope.SalonId,
                Code = c.Code.Trim().ToUpperInvariant(),
                Name = c.Name.Trim(),
                AppliesTo = Normalize(c.AppliesTo),
                CalculationMethod = Normalize(c.CalculationMethod),
                Basis = Normalize(c.Basis),
                CreatedByUserId = scope.UserId,
            };
            db.CommissionRules.Add(entity);
        }
        else
        {
            entity =
                await db.CommissionRules.SingleOrDefaultAsync(
                    x => x.Id == id && x.SalonId == scope.SalonId && x.DeletedAtUtc == null,
                    token
                ) ?? throw new CommissionNotFoundException("Commission rule not found.");
            if (entity.BranchId is Guid oldBranch)
                AttendanceAccessService.EnsureManageable(access, oldBranch);
            if (!c.VersionNumber.HasValue || c.VersionNumber != entity.VersionNumber)
                throw new CommissionConflictException(
                    "Commission rule changed. Refresh and retry."
                );
            entity.Code = c.Code.Trim().ToUpperInvariant();
            entity.Name = c.Name.Trim();
            entity.AppliesTo = Normalize(c.AppliesTo);
            entity.CalculationMethod = Normalize(c.CalculationMethod);
            entity.Basis = Normalize(c.Basis);
            entity.UpdatedByUserId = scope.UserId;
        }
        entity.BranchId = c.BranchId;
        entity.EmployeeId = c.EmployeeId;
        entity.ServiceId = c.ServiceId;
        entity.ProductId = c.ProductId;
        entity.Value = c.Value;
        entity.EffectiveFrom = c.EffectiveFrom;
        entity.EffectiveTo = c.EffectiveTo;
        entity.Priority = c.Priority;
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException e)
        {
            throw new CommissionConflictException(e.InnerException?.Message ?? e.Message);
        }
        return MapRule(entity);
    }

    public async Task<CommissionRuleResult> ChangeRuleStatusAsync(
        Guid id,
        bool isActive,
        long versionNumber,
        CancellationToken token = default
    )
    {
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        var entity =
            await db.CommissionRules.SingleOrDefaultAsync(
                x => x.Id == id && x.SalonId == scope.SalonId && x.DeletedAtUtc == null,
                token
            ) ?? throw new CommissionNotFoundException("Commission rule not found.");
        if (entity.BranchId is Guid branch)
            AttendanceAccessService.EnsureManageable(access, branch);
        else if (access.ManageableBranchIds.Count == 0)
            throw new CommissionNotFoundException("Commission rule cannot be managed.");
        if (entity.VersionNumber != versionNumber)
            throw new CommissionConflictException("Commission rule changed. Refresh and retry.");
        entity.IsActive = isActive;
        entity.UpdatedByUserId = scope.UserId;
        await db.SaveChangesAsync(token);
        return MapRule(entity);
    }

    public async Task<IReadOnlyCollection<CommissionEarningResult>> GetEarningsAsync(
        Guid? branchId,
        Guid? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    )
    {
        ValidateRange(from, to);
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        if (branchId is Guid branch)
            AttendanceAccessService.EnsureReadable(access, branch);
        var query = db
            .EmployeeCommissions.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && access.ReadableBranchIds.Contains(x.BranchId)
                && x.LocalBusinessDate >= from
                && x.LocalBusinessDate <= to
            );
        if (branchId.HasValue)
            query = query.Where(x => x.BranchId == branchId);
        if (employeeId.HasValue)
            query = query.Where(x => x.EmployeeId == employeeId);
        return await query
            .OrderByDescending(x => x.LocalBusinessDate)
            .ThenBy(x => x.Employee.Code)
            .ThenBy(x => x.Id)
            .Select(x => new CommissionEarningResult(
                x.Id,
                x.BranchId,
                x.EmployeeId,
                x.Employee.Code,
                x.Employee.NameEnglish,
                x.InvoiceId,
                x.InvoiceLineId,
                x.CommissionRuleId,
                x.ReversesCommissionId,
                x.LocalBusinessDate,
                x.Status,
                x.CalculationMethodSnapshot,
                x.BasisSnapshot,
                x.BasisAmount,
                x.RuleValue,
                x.ContributionPercentage,
                x.CommissionAmount,
                x.Invoice.CurrencyCodeSnapshot,
                x.Invoice.CurrencyDecimalDigitsSnapshot,
                x.EarnedAtUtc,
                x.Reason
            ))
            .ToListAsync(token);
    }

    public async Task<CommissionGenerationResult> GenerateAsync(
        Guid branchId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    )
    {
        ValidateRange(from, to);
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        AttendanceAccessService.EnsureManageable(access, branchId);
        var currency = await db
            .Branches.AsNoTracking()
            .Where(x => x.Id == branchId && x.SalonId == scope.SalonId && x.DeletedAtUtc == null)
            .Select(x => new
            {
                Code = x.Settings.CurrencyCode ?? x.Salon.Settings.CurrencyCode,
                Digits = x.Settings.CurrencyDecimalDigits ?? x.Salon.Settings.CurrencyDecimalDigits,
            })
            .SingleOrDefaultAsync(token)
            ?? throw new CommissionNotFoundException("Commission branch not found.");
        var assignments = await db
            .InvoiceLineEmployees.Include(x => x.InvoiceLine)
                .ThenInclude(x => x.Invoice)
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.InvoiceLine.Invoice.BranchId == branchId
                && x.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted
                && x.InvoiceLine.Invoice.LocalBusinessDate >= from
                && x.InvoiceLine.Invoice.LocalBusinessDate <= to
                && (
                    x.InvoiceLine.LineType == InvoiceLineTypes.Service
                    || x.InvoiceLine.LineType == InvoiceLineTypes.Product
                )
                && !db.EmployeeCommissions.Any(c =>
                    c.SalonId == scope.SalonId
                    && c.InvoiceLineEmployeeId == x.Id
                    && c.ReversesCommissionId == null
                )
            )
            .ToListAsync(token);
        var rules = await db
            .CommissionRules.AsNoTracking()
            .Where(x =>
                x.SalonId == scope.SalonId
                && x.IsActive
                && x.DeletedAtUtc == null
                && x.EffectiveFrom <= to
                && (x.EffectiveTo == null || x.EffectiveTo >= from)
                && (x.BranchId == null || x.BranchId == branchId)
            )
            .ToListAsync(token);
        var lineCounts = assignments
            .GroupBy(x => x.InvoiceLineId)
            .ToDictionary(x => x.Key, x => x.Count());
        var created = new List<EmployeeCommission>();
        foreach (var assignment in assignments)
        {
            var line = assignment.InvoiceLine;
            var invoice = line.Invoice;
            var rule = SelectRule(rules, assignment.EmployeeId, line, invoice.LocalBusinessDate);
            if (rule is null)
                continue;
            var basis = rule.Basis switch
            {
                CommissionBases.Gross => line.GrossAmount,
                CommissionBases.NetBeforeTax => line.DiscountedAmount,
                CommissionBases.NetAfterTax => line.LineTotalAmount,
                _ => 0m,
            };
            var contribution =
                assignment.ContributionMethod == AppointmentContributionMethods.Percentage
                    ? assignment.ContributionValue ?? 0m
                : lineCounts[assignment.InvoiceLineId] == 0 ? 0m
                : 100m / lineCounts[assignment.InvoiceLineId];
            var contributedBasis = basis * contribution / 100m;
            var amount =
                rule.CalculationMethod == CommissionCalculationMethods.Percentage
                    ? contributedBasis * rule.Value / 100m
                    : rule.Value * contribution / 100m;
            amount = decimal.Round(
                amount,
                invoice.CurrencyDecimalDigitsSnapshot,
                MidpointRounding.AwayFromZero
            );
            if (amount <= 0)
                continue;
            created.Add(
                new EmployeeCommission
                {
                    SalonId = scope.SalonId,
                    BranchId = branchId,
                    EmployeeId = assignment.EmployeeId,
                    InvoiceId = assignment.InvoiceId,
                    InvoiceLineId = assignment.InvoiceLineId,
                    InvoiceLineEmployeeId = assignment.Id,
                    CommissionRuleId = rule.Id,
                    LocalBusinessDate = invoice.LocalBusinessDate,
                    Status = EmployeeCommissionStatuses.Earned,
                    CalculationMethodSnapshot = rule.CalculationMethod,
                    BasisSnapshot = rule.Basis,
                    BasisAmount = basis,
                    RuleValue = rule.Value,
                    ContributionPercentage = contribution,
                    CommissionAmount = amount,
                    EarnedAtUtc = DateTime.UtcNow,
                    CreatedByUserId = scope.UserId,
                }
            );
        }
        db.EmployeeCommissions.AddRange(created);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException)
        {
            // Do managers same range generate karein to DB uniqueness winner decide karega;
            // loser ko generic 500 ke bajay clean conflict milna chahiye.
            db.ChangeTracker.Clear();
            throw new CommissionConflictException(
                "Commission earnings were generated concurrently. Refresh and retry."
            );
        }
        return new(
            assignments.Count,
            created.Count,
            created.Sum(x => x.CommissionAmount),
            currency.Code,
            currency.Digits
        );
    }

    public async Task<CommissionEarningResult> ReverseAsync(
        Guid id,
        string reason,
        CancellationToken token = default
    )
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
            throw new CommissionValidationException(
                "Reversal reason is required and cannot exceed 1000 characters."
            );
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        var source =
            await db
                .EmployeeCommissions.Include(x => x.Employee)
                .Include(x => x.Invoice)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == id
                        && x.SalonId == scope.SalonId
                        && x.Status == EmployeeCommissionStatuses.Earned,
                    token
                )
            ?? throw new CommissionNotFoundException("Commission earning not found.");
        AttendanceAccessService.EnsureManageable(access, source.BranchId);
        if (
            await db.EmployeeCommissions.AnyAsync(
                x => x.SalonId == scope.SalonId && x.ReversesCommissionId == source.Id,
                token
            )
        )
            throw new CommissionConflictException("Commission earning is already reversed.");
        var reversal = new EmployeeCommission
        {
            SalonId = source.SalonId,
            BranchId = source.BranchId,
            EmployeeId = source.EmployeeId,
            InvoiceId = source.InvoiceId,
            InvoiceLineId = source.InvoiceLineId,
            InvoiceLineEmployeeId = source.InvoiceLineEmployeeId,
            CommissionRuleId = source.CommissionRuleId,
            ReversesCommissionId = source.Id,
            LocalBusinessDate = source.LocalBusinessDate,
            Status = EmployeeCommissionStatuses.Reversed,
            CalculationMethodSnapshot = source.CalculationMethodSnapshot,
            BasisSnapshot = source.BasisSnapshot,
            BasisAmount = source.BasisAmount,
            RuleValue = source.RuleValue,
            ContributionPercentage = source.ContributionPercentage,
            CommissionAmount = -source.CommissionAmount,
            EarnedAtUtc = DateTime.UtcNow,
            Reason = reason.Trim(),
            CreatedByUserId = scope.UserId,
            Employee = source.Employee,
        };
        db.EmployeeCommissions.Add(reversal);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new CommissionConflictException("Commission earning is already reversed.");
        }
        return new(
            reversal.Id,
            reversal.BranchId,
            reversal.EmployeeId,
            source.Employee.Code,
            source.Employee.NameEnglish,
            reversal.InvoiceId,
            reversal.InvoiceLineId,
            reversal.CommissionRuleId,
            reversal.ReversesCommissionId,
            reversal.LocalBusinessDate,
            reversal.Status,
            reversal.CalculationMethodSnapshot,
            reversal.BasisSnapshot,
            reversal.BasisAmount,
            reversal.RuleValue,
            reversal.ContributionPercentage,
            reversal.CommissionAmount,
            source.Invoice.CurrencyCodeSnapshot,
            source.Invoice.CurrencyDecimalDigitsSnapshot,
            reversal.EarnedAtUtc,
            reversal.Reason
        );
    }

    private async Task ValidateReferences(
        Guid salonId,
        SaveCommissionRuleCommand c,
        AttendanceAccessSnapshot access,
        CancellationToken token
    )
    {
        if (
            c.EmployeeId.HasValue
            && !await db.Employees.AnyAsync(
                x =>
                    x.Id == c.EmployeeId
                    && x.SalonId == salonId
                    && x.IsActive
                    && x.DeletedAtUtc == null
                    && x.BranchAssignments.Any(a =>
                        a.IsActive
                        && a.DeletedAtUtc == null
                        && access.ManageableBranchIds.Contains(a.BranchId)
                    ),
                token
            )
        )
            throw new CommissionNotFoundException("Employee not found.");
        if (
            c.ServiceId.HasValue
            && !await db.Services.AnyAsync(
                x =>
                    x.Id == c.ServiceId
                    && x.SalonId == salonId
                    && x.IsActive
                    && x.DeletedAtUtc == null
                    && x.Category.IsActive
                    && x.Category.DeletedAtUtc == null,
                token
            )
        )
            throw new CommissionNotFoundException("Service not found.");
        if (
            c.ProductId.HasValue
            && !await db.Products.AnyAsync(
                x =>
                    x.Id == c.ProductId
                    && x.SalonId == salonId
                    && x.IsActive
                    && x.DeletedAtUtc == null,
                token
            )
        )
            throw new CommissionNotFoundException("Product not found.");
    }

    private static CommissionRule? SelectRule(
        IEnumerable<CommissionRule> rules,
        Guid employeeId,
        InvoiceLine line,
        DateOnly date
    ) =>
        rules
            .Where(x =>
                x.EffectiveFrom <= date
                && (x.EffectiveTo == null || x.EffectiveTo >= date)
                && (x.EmployeeId == null || x.EmployeeId == employeeId)
                && (
                    (
                        line.LineType == InvoiceLineTypes.Service
                        && x.AppliesTo is CommissionAppliesTo.Service or CommissionAppliesTo.All
                        && x.ProductId == null
                        && (x.ServiceId == null || x.ServiceId == line.ServiceId)
                    )
                    || (
                        line.LineType == InvoiceLineTypes.Product
                        && x.AppliesTo is CommissionAppliesTo.Product or CommissionAppliesTo.All
                        && x.ServiceId == null
                        && (x.ProductId == null || x.ProductId == line.ProductId)
                    )
                )
            )
            .OrderByDescending(x =>
                (x.BranchId.HasValue ? 1 : 0)
                + (x.EmployeeId.HasValue ? 1 : 0)
                + (x.ServiceId.HasValue || x.ProductId.HasValue ? 1 : 0)
            )
            .ThenByDescending(x => x.Priority)
            .ThenByDescending(x => x.EffectiveFrom)
            .ThenBy(x => x.Code)
            .FirstOrDefault();

    private static void ValidateRule(SaveCommissionRuleCommand c)
    {
        var applies = Normalize(c.AppliesTo);
        var method = Normalize(c.CalculationMethod);
        var basis = Normalize(c.Basis);
        if (
            string.IsNullOrWhiteSpace(c.Code)
            || c.Code.Trim().Length > 50
            || string.IsNullOrWhiteSpace(c.Name)
            || c.Name.Trim().Length > 160
        )
            throw new CommissionValidationException("Valid rule code and name are required.");
        if (
            applies
                is not (
                    CommissionAppliesTo.Service
                    or CommissionAppliesTo.Product
                    or CommissionAppliesTo.All
                )
            || method
                is not (
                    CommissionCalculationMethods.Percentage
                    or CommissionCalculationMethods.Fixed
                )
            || basis
                is not (
                    CommissionBases.Gross
                    or CommissionBases.NetBeforeTax
                    or CommissionBases.NetAfterTax
                )
        )
            throw new CommissionValidationException(
                "Invalid commission rule type, method, or basis."
            );
        if (
            c.Value < 0
            || (method == CommissionCalculationMethods.Percentage && c.Value > 100)
            || c.Priority is < 0 or > 9999
            || (c.EffectiveTo.HasValue && c.EffectiveTo < c.EffectiveFrom)
        )
            throw new CommissionValidationException(
                "Invalid commission value, priority, or effective dates."
            );
        if (
            (applies == CommissionAppliesTo.Service && c.ProductId.HasValue)
            || (applies == CommissionAppliesTo.Product && c.ServiceId.HasValue)
            || (
                applies == CommissionAppliesTo.All && (c.ServiceId.HasValue || c.ProductId.HasValue)
            )
        )
            throw new CommissionValidationException(
                "Rule item target does not match applies-to type."
            );
    }

    private static void ValidateRange(DateOnly from, DateOnly to)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366)
            throw new CommissionValidationException("Invalid date range.");
    }

    private static string Normalize(string value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

    private static CommissionRuleResult MapRule(CommissionRule x) =>
        new(
            x.Id,
            x.BranchId,
            x.EmployeeId,
            x.ServiceId,
            x.ProductId,
            x.Code,
            x.Name,
            x.AppliesTo,
            x.CalculationMethod,
            x.Basis,
            x.Value,
            x.EffectiveFrom,
            x.EffectiveTo,
            x.Priority,
            x.IsActive,
            x.VersionNumber
        );
}
