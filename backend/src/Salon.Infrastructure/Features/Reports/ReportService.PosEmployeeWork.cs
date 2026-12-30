using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Reports;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Pos;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    public async Task<PosEmployeeWorkResult> GetPosEmployeeWorkAsync(
        DateOnly from, DateOnly to, long? employeeId, long? serviceId, int page,
        CancellationToken token = default, int pageSize = 50)
    {
        if (from > to || to.DayNumber - from.DayNumber > 30 ||
            employeeId is <= 0 || serviceId is <= 0 || page is < 1 or > 100000 ||
            pageSize is < 1 or > 5000)
            throw new ArgumentException("Select a valid date range of up to 31 days and valid filters.");

        var posScope = _posAccessService.GetScope();
        var posAccess = await _posAccessService.GetAccessAsync(posScope, token);
        var currentBranchId = PosAccessService.RequireCurrentBranch(posScope, posAccess);
        PosAccessService.EnsureReadable(posAccess, currentBranchId);
        var branch = await GetCurrentReportBranchAsync(token);
        var userId = _currentUserContext.UserId!.Value;
        var reportPermissions = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on assignment.RoleId equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == userId && assignment.SalonId == branch.SalonId &&
                  assignment.IsActive && assignment.Role.SalonId == branch.SalonId &&
                  assignment.Role.IsActive &&
                  assignment.Role.DeletedAtUtc == null && permission.IsActive &&
                  permission.DeletedAtUtc == null &&
                  (permission.Code == ReportPermissionCodes.View ||
                   permission.Code == ReportPermissionCodes.Export) &&
                  ((assignment.ScopeType == "SALON" && assignment.ScopeId == branch.SalonId) ||
                   (assignment.ScopeType == "BRANCH" && assignment.ScopeId == branch.BranchId))
            select permission.Code).Distinct().ToArrayAsync(token);
        var canViewBranch = reportPermissions.Contains(ReportPermissionCodes.View);
        var canExportBranch = canViewBranch &&
            reportPermissions.Contains(ReportPermissionCodes.Export);

        var baseQuery = _dbContext.InvoiceLineEmployees.AsNoTracking().Where(item =>
            item.SalonId == branch.SalonId && item.IsPrimary &&
            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
            item.InvoiceLine.Invoice.LocalBusinessDate <= to &&
            (canViewBranch || item.InvoiceLine.Invoice.CreatedByUserId == userId));

        var employees = await baseQuery
            .Select(item => new { item.EmployeeId, item.EmployeeNameEnglishSnapshot })
            .Distinct().OrderBy(item => item.EmployeeNameEnglishSnapshot)
            .Select(item => new ReportFilterOption(item.EmployeeId.ToString(),
                item.EmployeeNameEnglishSnapshot)).ToArrayAsync(token);
        var services = await baseQuery.Where(item => item.InvoiceLine.ServiceId != null)
            .Select(item => new { item.InvoiceLine.ServiceId, item.InvoiceLine.ItemNameEnglishSnapshot })
            .Distinct().OrderBy(item => item.ItemNameEnglishSnapshot)
            .Select(item => new ReportFilterOption(item.ServiceId!.Value.ToString(),
                item.ItemNameEnglishSnapshot)).ToArrayAsync(token);

        var matchingServiceLineIds = MatchingServiceLineIds(serviceId.GetValueOrDefault());
        var filtered = baseQuery.Where(item =>
            (!employeeId.HasValue || item.EmployeeId == employeeId.Value) &&
            (!serviceId.HasValue || matchingServiceLineIds.Contains(item.InvoiceLineId)));
        var summarySource = from item in filtered
            join line in _dbContext.InvoiceLines.AsNoTracking()
                on new { Id = item.InvoiceLineId, item.SalonId, item.InvoiceId }
                equals new { line.Id, line.SalonId, line.InvoiceId }
            select new
            {
                item.EmployeeId,
                item.EmployeeNameEnglishSnapshot,
                line.ServiceId,
                line.ItemNameEnglishSnapshot,
                line.Quantity,
                line.GrossAmount,
                Discount = line.LineAdjustmentAmount + line.AllocatedInvoiceAdjustmentAmount,
                line.LineTotalAmount
            };
        var summary = await summarySource.GroupBy(item => new
            {
                item.EmployeeId,
                item.EmployeeNameEnglishSnapshot,
                item.ServiceId,
                item.ItemNameEnglishSnapshot
            })
            .OrderBy(group => group.Key.EmployeeNameEnglishSnapshot)
            .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
            .Select(group => new PosEmployeeWorkRow(
                group.Key.EmployeeId, group.Key.EmployeeNameEnglishSnapshot,
                group.Key.ServiceId, group.Key.ItemNameEnglishSnapshot,
                group.Count(), group.Sum(item => item.Quantity),
                group.Sum(item => item.GrossAmount),
                group.Sum(item => item.Discount),
                group.Sum(item => item.LineTotalAmount)))
            .ToArrayAsync(token);
        var totalDetails = await filtered.CountAsync(token);
        var detailRows = await filtered
            .OrderByDescending(item => item.InvoiceLine.Invoice.LocalBusinessDate)
            .ThenByDescending(item => item.InvoiceLine.InvoiceId)
            .ThenBy(item => item.InvoiceLineId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new
            {
                Detail = new PosEmployeeWorkDetail(
                    item.InvoiceLine.Invoice.LocalBusinessDate,
                    item.InvoiceLine.InvoiceId,
                    item.InvoiceLineId,
                    item.InvoiceLine.Invoice.InvoiceNumber ?? item.InvoiceLine.InvoiceId.ToString(),
                    item.EmployeeId, item.EmployeeNameEnglishSnapshot,
                    item.InvoiceLine.ServiceId, item.InvoiceLine.ItemNameEnglishSnapshot,
                    item.InvoiceLine.Quantity, item.InvoiceLine.GrossAmount,
                    item.InvoiceLine.LineAdjustmentAmount +
                        item.InvoiceLine.AllocatedInvoiceAdjustmentAmount,
                    item.InvoiceLine.LineTotalAmount),
                item.InvoiceLine.Invoice.PostedAtUtc,
                item.InvoiceLine.Invoice.TimeZoneIdSnapshot
            })
            .ToArrayAsync(token);
        var details = detailRows.Select(row => row.Detail with
        {
            InvoiceLocalDateTime = GetInvoiceLocalDateTime(row.PostedAtUtc, row.TimeZoneIdSnapshot)
        }).ToArray();

        return new PosEmployeeWorkResult(from, to, branch.CurrencyCode,
            branch.CurrencyDigits, canViewBranch, canExportBranch, totalDetails, employees, services,
            summary, details);
    }
    // A legacy invoice without a usable timezone keeps the business date;
    // never invent a local time or fail the rest of the report.
    private static DateTime? GetInvoiceLocalDateTime(DateTime? postedAtUtc, string? timezoneId)
    {
        if (!postedAtUtc.HasValue || string.IsNullOrWhiteSpace(timezoneId)) return null;
        try
        {
            return ReportFinancialTime.LocalDateTime(postedAtUtc.Value,
                PosBranchRuntimeResolver.ResolveTimeZone(timezoneId));
        }
        catch (PosConflictException)
        {
            return null;
        }
    }

}
