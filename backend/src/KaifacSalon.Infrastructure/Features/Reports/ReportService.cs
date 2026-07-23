using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Reports;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Reports;

public sealed class ReportService(KaifacSalonDbContext dbContext, ICurrentUserContext currentUserContext) : IReportService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<OperationalReportResult> GetOperationalAsync(DateOnly from, DateOnly to, CancellationToken token = default)
    {
        if (from > to || to.DayNumber - from.DayNumber > 366)
            throw new ArgumentException("Report date range must be valid and no longer than 367 days.");
        if (!_currentUserContext.IsAuthenticated || _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId || _currentUserContext.BranchId is not Guid branchId)
            throw new UnauthorizedAccessException("An authenticated branch context is required.");

        var branch = await _dbContext.Branches.AsNoTracking()
            .Where(item => item.Id == branchId && item.SalonId == salonId && item.IsActive && item.DeletedAtUtc == null &&
                _dbContext.UserBranchAccess.Any(access => access.BranchId == item.Id && access.UserId == userId && access.IsActive))
            .Select(item => new { item.Id, item.Code, item.Name, item.Salon.Settings.CurrencyCode, item.Salon.Settings.CurrencyDecimalDigits })
            .SingleOrDefaultAsync(token)
            ?? throw new KeyNotFoundException("Report branch was not found.");

        var invoices = _dbContext.SalonInvoices.AsNoTracking().Where(item =>
            item.SalonId == salonId && item.BranchId == branchId && item.Status == InvoiceStatuses.Posted &&
            item.LocalBusinessDate >= from && item.LocalBusinessDate <= to);
        var totals = await invoices.GroupBy(_ => 1).Select(group => new
        {
            Gross = group.Sum(item => item.GrossAmount),
            Discounts = group.Sum(item => item.LineAdjustmentAmount + item.InvoiceAdjustmentAmount),
            Tax = group.Sum(item => item.TaxAmount),
            Refunds = group.Sum(item => item.RefundedAmount),
            Net = group.Sum(item => item.GrandTotalAmount - item.RefundedAmount),
            Count = group.Count()
        }).SingleOrDefaultAsync(token);

        var appointmentStatuses = await _dbContext.Appointments.AsNoTracking()
            .Where(item => item.SalonId == salonId && item.BranchId == branchId && item.DeletedAtUtc == null &&
                item.LocalAppointmentDate >= from && item.LocalAppointmentDate <= to)
            .GroupBy(item => item.Status)
            .Select(group => new ReportValueResult(group.Key, 0, group.Count()))
            .OrderBy(item => item.Code).ToArrayAsync(token);
        var payments = await _dbContext.InvoicePayments.AsNoTracking()
            .Where(item => item.SalonId == salonId && item.BranchId == branchId && item.Status == InvoicePaymentStatuses.Succeeded &&
                item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => item.MethodNameSnapshot)
            .Select(group => new ReportValueResult(group.Key,
                group.Sum(item => item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount), group.Count()))
            .OrderByDescending(item => item.Value).ToArrayAsync(token);

        var dailySales = await invoices.GroupBy(item => item.LocalBusinessDate)
            .Select(group => new ReportPeriodResult(group.Key, group.Count(), group.Sum(item => item.GrossAmount),
                group.Sum(item => item.LineAdjustmentAmount + item.InvoiceAdjustmentAmount), group.Sum(item => item.TaxAmount),
                group.Sum(item => item.RefundedAmount), group.Sum(item => item.GrandTotalAmount - item.RefundedAmount)))
            .OrderBy(item => item.Date).ToArrayAsync(token);
        var lines = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == salonId &&
            item.Invoice.BranchId == branchId && item.Invoice.Status == InvoiceStatuses.Posted &&
            item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to);
        var topServices = await lines.Where(item => item.LineType == InvoiceLineTypes.Service)
            .GroupBy(item => item.ItemNameEnglishSnapshot)
            .Select(group => new ReportValueResult(group.Key, group.Sum(item => item.LineTotalAmount), group.Count()))
            .OrderByDescending(item => item.Value).Take(10).ToArrayAsync(token);
        var topProducts = await lines.Where(item => item.LineType == InvoiceLineTypes.Product)
            .GroupBy(item => item.ItemNameEnglishSnapshot)
            .Select(group => new ReportValueResult(group.Key, group.Sum(item => item.LineTotalAmount), group.Count()))
            .OrderByDescending(item => item.Value).Take(10).ToArrayAsync(token);
        var topEmployees = await _dbContext.InvoiceLineEmployees.AsNoTracking()
            .Where(item => item.SalonId == salonId && item.IsPrimary && item.InvoiceLine.Invoice.BranchId == branchId &&
                item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                item.InvoiceLine.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => item.EmployeeNameEnglishSnapshot)
            .Select(group => new ReportValueResult(group.Key, group.Sum(item => item.InvoiceLine.LineTotalAmount), group.Count()))
            .OrderByDescending(item => item.Value).Take(10).ToArrayAsync(token);
        var lowStockCount = await _dbContext.BranchStockBalances.AsNoTracking().CountAsync(balance =>
            balance.SalonId == salonId && balance.BranchId == branchId && balance.Product.IsActive && balance.Product.DeletedAtUtc == null &&
            _dbContext.BranchProductSettings.Any(setting => setting.BranchId == branchId && setting.ProductId == balance.ProductId &&
                setting.ReorderLevel > 0 && balance.QuantityOnHand - balance.QuantityReserved <= setting.ReorderLevel), token);

        return new OperationalReportResult(branch.Id, branch.Code, branch.Name, from, to, branch.CurrencyCode,
            branch.CurrencyDecimalDigits, totals?.Gross ?? 0, totals?.Discounts ?? 0, totals?.Tax ?? 0,
            totals?.Refunds ?? 0, totals?.Net ?? 0, totals?.Count ?? 0,
            appointmentStatuses.Sum(item => item.Count), appointmentStatuses, payments, dailySales,
            topServices, topProducts, topEmployees, lowStockCount);
    }
}
