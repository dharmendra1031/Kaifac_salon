using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed class ReportService(SalonDbContext dbContext, ICurrentUserContext currentUserContext) : IReportService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<TabularReportResult> GetTabularReportAsync(string reportKey, DateOnly from, DateOnly to, DateTime asOfUtc, int page, int pageSize, CancellationToken token = default)
    {
        ValidateRange(from, to);
        if (page < 1) throw new ArgumentException("Page must be at least 1.");
        if (pageSize is < 1 or > 200) throw new ArgumentException("Page size must be between 1 and 200.");
        asOfUtc = asOfUtc.Kind switch
        {
            DateTimeKind.Utc => asOfUtc,
            DateTimeKind.Local => asOfUtc.ToUniversalTime(),
            _ => DateTime.SpecifyKind(asOfUtc, DateTimeKind.Utc)
        };
        if (asOfUtc > DateTime.UtcNow.AddMinutes(1))
            throw new ArgumentException("Report snapshot time cannot be in the future.");
        var branch = await GetCurrentReportBranchAsync(token);
        var skip = (page - 1) * pageSize;
        var appointments = _dbContext.Appointments.AsNoTracking().Where(item => item.SalonId == branch.SalonId &&
            item.BranchId == branch.BranchId && item.DeletedAtUtc == null && item.CreatedAtUtc <= asOfUtc && item.LocalAppointmentDate >= from && item.LocalAppointmentDate <= to);
        TabularReportRowResult[] rows;
        int totalCount;
        switch (reportKey)
        {
            case "appointment-register":
                totalCount = await appointments.CountAsync(token);
                rows = await appointments.OrderBy(item => item.LocalAppointmentDate).ThenBy(item => item.LocalStartTimeSnapshot)
                    .Skip(skip).Take(pageSize).Select(item => new TabularReportRowResult(item.AppointmentNumber,
                        item.Customer != null ? item.Customer.FullName : item.GuestName ?? "Guest", item.Status + " / " + item.Source,
                        item.Services.Count(service => service.DeletedAtUtc == null), 0, 0)).ToArrayAsync(token);
                break;
            case "appointment-status":
                var statusQuery = appointments.GroupBy(item => item.Status);
                totalCount = await statusQuery.CountAsync(token); rows = await statusQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Appointment status", group.Count(), 0, 0)).ToArrayAsync(token); break;
            case "appointment-source":
                var sourceQuery = appointments.GroupBy(item => item.Source);
                totalCount = await sourceQuery.CountAsync(token); rows = await sourceQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Booking source", group.Count(), 0, 0)).ToArrayAsync(token); break;
            case "appointment-cancellations":
                var cancellationQuery = appointments.Where(item => item.Status == AppointmentStatuses.Cancelled || item.Status == AppointmentStatuses.NoShow)
                    .GroupBy(item => new { item.Status, Reason = item.CancellationReason ?? item.NoShowReason ?? "Not specified" });
                totalCount = await cancellationQuery.CountAsync(token); rows = await cancellationQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Status + ":" + group.Key.Reason, group.Key.Reason, group.Key.Status, group.Count(), 0, 0)).ToArrayAsync(token); break;
            case "appointment-completion":
                var completionGroups = appointments.GroupBy(item => item.LocalAppointmentDate);
                totalCount = await completionGroups.CountAsync(token);
                var completionPage = await completionGroups.Select(group => new { Date = group.Key, Completed = group.Count(item => item.Status == AppointmentStatuses.Completed), Total = group.Count() }).OrderBy(item => item.Date).Skip(skip).Take(pageSize).ToArrayAsync(token);
                rows = completionPage.Select(item => new TabularReportRowResult(item.Date.ToString("yyyy-MM-dd"), item.Date.ToString("yyyy-MM-dd"), "Completed appointments", item.Completed, item.Total, 0)).ToArray(); break;
            case "service-performance":
                var serviceQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.LineType == InvoiceLineTypes.Service && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await serviceQuery.CountAsync(token); rows = await serviceQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, "Service sales", (int)group.Sum(item => item.Quantity), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;
            case "service-category-performance":
                var categoryQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.ServiceId != null && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.Service!.Category.Code, item.Service.Category.NameEnglish });
                totalCount = await categoryQuery.CountAsync(token); rows = await categoryQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Code, group.Key.NameEnglish, "Service category", group.Count(), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;
            case "package-performance":
                var packageQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.LineType == InvoiceLineTypes.Package && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await packageQuery.CountAsync(token); rows = await packageQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, "Package sales", group.Count(), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.Quantity))).ToArrayAsync(token); break;
            case "new-customers":
                var newCustomerQuery = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoiceStatuses.Posted && item.CustomerId != null && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to &&
                        !_dbContext.SalonInvoices.Any(previous => previous.SalonId == item.SalonId && previous.CreatedAtUtc <= asOfUtc && previous.BranchId == item.BranchId && previous.Status == InvoiceStatuses.Posted && previous.CustomerId == item.CustomerId && previous.LocalBusinessDate < from))
                    .GroupBy(item => new { item.CustomerId, item.CustomerCodeSnapshot, item.CustomerNameSnapshot, item.CustomerMobileSnapshot });
                totalCount = await newCustomerQuery.CountAsync(token); rows = await newCustomerQuery.OrderBy(group => group.Key.CustomerNameSnapshot).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.CustomerId!.Value.ToString(), group.Key.CustomerNameSnapshot ?? "Customer", group.Key.CustomerMobileSnapshot ?? group.Key.CustomerCodeSnapshot ?? "", group.Count(), group.Sum(item => item.GrandTotalAmount - item.RefundedAmount), 0)).ToArrayAsync(token); break;
            case "returning-customers":
            case "customer-spending":
                var customerQuery = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoiceStatuses.Posted && item.CustomerId != null && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.CustomerId, item.CustomerCodeSnapshot, item.CustomerNameSnapshot }).Where(group => reportKey == "customer-spending" || group.Count() > 1);
                totalCount = await customerQuery.CountAsync(token); rows = await customerQuery.OrderByDescending(group => group.Sum(item => item.GrandTotalAmount - item.RefundedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.CustomerId!.Value.ToString(), group.Key.CustomerNameSnapshot ?? "Customer", group.Key.CustomerCodeSnapshot ?? "", group.Count(), group.Sum(item => item.GrandTotalAmount - item.RefundedAmount), 0)).ToArrayAsync(token); break;
            case "membership-performance":
                var membershipQuery = _dbContext.MembershipSubscriptions.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.PurchaseBranchId == branch.BranchId && item.PurchaseDate >= from && item.PurchaseDate <= to)
                    .GroupBy(item => new { item.PlanCodeSnapshot, item.PlanNameEnglishSnapshot });
                totalCount = await membershipQuery.CountAsync(token); rows = await membershipQuery.OrderByDescending(group => group.Sum(item => item.PaidAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.PlanCodeSnapshot, group.Key.PlanNameEnglishSnapshot, "Membership sales", group.Count(), group.Sum(item => item.PaidAmount), group.Sum(item => item.DiscountPercentageSnapshot))).ToArrayAsync(token); break;
            case "loyalty-activity":
                var loyaltyStart = from.ToDateTime(TimeOnly.MinValue); var loyaltyEnd = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
                var loyaltyQuery = _dbContext.LoyaltyTransactions.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.OccurredAtUtc >= loyaltyStart && item.OccurredAtUtc < loyaltyEnd)
                    .GroupBy(item => item.TransactionType);
                totalCount = await loyaltyQuery.CountAsync(token); rows = await loyaltyQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Loyalty transactions", group.Count(), group.Sum(item => item.PointsDelta), 0)).ToArrayAsync(token); break;
            case "employee-sales":
                var employeeSalesQuery = _dbContext.InvoiceLineEmployees.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc && item.IsPrimary && item.InvoiceLine.Invoice.BranchId == branch.BranchId && item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.LineType == InvoiceLineTypes.Service && item.InvoiceLine.Invoice.LocalBusinessDate >= from && item.InvoiceLine.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.EmployeeCodeSnapshot, item.EmployeeNameEnglishSnapshot });
                totalCount = await employeeSalesQuery.CountAsync(token); rows = await employeeSalesQuery.OrderByDescending(group => group.Sum(item => item.InvoiceLine.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.EmployeeCodeSnapshot, group.Key.EmployeeNameEnglishSnapshot, "Primary service sales", group.Count(), group.Sum(item => item.InvoiceLine.DiscountedAmount), 0)).ToArrayAsync(token); break;
            case "commission-performance":
                var commissionQuery = _dbContext.EmployeeCommissions.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.Employee.Code, item.Employee.NameEnglish });
                totalCount = await commissionQuery.CountAsync(token); rows = await commissionQuery.OrderByDescending(group => group.Sum(item => item.CommissionAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Code, group.Key.NameEnglish, "Commission", group.Count(), group.Sum(item => item.CommissionAmount), group.Sum(item => item.BasisAmount))).ToArrayAsync(token); break;
            case "attendance-summary":
                var attendanceQuery = _dbContext.AttendanceRecords.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.LocalAttendanceDate >= from && item.LocalAttendanceDate <= to)
                    .GroupBy(item => new { item.Employee.Code, item.Employee.NameEnglish });
                totalCount = await attendanceQuery.CountAsync(token); rows = await attendanceQuery.OrderByDescending(group => group.Sum(item => item.WorkedMinutes)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Code, group.Key.NameEnglish, "Attendance", group.Count(), group.Sum(item => item.WorkedMinutes), group.Sum(item => item.OvertimeMinutes))).ToArrayAsync(token); break;
            case "payroll-summary":
                var payrollQuery = _dbContext.PayrollEntries.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.PayrollPeriod.StartDate <= to && item.PayrollPeriod.EndDate >= from && item.Employee.BranchAssignments.Any(assignment => assignment.BranchId == branch.BranchId && assignment.IsActive && assignment.DeletedAtUtc == null)).OrderBy(item => item.EmployeeNameSnapshot).ThenBy(item => item.Id)
                    .Select(item => new TabularReportRowResult(item.Id.ToString(), item.EmployeeNameSnapshot, item.PayrollPeriod.Status, item.AbsentDays, item.NetAmount, item.CommissionAmount));
                totalCount = await payrollQuery.CountAsync(token); rows = await payrollQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "product-performance":
                var productQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.LineType == InvoiceLineTypes.Product && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await productQuery.CountAsync(token); rows = await productQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, "Product sales", (int)group.Sum(item => item.Quantity), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.ProductTotalCostSnapshot ?? 0))).ToArrayAsync(token); break;
            case "stock-valuation":
                var valuationQuery = _dbContext.BranchStockBalances.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId).OrderByDescending(item => item.QuantityOnHand * item.AverageUnitCost).ThenBy(item => item.ProductId)
                    .Select(item => new TabularReportRowResult(item.ProductId.ToString(), item.Product.NameEnglish, item.Product.Code, (int)item.QuantityOnHand, item.QuantityOnHand * item.AverageUnitCost, item.AverageUnitCost));
                totalCount = await valuationQuery.CountAsync(token); rows = await valuationQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "low-stock":
                var lowStockQuery = _dbContext.BranchStockBalances.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId && item.Product.BranchSettings.Any(setting => setting.BranchId == branch.BranchId && setting.DeletedAtUtc == null && item.QuantityOnHand <= setting.ReorderLevel)).OrderBy(item => item.QuantityOnHand).ThenBy(item => item.ProductId)
                    .Select(item => new TabularReportRowResult(item.ProductId.ToString(), item.Product.NameEnglish, item.Product.Code, (int)item.QuantityOnHand, item.AverageUnitCost, 0));
                totalCount = await lowStockQuery.CountAsync(token); rows = await lowStockQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "stock-movement":
                var movementQuery = _dbContext.StockMovements.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.StockTransaction.LocalBusinessDate >= from && item.StockTransaction.LocalBusinessDate <= to).OrderByDescending(item => item.OccurredAtUtc).ThenBy(item => item.Id)
                    .Select(item => new TabularReportRowResult(item.Id.ToString(), item.Product.NameEnglish, item.StockTransaction.TransactionType, 1, item.QuantityDelta, item.QuantityAfter));
                totalCount = await movementQuery.CountAsync(token); rows = await movementQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "purchase-performance":
                var purchaseQuery = _dbContext.PurchaseOrders.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.LocalOrderDate >= from && item.LocalOrderDate <= to)
                    .GroupBy(item => new { item.SupplierCodeSnapshot, item.SupplierNameEnglishSnapshot });
                totalCount = await purchaseQuery.CountAsync(token); rows = await purchaseQuery.OrderByDescending(group => group.Sum(item => item.TotalAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.SupplierCodeSnapshot, group.Key.SupplierNameEnglishSnapshot, "Purchase orders", group.Count(), group.Sum(item => item.TotalAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;
            case "sales-summary":
                var dailyGroups = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoiceStatuses.Posted && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to).GroupBy(item => item.LocalBusinessDate);
                totalCount = await dailyGroups.CountAsync(token);
                var dailyPage = await dailyGroups.Select(group => new { Date = group.Key, Count = group.Count(), Net = group.Sum(item => item.GrandTotalAmount - item.RefundedAmount), Refunds = group.Sum(item => item.RefundedAmount) }).OrderBy(item => item.Date).Skip(skip).Take(pageSize).ToArrayAsync(token);
                rows = dailyPage.Select(item => new TabularReportRowResult(item.Date.ToString("yyyy-MM-dd"), item.Date.ToString("yyyy-MM-dd"), "Daily sales", item.Count, item.Net, item.Refunds)).ToArray(); break;
            case "tax-summary":
                var taxPageGroups = _dbContext.InvoiceLineTaxComponents.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.BranchId == branch.BranchId && item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.Invoice.LocalBusinessDate >= from && item.InvoiceLine.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.ComponentCodeSnapshot, item.ComponentNameEnglishSnapshot, item.TaxRatePercentage });
                totalCount = await taxPageGroups.CountAsync(token);
                rows = await taxPageGroups.OrderBy(group => group.Key.ComponentCodeSnapshot).ThenBy(group => group.Key.TaxRatePercentage).Skip(skip).Take(pageSize)
                    .Select(group => new TabularReportRowResult(group.Key.ComponentCodeSnapshot, group.Key.ComponentNameEnglishSnapshot, group.Key.ComponentCodeSnapshot, group.Count(), group.Sum(item => item.TaxAmount), group.Sum(item => item.TaxableAmount))).ToArrayAsync(token); break;
            case "discount-performance":
                var discountPageQuery = _dbContext.InvoiceAdjustments.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to && item.CalculatedAmount > 0)
                    .GroupBy(item => item.AdjustmentType);
                totalCount = await discountPageQuery.CountAsync(token); rows = await discountPageQuery.OrderByDescending(group => group.Sum(item => item.CalculatedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Discount source", group.Count(), group.Sum(item => item.CalculatedAmount), group.Select(item => item.InvoiceId).Distinct().Count())).ToArrayAsync(token); break;
            case "payment-reconciliation":
                var paymentPageQuery = _dbContext.InvoicePayments.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoicePaymentStatuses.Succeeded && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.MethodCodeSnapshot, item.MethodNameSnapshot });
                totalCount = await paymentPageQuery.CountAsync(token); rows = await paymentPageQuery.OrderByDescending(group => group.Sum(item => item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.MethodCodeSnapshot, group.Key.MethodNameSnapshot, "Payment method", group.Count(), group.Sum(item => item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount), group.Where(item => item.Direction == InvoicePaymentDirections.Refund).Sum(item => item.Amount))).ToArrayAsync(token); break;
            case "refund-reconciliation":
                var refundGroups = _dbContext.InvoicePayments.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Direction == InvoicePaymentDirections.Refund && item.Status == InvoicePaymentStatuses.Succeeded && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to).GroupBy(item => item.Invoice.LocalBusinessDate);
                totalCount = await refundGroups.CountAsync(token);
                var refundPage = await refundGroups.Select(group => new { Date = group.Key, Count = group.Count(), Amount = group.Sum(item => item.Amount), Invoices = group.Select(item => item.InvoiceId).Distinct().Count() }).OrderBy(item => item.Date).Skip(skip).Take(pageSize).ToArrayAsync(token);
                rows = refundPage.Select(item => new TabularReportRowResult(item.Date.ToString("yyyy-MM-dd"), item.Date.ToString("yyyy-MM-dd"), "Refunds", item.Count, item.Amount, item.Invoices)).ToArray(); break;
            case "sales-performance":
                var salesPageQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.LineType, item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await salesPageQuery.CountAsync(token); rows = await salesPageQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.LineType + ":" + group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, group.Key.LineType, (int)group.Sum(item => item.Quantity), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.LineAdjustmentAmount + item.AllocatedInvoiceAdjustmentAmount))).ToArrayAsync(token); break;
            case "branch-performance":
                var branchRows = (await GetBranchPerformanceAsync(from, to, token)).Rows;
                totalCount = branchRows.Count; rows = branchRows.Skip(skip).Take(pageSize).Select(item => new TabularReportRowResult(item.BranchId.ToString(), item.BranchName, item.BranchCode + " / " + item.CurrencyCode, item.InvoiceCount, item.NetSales, item.Refunds)).ToArray(); break;
            default: throw new KeyNotFoundException($"Report '{reportKey}' was not found.");
        }
        return new TabularReportResult(reportKey, branch.BranchId, from, to, asOfUtc, branch.CurrencyCode, branch.CurrencyDigits, page, pageSize, totalCount, rows);
    }

    public async Task<RefundReconciliationResult> GetRefundReconciliationAsync(DateOnly from, DateOnly to, CancellationToken token = default)
    {
        ValidateRange(from, to);
        var branch = await GetCurrentReportBranchAsync(token);
        var refunds = _dbContext.InvoicePayments.AsNoTracking().Where(item => item.SalonId == branch.SalonId &&
            item.BranchId == branch.BranchId && item.Direction == InvoicePaymentDirections.Refund &&
            item.Status == InvoicePaymentStatuses.Succeeded && item.Invoice.Status == InvoiceStatuses.Posted &&
            item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to);
        var aggregates = await refunds.GroupBy(item => item.Invoice.LocalBusinessDate)
            .Select(group => new
            {
                Date = group.Key,
                RefundCount = group.Count(),
                RefundedAmount = group.Sum(item => item.Amount),
                InvoiceCount = group.Select(item => item.InvoiceId).Distinct().Count()
            })
            .ToArrayAsync(token);
        var rows = aggregates
            .Select(item => new RefundReconciliationRowResult(
                item.Date,
                item.RefundCount,
                item.RefundedAmount,
                item.InvoiceCount))
            .OrderBy(item => item.Date)
            .ToArray();
        return new RefundReconciliationResult(branch.BranchId, from, to, branch.CurrencyCode, branch.CurrencyDigits,
            rows.Sum(item => item.RefundedAmount), rows.Sum(item => item.RefundCount), rows);
    }

    public async Task<SalesPerformanceResult> GetSalesPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default)
    {
        ValidateRange(from, to);
        var branch = await GetCurrentReportBranchAsync(token);
        var aggregates = await _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId &&
                item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted &&
                item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => new { item.LineType, item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot })
            .Select(group => new
            {
                group.Key.LineType,
                group.Key.ItemCodeSnapshot,
                group.Key.ItemNameEnglishSnapshot,
                Quantity = group.Sum(item => item.Quantity),
                GrossSales = group.Sum(item => item.GrossAmount),
                DiscountAmount = group.Sum(item => item.LineAdjustmentAmount + item.AllocatedInvoiceAdjustmentAmount),
                NetSales = group.Sum(item => item.DiscountedAmount)
            })
            .ToArrayAsync(token);
        var rows = aggregates
            .Select(item => new SalesPerformanceRowResult(
                item.LineType,
                item.ItemCodeSnapshot,
                item.ItemNameEnglishSnapshot,
                item.Quantity,
                item.GrossSales,
                item.DiscountAmount,
                item.NetSales))
            .OrderByDescending(item => item.NetSales)
            .ThenBy(item => item.Code)
            .ToArray();
        return new SalesPerformanceResult(branch.BranchId, from, to, branch.CurrencyCode, branch.CurrencyDigits,
            rows.Sum(item => item.NetSales), rows);
    }

    public async Task<PaymentReconciliationResult> GetPaymentReconciliationAsync(DateOnly from, DateOnly to, CancellationToken token = default)
    {
        ValidateRange(from, to);
        var branch = await GetCurrentReportBranchAsync(token);
        var aggregates = await _dbContext.InvoicePayments.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId &&
                item.Status == InvoicePaymentStatuses.Succeeded && item.Invoice.Status == InvoiceStatuses.Posted &&
                item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => new { item.MethodCodeSnapshot, item.MethodNameSnapshot })
            .Select(group => new
            {
                group.Key.MethodCodeSnapshot,
                group.Key.MethodNameSnapshot,
                PaymentCount = group.Count(item => item.Direction == InvoicePaymentDirections.Payment),
                CollectedAmount = group.Where(item => item.Direction == InvoicePaymentDirections.Payment).Sum(item => item.Amount),
                RefundCount = group.Count(item => item.Direction == InvoicePaymentDirections.Refund),
                RefundedAmount = group.Where(item => item.Direction == InvoicePaymentDirections.Refund).Sum(item => item.Amount),
                NetCollected = group.Sum(item => item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount)
            })
            .ToArrayAsync(token);
        var rows = aggregates
            .Select(item => new PaymentReconciliationRowResult(
                item.MethodCodeSnapshot,
                item.MethodNameSnapshot,
                item.PaymentCount,
                item.CollectedAmount,
                item.RefundCount,
                item.RefundedAmount,
                item.NetCollected))
            .OrderByDescending(item => item.NetCollected)
            .ThenBy(item => item.MethodName)
            .ToArray();
        var collected = rows.Sum(item => item.CollectedAmount);
        var refunded = rows.Sum(item => item.RefundedAmount);
        return new PaymentReconciliationResult(branch.BranchId, from, to, branch.CurrencyCode, branch.CurrencyDigits,
            collected, refunded, collected - refunded, rows);
    }

    public async Task<DiscountPerformanceResult> GetDiscountPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default)
    {
        ValidateRange(from, to);
        var branch = await GetCurrentReportBranchAsync(token);
        var invoices = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId &&
            item.Status == InvoiceStatuses.Posted && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to);
        var gross = await invoices.SumAsync(item => (decimal?)item.GrossAmount, token) ?? 0;
        var aggregates = await _dbContext.InvoiceAdjustments.AsNoTracking().Where(item => item.SalonId == branch.SalonId &&
                item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted &&
                item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to && item.CalculatedAmount > 0)
            .GroupBy(item => item.AdjustmentType)
            .Select(group => new
            {
                AdjustmentType = group.Key,
                InvoiceCount = group.Select(item => item.InvoiceId).Distinct().Count(),
                AdjustmentCount = group.Count(),
                DiscountAmount = group.Sum(item => item.CalculatedAmount)
            })
            .ToArrayAsync(token);
        var rows = aggregates
            .Select(item => new DiscountPerformanceRowResult(
                item.AdjustmentType,
                item.InvoiceCount,
                item.AdjustmentCount,
                item.DiscountAmount))
            .OrderByDescending(item => item.DiscountAmount)
            .ThenBy(item => item.AdjustmentType)
            .ToArray();
        var discount = rows.Sum(item => item.DiscountAmount);
        return new DiscountPerformanceResult(branch.BranchId, from, to, branch.CurrencyCode, branch.CurrencyDigits,
            gross, discount, gross - discount, rows);
    }

    public async Task<TaxSummaryResult> GetTaxSummaryAsync(DateOnly from, DateOnly to, CancellationToken token = default)
    {
        ValidateRange(from, to);
        var branch = await GetCurrentReportBranchAsync(token);
        var aggregates = await _dbContext.InvoiceLineTaxComponents.AsNoTracking().Where(item => item.SalonId == branch.SalonId &&
                item.InvoiceLine.Invoice.BranchId == branch.BranchId && item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                item.InvoiceLine.Invoice.LocalBusinessDate >= from && item.InvoiceLine.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => new { item.ComponentCodeSnapshot, item.ComponentNameEnglishSnapshot, item.ComponentNameArabicSnapshot, item.TaxRatePercentage })
            .Select(group => new
            {
                group.Key.ComponentCodeSnapshot,
                group.Key.ComponentNameEnglishSnapshot,
                group.Key.ComponentNameArabicSnapshot,
                group.Key.TaxRatePercentage,
                TaxableAmount = group.Sum(item => item.TaxableAmount),
                TaxAmount = group.Sum(item => item.TaxAmount),
                LineCount = group.Count()
            })
            .ToArrayAsync(token);
        var rows = aggregates
            .Select(item => new TaxSummaryRowResult(
                item.ComponentCodeSnapshot,
                item.ComponentNameEnglishSnapshot,
                item.ComponentNameArabicSnapshot,
                item.TaxRatePercentage,
                item.TaxableAmount,
                item.TaxAmount,
                item.LineCount))
            .OrderBy(item => item.ComponentCode)
            .ThenBy(item => item.RatePercentage)
            .ToArray();
        return new TaxSummaryResult(branch.BranchId, from, to, branch.CurrencyCode, branch.CurrencyDigits,
            rows.Sum(item => item.TaxableAmount), rows.Sum(item => item.TaxAmount), rows);
    }

    public async Task<BranchPerformanceResult> GetBranchPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default)
    {
        ValidateRange(from, to);
        if (!_currentUserContext.IsAuthenticated || _currentUserContext.UserId is not long userId || _currentUserContext.SalonId is not long salonId)
            throw new UnauthorizedAccessException("An authenticated salon context is required.");

        var accessIds = await _dbContext.UserBranchAccess.AsNoTracking().Where(item => item.UserId == userId && item.IsActive &&
            item.Branch.SalonId == salonId && item.Branch.IsActive && item.Branch.DeletedAtUtc == null).Select(item => item.BranchId).ToArrayAsync(token);
        var permissionScopes = await (from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join rolePermission in _dbContext.RolePermissions.AsNoTracking() on assignment.RoleId equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == userId && assignment.SalonId == salonId && assignment.IsActive && permission.Code == ReportPermissionCodes.View && permission.IsActive
            select new { assignment.ScopeType, assignment.ScopeId }).ToArrayAsync(token);
        var salonAllowed = permissionScopes.Any(item => item.ScopeType == "SALON" && item.ScopeId == salonId);
        var branchScopes = permissionScopes.Where(item => item.ScopeType == "BRANCH").Select(item => item.ScopeId).ToHashSet();
        var authorizedIds = accessIds.Where(id => salonAllowed || branchScopes.Contains(id)).ToArray();

        var branches = await _dbContext.Branches.AsNoTracking().Where(branch => authorizedIds.Contains(branch.Id))
            .Select(branch => new { branch.Id, branch.Code, branch.Name, CurrencyCode = branch.Settings.CurrencyCode ?? branch.Salon.Settings.CurrencyCode,
                CurrencyDigits = branch.Settings.CurrencyDecimalDigits ?? branch.Salon.Settings.CurrencyDecimalDigits }).ToArrayAsync(token);
        var totals = await _dbContext.SalonInvoices.AsNoTracking().Where(invoice => authorizedIds.Contains(invoice.BranchId) &&
                invoice.Status == InvoiceStatuses.Posted && invoice.LocalBusinessDate >= from && invoice.LocalBusinessDate <= to)
            .GroupBy(invoice => invoice.BranchId).Select(group => new { BranchId = group.Key, Count = group.Count(), Gross = group.Sum(x => x.GrossAmount),
                Discounts = group.Sum(x => x.LineAdjustmentAmount + x.InvoiceAdjustmentAmount), Tax = group.Sum(x => x.TaxAmount),
                Refunds = group.Sum(x => x.RefundedAmount), Net = group.Sum(x => x.GrandTotalAmount - x.RefundedAmount) }).ToDictionaryAsync(item => item.BranchId, token);
        var rows = branches.Select(branch => { totals.TryGetValue(branch.Id, out var total); return new BranchPerformanceRowResult(branch.Id, branch.Code,
                branch.Name, branch.CurrencyCode, branch.CurrencyDigits, total?.Count ?? 0, total?.Gross ?? 0, total?.Discounts ?? 0,
                total?.Tax ?? 0, total?.Refunds ?? 0, total?.Net ?? 0); })
            .OrderByDescending(item => item.NetSales).ThenBy(item => item.BranchName).ToArray();
        return new BranchPerformanceResult(from, to, rows);
    }

    public async Task<OperationalReportResult> GetOperationalAsync(DateOnly from, DateOnly to, CancellationToken token = default)
    {
        ValidateRange(from, to);
        if (!_currentUserContext.IsAuthenticated || _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId || _currentUserContext.BranchId is not long branchId)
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

        var appointmentStatusRows = await _dbContext.Appointments.AsNoTracking()
            .Where(item => item.SalonId == salonId && item.BranchId == branchId && item.DeletedAtUtc == null &&
                item.LocalAppointmentDate >= from && item.LocalAppointmentDate <= to)
            .GroupBy(item => item.Status)
            .Select(group => new { Code = group.Key, Count = group.Count() })
            .OrderBy(item => item.Code).ToArrayAsync(token);
        var appointmentStatuses = appointmentStatusRows
            .Select(item => new ReportValueResult(item.Code, 0, item.Count)).ToArray();
        var paymentRows = await _dbContext.InvoicePayments.AsNoTracking()
            .Where(item => item.SalonId == salonId && item.BranchId == branchId && item.Status == InvoicePaymentStatuses.Succeeded &&
                item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => item.MethodNameSnapshot)
            .Select(group => new { Code = group.Key,
                Value = group.Sum(item => item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount),
                Count = group.Count() })
            .OrderByDescending(item => item.Value).ToArrayAsync(token);
        var payments = paymentRows.Select(item => new ReportValueResult(item.Code, item.Value, item.Count)).ToArray();

        var dailySalesRows = await invoices.GroupBy(item => item.LocalBusinessDate)
            .Select(group => new { Date = group.Key, Count = group.Count(), Gross = group.Sum(item => item.GrossAmount),
                Discounts = group.Sum(item => item.LineAdjustmentAmount + item.InvoiceAdjustmentAmount), Tax = group.Sum(item => item.TaxAmount),
                Refunds = group.Sum(item => item.RefundedAmount), Net = group.Sum(item => item.GrandTotalAmount - item.RefundedAmount) })
            .OrderBy(item => item.Date).ToArrayAsync(token);
        var dailySales = dailySalesRows.Select(item => new ReportPeriodResult(item.Date, item.Count, item.Gross,
            item.Discounts, item.Tax, item.Refunds, item.Net)).ToArray();
        var lines = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == salonId &&
            item.Invoice.BranchId == branchId && item.Invoice.Status == InvoiceStatuses.Posted &&
            item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to);
        var topServiceRows = await lines.Where(item => item.LineType == InvoiceLineTypes.Service)
            .GroupBy(item => item.ItemNameEnglishSnapshot)
            .Select(group => new { Code = group.Key, Value = group.Sum(item => item.LineTotalAmount), Count = group.Count() })
            .OrderByDescending(item => item.Value).Take(10).ToArrayAsync(token);
        var topServices = topServiceRows.Select(item => new ReportValueResult(item.Code, item.Value, item.Count)).ToArray();
        var topProductRows = await lines.Where(item => item.LineType == InvoiceLineTypes.Product)
            .GroupBy(item => item.ItemNameEnglishSnapshot)
            .Select(group => new { Code = group.Key, Value = group.Sum(item => item.LineTotalAmount), Count = group.Count() })
            .OrderByDescending(item => item.Value).Take(10).ToArrayAsync(token);
        var topProducts = topProductRows.Select(item => new ReportValueResult(item.Code, item.Value, item.Count)).ToArray();
        var topEmployeeRows = await _dbContext.InvoiceLineEmployees.AsNoTracking()
            .Where(item => item.SalonId == salonId && item.IsPrimary && item.InvoiceLine.Invoice.BranchId == branchId &&
                item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                item.InvoiceLine.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => item.EmployeeNameEnglishSnapshot)
            .Select(group => new { Code = group.Key, Value = group.Sum(item => item.InvoiceLine.LineTotalAmount), Count = group.Count() })
            .OrderByDescending(item => item.Value).Take(10).ToArrayAsync(token);
        var topEmployees = topEmployeeRows.Select(item => new ReportValueResult(item.Code, item.Value, item.Count)).ToArray();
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

    private static void ValidateRange(DateOnly from, DateOnly to)
    {
        if (from > to || to.DayNumber - from.DayNumber > 366)
            throw new ArgumentException("Report date range must be valid and no longer than 367 days.");
    }

    private async Task<ReportBranch> GetCurrentReportBranchAsync(CancellationToken token)
    {
        if (!_currentUserContext.IsAuthenticated || _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId || _currentUserContext.BranchId is not long branchId)
            throw new UnauthorizedAccessException("An authenticated branch context is required.");
        return await _dbContext.Branches.AsNoTracking().Where(item => item.Id == branchId && item.SalonId == salonId && item.IsActive &&
                item.DeletedAtUtc == null && _dbContext.UserBranchAccess.Any(access => access.UserId == userId && access.BranchId == item.Id && access.IsActive))
            .Select(item => new ReportBranch(item.Id, item.SalonId, item.Settings.CurrencyCode ?? item.Salon.Settings.CurrencyCode,
                item.Settings.CurrencyDecimalDigits ?? item.Salon.Settings.CurrencyDecimalDigits)).SingleOrDefaultAsync(token)
            ?? throw new KeyNotFoundException("Report branch was not found.");
    }

    private sealed record ReportBranch(long BranchId, long SalonId, string CurrencyCode, int CurrencyDigits);
}
