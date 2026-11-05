using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Pos;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    public async Task<DayClosingReportResult> GetDayClosingReportAsync(
        DateOnly date, long branchId, long? registerSessionId, CancellationToken token = default)
    {
        if (branchId <= 0 || registerSessionId is <= 0)
            throw new ArgumentException("A valid branch and register session are required.");

        var branch = await GetReportBranchAsync(branchId, token);
        var sessions = await _dbContext.CashRegisterSessions.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId &&
                           item.BusinessDate == date)
            .OrderBy(item => item.OpenedAtUtc)
            .ToArrayAsync(token);
        var session = registerSessionId.HasValue
            ? sessions.SingleOrDefault(item => item.Id == registerSessionId.Value) : null;
        if (registerSessionId.HasValue && session is null)
            throw new KeyNotFoundException("Register session was not found for this branch and date.");

        var cashierIds = sessions.Select(item => item.CashierUserId).Distinct().ToArray();
        var cashierNames = await _dbContext.AppUsers.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && cashierIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.FullName, token);
        var cashier = session is null ? "All cashiers" : cashierNames[session.CashierUserId];
        var selectedSessions = session is null ? sessions : new[] { session };

        var branchSettings = await _dbContext.Branches.AsNoTracking()
            .Where(item => item.Id == branch.BranchId && item.SalonId == branch.SalonId)
            .Select(item => new { TimeZoneId = item.Settings.TimeZoneId ?? item.TimeZoneId,
                item.CountryCode })
            .SingleAsync(token);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(branchSettings.TimeZoneId);
        var dayStart = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), timeZone);
        var dayEnd = TimeZoneInfo.ConvertTimeToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue), timeZone);
        var startUtc = session?.OpenedAtUtc ?? dayStart;
        var endUtc = session?.ClosedAtUtc ?? (session is null ? dayEnd : DateTime.UtcNow);

        var invoices = await _dbContext.SalonInvoices.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId &&
                           item.LocalBusinessDate == date &&
                           (!registerSessionId.HasValue ||
                            (item.CreatedByUserId == session!.CashierUserId &&
                             item.PostedAtUtc >= startUtc && item.PostedAtUtc <= endUtc)))
            .Select(item => new { item.Id, item.InvoiceNumber, item.Status, item.SettlementStatus,
                item.GrossAmount, item.LineAdjustmentAmount, item.InvoiceAdjustmentAmount,
                item.GrandTotalAmount })
            .ToArrayAsync(token);
        var postedIds = invoices.Where(item => item.Status == InvoiceStatuses.Posted)
            .Select(item => item.Id).ToArray();

        var lines = await _dbContext.InvoiceLines.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && postedIds.Contains(item.InvoiceId))
            .Select(item => new { item.Id, item.InvoiceId, item.LineType, item.ServiceId,
                item.ItemNameEnglishSnapshot, item.ItemNameArabicSnapshot, item.Quantity, item.GrossAmount,
                item.LineAdjustmentAmount, item.AllocatedInvoiceAdjustmentAmount,
                item.LineTotalAmount })
            .ToArrayAsync(token);
        var serviceLines = lines.Where(item => item.LineType == InvoiceLineTypes.Service).ToArray();
        var serviceLineIds = serviceLines.Select(item => item.Id).ToArray();
        var serviceIds = serviceLines.Where(item => item.ServiceId.HasValue)
            .Select(item => item.ServiceId!.Value).Distinct().ToArray();
        var assignments = await _dbContext.InvoiceLineEmployees.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && serviceLineIds.Contains(item.InvoiceLineId))
            .Select(item => new { item.InvoiceLineId, item.EmployeeNameEnglishSnapshot,
                item.IsPrimary, item.Id }).ToArrayAsync(token);
        var primaryEmployee = assignments.GroupBy(item => item.InvoiceLineId)
            .ToDictionary(group => group.Key, group => group
                .OrderByDescending(item => item.IsPrimary).ThenBy(item => item.Id)
                .Select(item => item.EmployeeNameEnglishSnapshot).First());

        var categoryByService = await _dbContext.Services.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId &&
                           serviceIds.Contains(item.Id))
            .Select(item => new { item.Id, Category = item.Category.NameEnglish })
            .ToDictionaryAsync(item => item.Id, item => item.Category, token);

        var configuredMethods = await _dbContext.SalonPaymentMethods.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && item.IsEnabled &&
                           item.PaymentMethod.IsActive && item.PaymentMethod.DeletedAtUtc == null)
            .Select(item => new { item.PaymentMethodId, item.PaymentMethod.Code,
                item.DisplayName, item.DisplayOrder })
            .ToArrayAsync(token);
        var overrides = await _dbContext.BranchPaymentMethodOverrides.AsNoTracking()
            .Where(item => item.BranchId == branch.BranchId)
            .ToDictionaryAsync(item => item.PaymentMethodId, token);
        var allowedCodes = PosPaymentMethodPolicy.AllowedCodes(branchSettings.CountryCode ?? string.Empty);
        var enabledMethods = configuredMethods
            .Where(item => allowedCodes.Contains(item.Code) &&
                           (!overrides.TryGetValue(item.PaymentMethodId, out var setting) || setting.IsEnabled))
            .OrderBy(item => overrides.TryGetValue(item.PaymentMethodId, out var setting)
                ? setting.DisplayOrder ?? item.DisplayOrder : item.DisplayOrder)
            .ThenBy(item => item.Code)
            .ToArray();

        var payments = await _dbContext.InvoicePayments.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId &&
                           item.Status == InvoicePaymentStatuses.Succeeded &&
                           item.CreatedAtUtc >= startUtc && item.CreatedAtUtc < endUtc &&
                           (!registerSessionId.HasValue || item.CreatedByUserId == session!.CashierUserId))
            .Select(item => new { item.InvoiceId, item.Invoice.InvoiceNumber,
                item.MethodCodeSnapshot, item.MethodNameSnapshot, item.Direction, item.Amount })
            .ToArrayAsync(token);
        var returns = await _dbContext.SalesReturns.AsNoTracking()
            .Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId &&
                           item.Status == SalesReturnStatuses.Posted &&
                           item.LocalBusinessDate == date &&
                           (!registerSessionId.HasValue ||
                            (item.CreatedByUserId == session!.CashierUserId &&
                             item.PostedAtUtc >= startUtc && item.PostedAtUtc <= endUtc)))
            .Select(item => new { item.InvoiceId, item.ReturnTotalAmount })
            .ToArrayAsync(token);

        var posted = invoices.Where(item => item.Status == InvoiceStatuses.Posted).ToArray();
        var invoiceNumbers = invoices.ToDictionary(item => item.Id,
            item => item.InvoiceNumber ?? $"#{item.Id}");
        var invoiceDetails = lines.OrderBy(item => item.InvoiceId).ThenBy(item => item.Id)
            .Select(item => new DayClosingInvoiceDetail(invoiceNumbers[item.InvoiceId],
                item.ItemNameEnglishSnapshot, item.ItemNameArabicSnapshot, item.Quantity,
                item.LineAdjustmentAmount + item.AllocatedInvoiceAdjustmentAmount, item.LineTotalAmount,
                item.GrossAmount, primaryEmployee.GetValueOrDefault(item.Id) ?? "Not assigned"))
            .ToArray();
        var paymentDetails = payments.Select(item => new DayClosingPaymentDetail(
            item.InvoiceNumber ?? $"#{item.InvoiceId}", item.MethodNameSnapshot,
            item.Direction, item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount))
            .ToArray();
        var serviceGross = serviceLines.Sum(item => item.GrossAmount);
        var productGross = lines.Where(item => item.LineType == InvoiceLineTypes.Product)
            .Sum(item => item.GrossAmount);
        var gross = posted.Sum(item => item.GrossAmount);
        var discount = posted.Sum(item => item.LineAdjustmentAmount + item.InvoiceAdjustmentAmount);
        var netSales = posted.Sum(item => item.GrandTotalAmount);
        var refund = returns.Sum(item => item.ReturnTotalAmount);
        var paymentGroups = payments.GroupBy(item => item.MethodCodeSnapshot)
            .ToDictionary(group => group.Key, group => group.Sum(item =>
                item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount),
                StringComparer.OrdinalIgnoreCase);
        var cash = paymentGroups.GetValueOrDefault("CASH");
        var totalCollection = payments.Sum(item =>
            item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount);
        var methodRows = enabledMethods.Select(item =>
            new DayClosingMoneyRow(item.DisplayName, paymentGroups.GetValueOrDefault(item.Code)))
            .ToArray();
        var unconfiguredCollection = totalCollection - methodRows.Sum(item => item.Amount);
        var collectionRows = unconfiguredCollection == 0m ? methodRows :
            [..methodRows, new DayClosingMoneyRow("Unavailable methods", unconfiguredCollection)];

        var opening = selectedSessions.Sum(item => item.OpeningFloatAmount);
        var cashReceived = selectedSessions.Sum(item => item.CashReceivedAmount ?? 0m);
        var cashChange = selectedSessions.Sum(item => item.CashChangeAmount ?? 0m);
        var cashRefund = selectedSessions.Sum(item => item.CashRefundAmount ?? 0m);
        var complete = selectedSessions.Length > 0 && selectedSessions.All(item => item.Status == CashRegisterStatuses.Closed);
        var expectedCash = complete ? selectedSessions.Sum(item => item.ExpectedCashAmount ?? 0m) : 0m;
        var declaredCash = complete ? selectedSessions.Sum(item => item.DeclaredCashAmount ?? 0m) : 0m;

        var employeeRows = serviceLines.GroupBy(item => new {
            Employee = primaryEmployee.GetValueOrDefault(item.Id) ?? "Not assigned",
            Service = item.ItemNameEnglishSnapshot })
            .OrderBy(group => group.Key.Employee).ThenBy(group => group.Key.Service)
            .Select(group => new DayClosingEmployeeServiceRow(group.Key.Employee, group.Key.Service,
                group.Count(), group.Sum(item => item.Quantity), group.Sum(item => item.GrossAmount),
                group.Sum(item => item.LineAdjustmentAmount + item.AllocatedInvoiceAdjustmentAmount),
                group.Sum(item => item.LineTotalAmount)))
            .ToArray();
        var categoryRows = serviceLines.GroupBy(item =>
                item.ServiceId is long serviceId && categoryByService.TryGetValue(serviceId, out var name)
                    ? name : "Uncategorized")
            .OrderBy(group => group.Key)
            .Select(group => new DayClosingCategoryRow(group.Key,
                group.Sum(item => item.Quantity), group.Sum(item => item.LineTotalAmount)))
            .ToArray();

        DayClosingMoneyRow[] paymentModes = [..collectionRows,
            new("Total Collection", totalCollection)];
        return new DayClosingReportResult(date, branch.BranchId, branch.Name, registerSessionId,
            cashier, branch.CurrencyCode, branch.CurrencyDigits, complete,
            sessions.Select(item => new DayClosingSessionOption(item.Id,
                cashierNames[item.CashierUserId], item.OpenedAtUtc, item.ClosedAtUtc)).ToArray(),
            [new("Service Sales", serviceLines.Sum(item => item.Quantity), serviceGross),
             new("Product Sales", lines.Where(item => item.LineType == InvoiceLineTypes.Product)
                 .Sum(item => item.Quantity), productGross),
             new("Gross Sales", lines.Sum(item => item.Quantity), gross),
             new("Discount", 0, -discount), new("Net Sales", 0, netSales),
             new("Refund / Return", 0, -refund),
             new("Net Collection", 0, totalCollection)],
            paymentModes,
            [new("Opening Cash", opening), new("Cash Sales", cashReceived - cashChange),
             new("Cash Refund", -cashRefund), new("Other Cash Received", 0),
             new("Expected Cash", expectedCash), new("Actual Cash Counted", declaredCash),
             new("Difference", declaredCash - expectedCash)],
            employeeRows, categoryRows,
            new DayClosingInvoiceSummary(invoices.Length,
                posted.Count(item => item.SettlementStatus == InvoiceSettlementStatuses.Paid),
                invoices.Count(item => item.Status == InvoiceStatuses.Voided),
                returns.Select(item => item.InvoiceId).Distinct().Count()),
            [new("Gross Sales", gross), new("Total Discount", discount),
             new("Refund", refund), new("Net Sales", netSales - refund),
             ..collectionRows.Select(item => new DayClosingMoneyRow(item.Label + " Collection", item.Amount)),
             new("Total Collection", totalCollection)], invoiceDetails, paymentDetails);
    }
}

