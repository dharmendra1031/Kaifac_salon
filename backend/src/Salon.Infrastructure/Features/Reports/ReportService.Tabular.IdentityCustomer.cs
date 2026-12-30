using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    private async Task<TabularCaseResult?> GetTabularIdentityCustomerAsync(TabularReportContext context)
    {
        var reportKey = context.ReportKey;
        var from = context.From;
        var to = context.To;
        var asOfUtc = context.AsOfUtc;
        var page = context.Page;
        var pageSize = context.PageSize;
        var token = context.Token;
        var branchFilterId = context.BranchFilterId;
        var filters = context.Filters;
        var branch = context.Branch;
        var skip = context.Skip;
        var hasActiveSalesFilters = context.HasActiveSalesFilters;
        var matchingSalesInvoiceIds = context.MatchingSalesInvoiceIds;
        var serviceFilterId = context.ServiceFilterId;
        var employeeFilterId = context.EmployeeFilterId;
        var productFilterId = context.ProductFilterId;
        var appointments = context.Appointments;
        var resultBranchId = branch.BranchId;
        var resultCurrencyCode = branch.CurrencyCode;
        var resultCurrencyDigits = branch.CurrencyDigits;
        TabularReportRowResult[] rows;
        int totalCount;
        switch (reportKey)
        {
            case "user-login-history":
                {
                    var auditFromUtc = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var auditToUtc = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var loginQuery =
                        from audit in _dbContext.AuditLogs.AsNoTracking()
                        join user in _dbContext.AppUsers.AsNoTracking()
                            on audit.UserId equals (long?)user.Id
                        where audit.SalonId == branch.SalonId &&
                              audit.BranchId == branch.BranchId &&
                              audit.Action == "USER_LOGIN_SUCCEEDED" &&
                              audit.CreatedAtUtc <= asOfUtc &&
                              audit.CreatedAtUtc >= auditFromUtc &&
                              audit.CreatedAtUtc < auditToUtc
                        orderby audit.CreatedAtUtc descending, audit.Id descending
                        select new
                        {
                            audit.Id,
                            audit.CreatedAtUtc,
                            audit.IpAddress,
                            UserName = user.FullName
                        };

                    totalCount = await loginQuery.CountAsync(token);

                    var loginPage = await loginQuery
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = loginPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.UserName,
                            $"{item.CreatedAtUtc:dd-MM-yyyy HH:mm:ss} UTC" +
                                (string.IsNullOrWhiteSpace(item.IpAddress)
                                    ? string.Empty
                                    : $" · {item.IpAddress}"),
                            1,
                            0m,
                            0m))
                        .ToArray();

                    break;
                }

            case "user-activity-log":
                {
                    var auditFromUtc = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var auditToUtc = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var activityQuery = _dbContext.AuditLogs
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CreatedAtUtc >= auditFromUtc &&
                            item.CreatedAtUtc < auditToUtc);

                    totalCount = await activityQuery.CountAsync(token);

                    var activityPage = await activityQuery
                        .OrderByDescending(item => item.CreatedAtUtc)
                        .ThenByDescending(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.UserId,
                            item.Action,
                            item.EntityName,
                            item.EntityId,
                            item.CreatedAtUtc,
                            item.IpAddress
                        })
                        .ToArrayAsync(token);

                    var activityUserIds = activityPage
                        .Where(item => item.UserId.HasValue)
                        .Select(item => item.UserId!.Value)
                        .Distinct()
                        .ToArray();

                    var activityUsers = await _dbContext.AppUsers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            activityUserIds.Contains(item.Id))
                        .ToDictionaryAsync(
                            item => item.Id,
                            item => item.FullName,
                            token);

                    rows = activityPage
                        .Select(item =>
                        {
                            var userName = item.UserId.HasValue &&
                                activityUsers.TryGetValue(item.UserId.Value, out var resolvedName)
                                    ? resolvedName
                                    : "System";

                            var entityText = string.IsNullOrWhiteSpace(item.EntityId)
                                ? item.EntityName
                                : $"{item.EntityName} #{item.EntityId}";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                userName,
                                $"{item.CreatedAtUtc:dd-MM-yyyy HH:mm:ss} UTC · {item.Action} · {entityText}",
                                1,
                                0m,
                                0m);
                        })
                        .ToArray();

                    break;
                }

            case "user-wise-activity":
                {
                    var auditFromUtc = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var auditToUtc = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var userActivityQuery = _dbContext.AuditLogs
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.UserId != null &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CreatedAtUtc >= auditFromUtc &&
                            item.CreatedAtUtc < auditToUtc)
                        .GroupBy(item => item.UserId!.Value);

                    totalCount = await userActivityQuery.CountAsync(token);

                    var userActivityPage = await userActivityQuery
                        .Select(group => new
                        {
                            UserId = group.Key,
                            ActivityCount = group.Count(),
                            LastActivityAtUtc = group.Max(item => item.CreatedAtUtc)
                        })
                        .OrderByDescending(item => item.ActivityCount)
                        .ThenBy(item => item.UserId)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    var userIds = userActivityPage
                        .Select(item => item.UserId)
                        .ToArray();

                    var users = await _dbContext.AppUsers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            userIds.Contains(item.Id))
                        .ToDictionaryAsync(
                            item => item.Id,
                            item => item.FullName,
                            token);

                    rows = userActivityPage
                        .Select(item => new TabularReportRowResult(
                            item.UserId.ToString(),
                            users.TryGetValue(item.UserId, out var name)
                                ? name
                                : $"User {item.UserId}",
                            $"Last activity {item.LastActivityAtUtc:dd-MM-yyyy HH:mm:ss} UTC",
                            item.ActivityCount,
                            0m,
                            0m))
                        .ToArray();

                    break;
                }

            case "customer-master-report":
                {
                    // Customer master is a salon-wide snapshot. Date range does not hide older
                    // customers; the report snapshot controls which records are visible.
                    var customerQuery = _dbContext.Customers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.DeletedAtUtc == null &&
                            item.CreatedAtUtc <= asOfUtc);

                    totalCount = await customerQuery.CountAsync(token);

                    rows = await customerQuery
                        .OrderBy(item => item.FullName)
                        .ThenBy(item => item.Code)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Code,
                            item.FullName,
                            item.MobileNormalized +
                                (item.EmailNormalized == null
                                    ? string.Empty
                                    : " · " + item.EmailNormalized),
                            1,
                            0m,
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "daily-closing-report":
                {
                    var closingQuery =
                        from session in _dbContext.CashRegisterSessions.AsNoTracking()
                        join cashier in _dbContext.AppUsers.AsNoTracking()
                            on session.CashierUserId equals cashier.Id
                        where session.SalonId == branch.SalonId &&
                              session.BranchId == branch.BranchId &&
                              session.CreatedAtUtc <= asOfUtc &&
                              session.BusinessDate >= @from &&
                              session.BusinessDate <= to
                        orderby session.BusinessDate descending, session.OpenedAtUtc descending
                        select new
                        {
                            session.Id,
                            session.BusinessDate,
                            CashierName = cashier.FullName,
                            session.Status,
                            session.OpeningFloatAmount,
                            session.ExpectedCashAmount,
                            session.DeclaredCashAmount,
                            session.VarianceAmount
                        };

                    totalCount = await closingQuery.CountAsync(token);

                    var closingPage = await closingQuery
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = closingPage
                        .Select(item =>
                        {
                            var expected = item.ExpectedCashAmount ?? 0m;
                            var declared = item.DeclaredCashAmount ?? 0m;
                            var variance = item.VarianceAmount ?? declared - expected;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.BusinessDate.ToString("dd-MM-yyyy"),
                                $"{item.CashierName} · {item.Status} · Opening {item.OpeningFloatAmount:0.###} · Declared {declared:0.###}",
                                1,
                                expected,
                                variance);
                        })
                        .ToArray();

                    break;
                }

            case "inactive-customer-report":
                {
                    // Customers with posted visits before the selected period, but none
                    // during it. Only the authorized branch's invoices are considered.
                    var inactiveCustomers = _dbContext.Customers.AsNoTracking()
                        .Where(customer =>
                            customer.SalonId == branch.SalonId &&
                            customer.DeletedAtUtc == null &&
                            customer.CreatedAtUtc <= asOfUtc &&
                            _dbContext.SalonInvoices.Any(invoice =>
                                invoice.SalonId == branch.SalonId &&
                                invoice.BranchId == branch.BranchId &&
                                invoice.CustomerId == customer.Id &&
                                invoice.Status == InvoiceStatuses.Posted &&
                                invoice.CreatedAtUtc <= asOfUtc &&
                                invoice.LocalBusinessDate < from) &&
                            !_dbContext.SalonInvoices.Any(invoice =>
                                invoice.SalonId == branch.SalonId &&
                                invoice.BranchId == branch.BranchId &&
                                invoice.CustomerId == customer.Id &&
                                invoice.Status == InvoiceStatuses.Posted &&
                                invoice.CreatedAtUtc <= asOfUtc &&
                                invoice.LocalBusinessDate >= from &&
                                invoice.LocalBusinessDate <= to));

                    totalCount = await inactiveCustomers.CountAsync(token);
                    var inactivePage = await inactiveCustomers
                        .OrderBy(customer => customer.FullName)
                        .ThenBy(customer => customer.Code)
                        .Skip(skip).Take(pageSize)
                        .Select(customer => new
                        {
                            customer.Code,
                            customer.FullName,
                            customer.MobileNormalized,
                            PreviousVisits = _dbContext.SalonInvoices.Count(invoice =>
                                invoice.SalonId == branch.SalonId &&
                                invoice.BranchId == branch.BranchId &&
                                invoice.CustomerId == customer.Id &&
                                invoice.Status == InvoiceStatuses.Posted &&
                                invoice.CreatedAtUtc <= asOfUtc &&
                                invoice.LocalBusinessDate < from),
                            PreviousNetSales = _dbContext.SalonInvoices
                                .Where(invoice =>
                                    invoice.SalonId == branch.SalonId &&
                                    invoice.BranchId == branch.BranchId &&
                                    invoice.CustomerId == customer.Id &&
                                    invoice.Status == InvoiceStatuses.Posted &&
                                    invoice.CreatedAtUtc <= asOfUtc &&
                                    invoice.LocalBusinessDate < from)
                                .Sum(invoice => (decimal?)(invoice.GrandTotalAmount - invoice.RefundedAmount)) ?? 0m
                        })
                        .ToArrayAsync(token);
                    rows = inactivePage.Select(customer => new TabularReportRowResult(
                        customer.Code, customer.FullName,
                        customer.MobileNormalized + " · No visit in selected period",
                        customer.PreviousVisits, customer.PreviousNetSales, 0m))
                        .ToArray();
                    break;
                }
            case "existing-customer-report":
                {
                    var existingCustomers = _dbContext.Customers
                        .AsNoTracking()
                        .Where(customer =>
                            customer.SalonId == branch.SalonId &&
                            customer.DeletedAtUtc == null &&
                            customer.CreatedAtUtc <= asOfUtc &&
                            _dbContext.SalonInvoices.Any(invoice =>
                                invoice.SalonId == branch.SalonId &&
                                invoice.BranchId == branch.BranchId &&
                                invoice.CustomerId == customer.Id &&
                                invoice.Status == InvoiceStatuses.Posted &&
                                invoice.CreatedAtUtc <= asOfUtc &&
                                invoice.LocalBusinessDate < from) &&
                            _dbContext.SalonInvoices.Any(invoice =>
                                invoice.SalonId == branch.SalonId &&
                                invoice.BranchId == branch.BranchId &&
                                invoice.CustomerId == customer.Id &&
                                invoice.Status == InvoiceStatuses.Posted &&
                                invoice.CreatedAtUtc <= asOfUtc &&
                                invoice.LocalBusinessDate >= from &&
                                invoice.LocalBusinessDate <= to));

                    totalCount = await existingCustomers.CountAsync(token);

                    var existingPage = await existingCustomers
                        .OrderBy(item => item.FullName)
                        .ThenBy(item => item.Code)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(customer => new
                        {
                            customer.Id,
                            customer.Code,
                            customer.FullName,
                            customer.MobileNormalized,
                            VisitCount = _dbContext.SalonInvoices.Count(invoice =>
                                invoice.SalonId == branch.SalonId &&
                                invoice.BranchId == branch.BranchId &&
                                invoice.CustomerId == customer.Id &&
                                invoice.Status == InvoiceStatuses.Posted &&
                                invoice.CreatedAtUtc <= asOfUtc &&
                                invoice.LocalBusinessDate >= from &&
                                invoice.LocalBusinessDate <= to),
                            NetSales = _dbContext.SalonInvoices
                                .Where(invoice =>
                                    invoice.SalonId == branch.SalonId &&
                                    invoice.BranchId == branch.BranchId &&
                                    invoice.CustomerId == customer.Id &&
                                    invoice.Status == InvoiceStatuses.Posted &&
                                    invoice.CreatedAtUtc <= asOfUtc &&
                                    invoice.LocalBusinessDate >= from &&
                                    invoice.LocalBusinessDate <= to)
                                .Sum(invoice =>
                                    (decimal?)(invoice.GrandTotalAmount -
                                        invoice.RefundedAmount)) ?? 0m
                        })
                        .ToArrayAsync(token);

                    rows = existingPage
                        .Select(item => new TabularReportRowResult(
                            item.Code,
                            item.FullName,
                            item.MobileNormalized,
                            item.VisitCount,
                            item.NetSales,
                            0m))
                        .ToArray();

                    break;
                }

            case "customer-visit-history":
                {
                    var visitQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CustomerId != null &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to);

                    totalCount = await visitQuery.CountAsync(token);

                    rows = await visitQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.InvoiceNumber ?? item.Id.ToString(),
                            item.CustomerNameSnapshot ?? "Customer",
                            item.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · " + (item.CustomerMobileSnapshot ?? string.Empty),
                            1,
                            item.GrandTotalAmount - item.RefundedAmount,
                            item.RefundedAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-wise-service-history":
                {
                    var serviceHistoryQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.CustomerId != null &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await serviceHistoryQuery.CountAsync(token);

                    rows = await serviceHistoryQuery
                        .OrderByDescending(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Invoice.CustomerNameSnapshot ?? "Customer",
                            item.Invoice.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · " + item.ItemNameEnglishSnapshot +
                                " · Invoice " +
                                (item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString()),
                            (int)item.Quantity,
                            item.LineTotalAmount,
                            item.TaxAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-wise-product-purchase":
                {
                    var productHistoryQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.CustomerId != null &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await productHistoryQuery.CountAsync(token);

                    rows = await productHistoryQuery
                        .OrderByDescending(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Invoice.CustomerNameSnapshot ?? "Customer",
                            item.Invoice.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · " + item.ItemNameEnglishSnapshot +
                                " · Invoice " +
                                (item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString()),
                            (int)item.Quantity,
                            item.LineTotalAmount,
                            item.TaxAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-birthday-report":
                {
                    var birthdayCustomers = await _dbContext.Customers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsActive &&
                            item.DeletedAtUtc == null &&
                            item.DateOfBirth != null &&
                            item.CreatedAtUtc <= asOfUtc)
                        .Select(item => new
                        {
                            item.Id,
                            item.Code,
                            item.FullName,
                            item.MobileNormalized,
                            DateOfBirth = item.DateOfBirth!.Value
                        })
                        .ToArrayAsync(token);

                    var birthdayMatches = birthdayCustomers
                        .Select(item =>
                        {
                            DateOnly? occurrence = null;

                            for (var year = from.Year; year <= to.Year; year++)
                            {
                                if (item.DateOfBirth.Day >
                                    DateTime.DaysInMonth(
                                        year,
                                        item.DateOfBirth.Month))
                                {
                                    continue;
                                }

                                var candidate = new DateOnly(
                                    year,
                                    item.DateOfBirth.Month,
                                    item.DateOfBirth.Day);

                                if (candidate >= from && candidate <= to)
                                {
                                    occurrence = candidate;
                                    break;
                                }
                            }

                            return new
                            {
                                item.Id,
                                item.Code,
                                item.FullName,
                                item.MobileNormalized,
                                item.DateOfBirth,
                                Birthday = occurrence
                            };
                        })
                        .Where(item => item.Birthday.HasValue)
                        .OrderBy(item => item.Birthday)
                        .ThenBy(item => item.FullName)
                        .ToArray();

                    totalCount = birthdayMatches.Length;

                    rows = birthdayMatches
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Code,
                            item.FullName,
                            $"{item.Birthday!.Value:dd-MM-yyyy} · {item.MobileNormalized}",
                            1,
                            item.DateOfBirth.Year,
                            0m))
                        .ToArray();

                    break;
                }

            case "customer-frequency-report":
                {
                    var frequencyQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CustomerId != null &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.CustomerId,
                            Name = item.CustomerNameSnapshot ?? "Customer",
                            Mobile = item.CustomerMobileSnapshot ?? string.Empty
                        });

                    totalCount = await frequencyQuery.CountAsync(token);

                    rows = await frequencyQuery
                        .OrderByDescending(group => group.Count())
                        .ThenBy(group => group.Key.Name)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.CustomerId!.Value.ToString(),
                            group.Key.Name,
                            group.Key.Mobile,
                            group.Count(),
                            group.Sum(item =>
                                item.GrandTotalAmount -
                                item.RefundedAmount),
                            group.Average(item => item.GrandTotalAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-lifetime-value":
                {
                    var lifetimeQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CustomerId != null &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.CustomerId,
                            Name = item.CustomerNameSnapshot ?? "Customer",
                            Mobile = item.CustomerMobileSnapshot ?? string.Empty
                        });

                    totalCount = await lifetimeQuery.CountAsync(token);

                    rows = await lifetimeQuery
                        .OrderByDescending(group =>
                            group.Sum(item =>
                                item.GrandTotalAmount -
                                item.RefundedAmount))
                        .ThenBy(group => group.Key.Name)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.CustomerId!.Value.ToString(),
                            group.Key.Name,
                            group.Key.Mobile,
                            group.Count(),
                            group.Sum(item =>
                                item.GrandTotalAmount -
                                item.RefundedAmount),
                            group.Average(item => item.GrandTotalAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-membership-status":
                {
                    var membershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc);

                    totalCount = await membershipQuery.CountAsync(token);

                    var membershipPage = await membershipQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            CustomerName = item.Customer.FullName,
                            item.PlanNameEnglishSnapshot,
                            item.StartDate,
                            item.ExpiryDate,
                            item.CancelledAtUtc,
                            item.PurchasedPrice,
                            item.PaidAmount
                        })
                        .ToArrayAsync(token);

                    rows = membershipPage
                        .Select(item =>
                        {
                            var status = item.CancelledAtUtc.HasValue
                                ? "Cancelled"
                                : item.ExpiryDate < to
                                    ? "Expired"
                                    : item.StartDate > to
                                        ? "Upcoming"
                                        : "Active";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.CustomerName,
                                $"{item.PlanNameEnglishSnapshot} · {item.StartDate:dd-MM-yyyy} to {item.ExpiryDate:dd-MM-yyyy} · {status}",
                                1,
                                item.PaidAmount,
                                item.PurchasedPrice);
                        })
                        .ToArray();

                    break;
                }

            case "customer-membership-expiry":
                {
                    var membershipExpiryQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CancelledAtUtc == null &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.ExpiryDate >= from &&
                            item.ExpiryDate <= to);

                    totalCount = await membershipExpiryQuery.CountAsync(token);

                    rows = await membershipExpiryQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · Expiry " +
                                item.ExpiryDate.ToString("dd-MM-yyyy"),
                            1,
                            item.PaidAmount,
                            item.PurchasedPrice))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-loyalty-points":
                {
                    var loyaltyQuery = _dbContext.LoyaltyAccounts
                        .AsNoTracking()
                        .Where(account =>
                            account.SalonId == branch.SalonId &&
                            account.CreatedAtUtc <= asOfUtc &&
                            _dbContext.LoyaltyTransactions.Any(transaction =>
                                transaction.LoyaltyAccountId == account.Id &&
                                transaction.BranchId == branch.BranchId &&
                                transaction.CreatedAtUtc <= asOfUtc));

                    totalCount = await loyaltyQuery.CountAsync(token);

                    rows = await loyaltyQuery
                        .OrderByDescending(item => item.CurrentPoints)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Customer.Code,
                            item.Customer.FullName,
                            item.Customer.MobileNormalized,
                            1,
                            item.CurrentPoints,
                            0m))
                        .ToArrayAsync(token);

                    break;
                }
            default: return null;
        }
        return new TabularCaseResult(resultBranchId, resultCurrencyCode, resultCurrencyDigits, totalCount, rows);
    }
}
