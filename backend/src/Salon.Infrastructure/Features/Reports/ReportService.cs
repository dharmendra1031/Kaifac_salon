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

    public async Task<ReportBrandingResult> GetReportBrandingAsync(
        CancellationToken token = default)
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new UnauthorizedAccessException(
                "An authenticated salon context is required.");
        }

        return await _dbContext.Salons
            .AsNoTracking()
            .Where(item =>
                item.Id == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .Select(item => new ReportBrandingResult(
                item.Id,
                item.Name,
                item.LogoUrl))
            .SingleOrDefaultAsync(token)
            ?? throw new KeyNotFoundException(
                "Report salon branding was not found.");
    }


    public async Task<ReportFilterOptionsResult> GetReportFilterOptionsAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        long? branchFilterId = null,
        CancellationToken token = default)
    {
        ValidateRange(from, to);

        asOfUtc = asOfUtc.Kind switch
        {
            DateTimeKind.Utc => asOfUtc,
            DateTimeKind.Local => asOfUtc.ToUniversalTime(),
            _ => DateTime.SpecifyKind(asOfUtc, DateTimeKind.Utc)
        };

        if (asOfUtc > DateTime.UtcNow.AddMinutes(1))
        {
            throw new ArgumentException("Report snapshot time cannot be in the future.");
        }

        var branch = await GetReportBranchAsync(branchFilterId, token);
        var canonicalKey = ReportKeys.Normalize(reportKey);
        var invoiceStatus =
            canonicalKey is "cancelled-invoice-report" or "void-invoice-report"
                ? InvoiceStatuses.Voided
                : InvoiceStatuses.Posted;

        var invoiceRows = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == invoiceStatus &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate >= from &&
                item.LocalBusinessDate <= to)
            .OrderByDescending(item => item.LocalBusinessDate)
            .ThenBy(item => item.InvoiceNumber)
            .Select(item => new
            {
                item.Id,
                item.InvoiceNumber,
                item.LocalBusinessDate,
                item.CustomerNameSnapshot,
                item.GuestName
            })
            .ToArrayAsync(token);

        var invoices = invoiceRows
            .Select(item => new ReportFilterOption(
                item.Id.ToString(),
                (item.InvoiceNumber ?? item.Id.ToString()) +
                " · " + item.LocalBusinessDate.ToString("dd-MM-yyyy") +
                " · " + (item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer")))
            .ToArray();

        var serviceRows = await _dbContext.InvoiceLines
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.Invoice.BranchId == branch.BranchId &&
                item.Invoice.Status == InvoiceStatuses.Posted &&
                item.LineType == InvoiceLineTypes.Service &&
                item.ServiceId != null &&
                item.CreatedAtUtc <= asOfUtc &&
                item.Invoice.CreatedAtUtc <= asOfUtc &&
                item.Invoice.LocalBusinessDate >= from &&
                item.Invoice.LocalBusinessDate <= to)
            .Select(item => new
            {
                Id = item.ServiceId!.Value,
                item.ItemCodeSnapshot,
                item.ItemNameEnglishSnapshot,
                item.ItemNameArabicSnapshot
            })
            .Distinct()
            .OrderBy(item => item.ItemNameEnglishSnapshot)
            .ToArrayAsync(token);

        var services = serviceRows
            .Select(item => new ReportFilterOption(
                item.Id.ToString(),
                item.ItemCodeSnapshot + " · " +
                item.ItemNameEnglishSnapshot +
                (string.IsNullOrWhiteSpace(item.ItemNameArabicSnapshot)
                    ? string.Empty
                    : " · " + item.ItemNameArabicSnapshot)))
            .ToArray();

        var employeeRows = await _dbContext.InvoiceLineEmployees
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                (canonicalKey == "daily-sales" || item.IsPrimary) &&
                item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                item.InvoiceLine.Invoice.LocalBusinessDate <= to)
            .Select(item => new
            {
                item.EmployeeId,
                item.EmployeeCodeSnapshot,
                item.EmployeeNameEnglishSnapshot,
                item.EmployeeNameArabicSnapshot
            })
            .Distinct()
            .OrderBy(item => item.EmployeeNameEnglishSnapshot)
            .ToArrayAsync(token);

        var employees = employeeRows
            .Select(item => new ReportFilterOption(
                item.EmployeeId.ToString(),
                item.EmployeeCodeSnapshot + " · " +
                item.EmployeeNameEnglishSnapshot +
                (string.IsNullOrWhiteSpace(item.EmployeeNameArabicSnapshot)
                    ? string.Empty
                    : " · " + item.EmployeeNameArabicSnapshot)))
            .ToArray();

        var customerRows = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoiceStatuses.Posted &&
                item.CustomerId != null &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate >= from &&
                item.LocalBusinessDate <= to)
            .Select(item => new
            {
                Id = item.CustomerId!.Value,
                Code = item.CustomerCodeSnapshot ?? string.Empty,
                Name = item.CustomerNameSnapshot ?? "Customer",
                Mobile = item.CustomerMobileSnapshot ?? string.Empty
            })
            .Distinct()
            .OrderBy(item => item.Name)
            .ToArrayAsync(token);

        var customers = customerRows
            .Select(item => new ReportFilterOption(
                item.Id.ToString(),
                (string.IsNullOrWhiteSpace(item.Code)
                    ? item.Name
                    : item.Code + " · " + item.Name) +
                (string.IsNullOrWhiteSpace(item.Mobile)
                    ? string.Empty
                    : " · " + item.Mobile)))
            .ToArray();

        var productRows = await _dbContext.InvoiceLines
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.Invoice.BranchId == branch.BranchId &&
                item.Invoice.Status == InvoiceStatuses.Posted &&
                item.LineType == InvoiceLineTypes.Product &&
                item.ProductId != null &&
                item.CreatedAtUtc <= asOfUtc &&
                item.Invoice.CreatedAtUtc <= asOfUtc &&
                item.Invoice.LocalBusinessDate >= from &&
                item.Invoice.LocalBusinessDate <= to)
            .Select(item => new
            {
                Id = item.ProductId!.Value,
                item.ItemCodeSnapshot,
                item.ItemNameEnglishSnapshot,
                item.ItemNameArabicSnapshot
            })
            .Distinct()
            .OrderBy(item => item.ItemNameEnglishSnapshot)
            .ToArrayAsync(token);

        var products = productRows
            .Select(item => new ReportFilterOption(
                item.Id.ToString(),
                item.ItemCodeSnapshot + " · " +
                item.ItemNameEnglishSnapshot +
                (string.IsNullOrWhiteSpace(item.ItemNameArabicSnapshot)
                    ? string.Empty
                    : " · " + item.ItemNameArabicSnapshot)))
            .ToArray();

        var paymentRows = await _dbContext.InvoicePayments
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoicePaymentStatuses.Succeeded &&
                item.Invoice.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.Invoice.CreatedAtUtc <= asOfUtc &&
                item.Invoice.LocalBusinessDate >= from &&
                item.Invoice.LocalBusinessDate <= to)
            .Select(item => new
            {
                Code = item.MethodCodeSnapshot,
                Name = item.MethodNameSnapshot
            })
            .Distinct()
            .OrderBy(item => item.Name)
            .ToArrayAsync(token);

        var paymentMethods = paymentRows
            .Select(item => new ReportFilterOption(
                item.Code,
                item.Code + " · " + item.Name))
            .ToArray();

        return new ReportFilterOptionsResult(
            invoices,
            services,
            employees,
            customers,
            products,
            paymentMethods);
    }


    public async Task<TabularReportResult> GetTabularReportAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        int page,
        int pageSize,
        CancellationToken token = default,
        long? branchFilterId = null,
        ReportFilterSelection? filters = null)
    {
        var requestedReportKey = reportKey;
        reportKey = ReportKeys.Normalize(reportKey);
        filters ??= new ReportFilterSelection();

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
        var branch = await GetReportBranchAsync(branchFilterId, token);
        var resultBranchId = branch.BranchId;
        var resultCurrencyCode = branch.CurrencyCode;
        var resultCurrencyDigits = branch.CurrencyDigits;
        var skip = (page - 1) * pageSize;
        var hasActiveSalesFilters = filters.InvoiceId.HasValue ||
            filters.ServiceId.HasValue || filters.EmployeeId.HasValue ||
            filters.CustomerId.HasValue || filters.ProductId.HasValue ||
            !string.IsNullOrWhiteSpace(filters.PaymentMethodCode);
        var matchingSalesInvoiceIds = MatchingSalesInvoiceIds(filters);
        var serviceFilterId = filters.ServiceId;
        var employeeFilterId = filters.EmployeeId;
        var productFilterId = filters.ProductId;

        var appointments = _dbContext.Appointments.AsNoTracking().Where(item => item.SalonId == branch.SalonId &&
            item.BranchId == branch.BranchId && item.DeletedAtUtc == null && item.CreatedAtUtc <= asOfUtc && item.LocalAppointmentDate >= from && item.LocalAppointmentDate <= to);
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

            case "upcoming-appointment-report":
                {
                    var upcoming = appointments.Where(item =>
                        item.Status == AppointmentStatuses.Booked ||
                        item.Status == AppointmentStatuses.Confirmed);

                    totalCount = await upcoming.CountAsync(token);

                    rows = await upcoming
                        .OrderBy(item => item.LocalAppointmentDate)
                        .ThenBy(item => item.LocalStartTimeSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.AppointmentNumber,
                            item.Customer != null
                                ? item.Customer.FullName
                                : item.GuestName ?? "Guest",
                            item.LocalAppointmentDate.ToString("dd-MM-yyyy") +
                                " · " + item.LocalStartTimeSnapshot.ToString("HH:mm") +
                                " · " + item.Status,
                            item.Services.Count(service =>
                                service.DeletedAtUtc == null),
                            0m,
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "completed-appointment-report":
            case "cancelled-appointment-report":
            case "no-show-report":
                {
                    var requiredStatus = reportKey switch
                    {
                        "completed-appointment-report" => AppointmentStatuses.Completed,
                        "cancelled-appointment-report" => AppointmentStatuses.Cancelled,
                        _ => AppointmentStatuses.NoShow
                    };

                    var statusAppointments = appointments
                        .Where(item => item.Status == requiredStatus);

                    totalCount = await statusAppointments.CountAsync(token);

                    rows = await statusAppointments
                        .OrderByDescending(item => item.LocalAppointmentDate)
                        .ThenBy(item => item.LocalStartTimeSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.AppointmentNumber,
                            item.Customer != null
                                ? item.Customer.FullName
                                : item.GuestName ?? "Guest",
                            item.LocalAppointmentDate.ToString("dd-MM-yyyy") +
                                " · " + item.LocalStartTimeSnapshot.ToString("HH:mm") +
                                " · " +
                                (item.CancellationReason ??
                                    item.NoShowReason ??
                                    item.Status),
                            item.Services.Count(service =>
                                service.DeletedAtUtc == null),
                            0m,
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "rescheduled-appointment-report":
                {
                    var auditFromUtc = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var auditToUtc = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var rescheduleQuery = _dbContext.AuditLogs
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Action == "APPOINTMENT_RESCHEDULED" &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CreatedAtUtc >= auditFromUtc &&
                            item.CreatedAtUtc < auditToUtc);

                    totalCount = await rescheduleQuery.CountAsync(token);

                    var reschedulePage = await rescheduleQuery
                        .OrderByDescending(item => item.CreatedAtUtc)
                        .ThenByDescending(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.EntityId,
                            item.CreatedAtUtc,
                            item.MetadataJson
                        })
                        .ToArrayAsync(token);

                    rows = reschedulePage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            string.IsNullOrWhiteSpace(item.EntityId)
                                ? "Appointment"
                                : $"Appointment #{item.EntityId}",
                            $"{item.CreatedAtUtc:dd-MM-yyyy HH:mm:ss} UTC · Rescheduled",
                            1,
                            0m,
                            0m))
                        .ToArray();

                    break;
                }

            case "staff-wise-appointment":
                {
                    var staffAppointments = _dbContext.AppointmentServiceEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.DeletedAtUtc == null &&
                            item.AppointmentService.DeletedAtUtc == null &&
                            item.AppointmentService.Appointment.DeletedAtUtc == null &&
                            item.AppointmentService.Appointment.BranchId == branch.BranchId &&
                            item.AppointmentService.Appointment.CreatedAtUtc <= asOfUtc &&
                            item.AppointmentService.Appointment.LocalAppointmentDate >= from &&
                            item.AppointmentService.Appointment.LocalAppointmentDate <= to)
                        .GroupBy(item => new
                        {
                            item.EmployeeId,
                            item.Employee.Code,
                            item.Employee.NameEnglish
                        });

                    totalCount = await staffAppointments.CountAsync(token);

                    rows = await staffAppointments
                        .OrderByDescending(group =>
                            group.Select(item =>
                                item.AppointmentService.AppointmentId)
                                .Distinct()
                                .Count())
                        .ThenBy(group => group.Key.NameEnglish)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.EmployeeId.ToString(),
                            group.Key.NameEnglish,
                            group.Key.Code,
                            group.Select(item =>
                                item.AppointmentService.AppointmentId)
                                .Distinct()
                                .Count(),
                            group.Count(item =>
                                item.AppointmentService.Appointment.Status ==
                                    AppointmentStatuses.Completed),
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-appointment":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchAppointments = _dbContext.Appointments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.DeletedAtUtc == null &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalAppointmentDate >= from &&
                            item.LocalAppointmentDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Branch.Code,
                            item.Branch.Name
                        });

                    totalCount = await branchAppointments.CountAsync(token);

                    rows = await branchAppointments
                        .OrderByDescending(group => group.Count())
                        .ThenBy(group => group.Key.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.BranchId.ToString(),
                            group.Key.Code + " - " + group.Key.Name,
                            "Appointments",
                            group.Count(),
                            group.Count(item =>
                                item.Status == AppointmentStatuses.Completed),
                            group.Count(item =>
                                item.Status == AppointmentStatuses.Cancelled ||
                                item.Status == AppointmentStatuses.NoShow)))
                        .ToArrayAsync(token);

                    break;
                }

            case "service-wise-appointment":
                {
                    var serviceAppointments = _dbContext.AppointmentServices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.DeletedAtUtc == null &&
                            item.Appointment.DeletedAtUtc == null &&
                            item.Appointment.BranchId == branch.BranchId &&
                            item.Appointment.CreatedAtUtc <= asOfUtc &&
                            item.Appointment.LocalAppointmentDate >= from &&
                            item.Appointment.LocalAppointmentDate <= to)
                        .GroupBy(item => new
                        {
                            item.ServiceId,
                            item.ServiceCodeSnapshot,
                            item.ServiceNameEnglishSnapshot
                        });

                    totalCount = await serviceAppointments.CountAsync(token);

                    rows = await serviceAppointments
                        .OrderByDescending(group =>
                            group.Sum(item => item.Quantity))
                        .ThenBy(group => group.Key.ServiceNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ServiceId.ToString(),
                            group.Key.ServiceNameEnglishSnapshot,
                            group.Key.ServiceCodeSnapshot,
                            group.Sum(item => item.Quantity),
                            group.Sum(item =>
                                item.UnitPriceSnapshot *
                                item.Quantity),
                            group.Count(item =>
                                item.Status == AppointmentServiceStatuses.Completed)))
                        .ToArrayAsync(token);

                    break;
                }

            case "appointment-conversion-report":
                {
                    var convertedAppointmentIds = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(invoice =>
                            invoice.SalonId == branch.SalonId &&
                            invoice.BranchId == branch.BranchId &&
                            invoice.AppointmentId != null &&
                            invoice.Status == InvoiceStatuses.Posted &&
                            invoice.CreatedAtUtc <= asOfUtc)
                        .Select(invoice => invoice.AppointmentId)
                        .Distinct();

                    var conversionQuery =
                        from appointment in appointments
                        join convertedId in convertedAppointmentIds
                            on (long?)appointment.Id equals convertedId into matches
                        from convertedId in matches.DefaultIfEmpty()
                        group convertedId by appointment.LocalAppointmentDate;

                    totalCount = await conversionQuery.CountAsync(token);

                    var conversionPage = await conversionQuery
                        .Select(group => new
                        {
                            Date = group.Key,
                            AppointmentCount = group.Count(),
                            ConvertedCount = group.Count(convertedId => convertedId != null)
                        })
                        .OrderBy(item => item.Date)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = conversionPage
                        .Select(item =>
                        {
                            var rate = item.AppointmentCount == 0
                                ? 0m
                                : decimal.Round(
                                    item.ConvertedCount * 100m /
                                    item.AppointmentCount,
                                    2);

                            return new TabularReportRowResult(
                                item.Date.ToString("dd-MM-yyyy"),
                                item.Date.ToString("dd-MM-yyyy"),
                                "Appointment to posted invoice",
                                item.AppointmentCount,
                                item.ConvertedCount,
                                rate);
                        })
                        .ToArray();

                    break;
                }

            case "peak-hours-report":
                {
                    var peakHourQuery = appointments
                        .GroupBy(item => item.LocalStartTimeSnapshot.Hour);

                    totalCount = await peakHourQuery.CountAsync(token);

                    rows = await peakHourQuery
                        .OrderByDescending(group => group.Count())
                        .ThenBy(group => group.Key)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ToString(),
                            group.Key.ToString("00") + ":00",
                            "Appointment start hour",
                            group.Count(),
                            group.Count(item =>
                                item.Status == AppointmentStatuses.Completed),
                            group.Count(item =>
                                item.Status == AppointmentStatuses.NoShow)))
                        .ToArrayAsync(token);

                    break;
                }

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
                rows = completionPage.Select(item => new TabularReportRowResult(item.Date.ToString("dd-MM-yyyy"), item.Date.ToString("dd-MM-yyyy"), "Completed appointments", item.Completed, item.Total, 0)).ToArray(); break;

            //case "service-performance":
            //    var serviceQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.LineType == InvoiceLineTypes.Service && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
            //        .GroupBy(item => new { item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
            //    totalCount = await serviceQuery.CountAsync(token); rows = await serviceQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, "Service sales", (int)group.Sum(item => item.Quantity), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;

            case "service-performance":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token,
                            filters);

                    var serviceQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!serviceFilterId.HasValue || item.ServiceId == serviceFilterId.Value) && (!employeeFilterId.HasValue || _dbContext.InvoiceLineEmployees.Any(emp => emp.InvoiceLineId == item.Id && emp.IsPrimary && emp.EmployeeId == employeeFilterId.Value)))
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await serviceQuery.CountAsync(token);

                    var servicePage = await serviceQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount),
                            Tax = group.Sum(item => item.TaxAmount)
                        })
                        .OrderByDescending(item => item.NetSales)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = servicePage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            (int)item.Quantity,
                            item.NetSales,
                            item.Tax))
                        .ToArray();

                    break;
                }

            case "service-wise-quantity":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token);

                    var quantityQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await quantityQuery.CountAsync(token);

                    var quantityPage = await quantityQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Transactions = group.Count(),
                            Quantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount)
                        })
                        .OrderByDescending(item => item.Quantity)
                        .ThenByDescending(item => item.NetSales)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = quantityPage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            item.Transactions,
                            item.Quantity,
                            item.NetSales))
                        .ToArray();

                    break;
                }

            case "service-wise-revenue":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token);

                    var revenueQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await revenueQuery.CountAsync(token);

                    var revenuePage = await revenueQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            Revenue = group.Sum(item => item.LineTotalAmount),
                            Tax = group.Sum(item => item.TaxAmount)
                        })
                        .OrderByDescending(item => item.Revenue)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = revenuePage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            (int)item.Quantity,
                            item.Revenue,
                            item.Tax))
                        .ToArray();

                    break;
                }

            case "service-wise-discount":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token);

                    var serviceDiscountQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await serviceDiscountQuery.CountAsync(token);

                    var discountPage = await serviceDiscountQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            Discount = group.Sum(item =>
                                item.LineAdjustmentAmount +
                                item.AllocatedInvoiceAdjustmentAmount),
                            NetSales = group.Sum(item => item.LineTotalAmount)
                        })
                        .OrderByDescending(item => item.Discount)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = discountPage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            (int)item.Quantity,
                            item.Discount,
                            item.NetSales))
                        .ToArray();

                    break;
                }

            case "service-wise-tax":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token);

                    var taxQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await taxQuery.CountAsync(token);

                    var taxPage = await taxQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            Tax = group.Sum(item => item.TaxAmount),
                            Taxable = group.Sum(item => item.TaxableBaseAmount)
                        })
                        .OrderByDescending(item => item.Tax)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = taxPage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            (int)item.Quantity,
                            item.Tax,
                            item.Taxable))
                        .ToArray();

                    break;
                }

            case "most-popular-services":
            case "least-popular-services":
                {
                    var popularityQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await popularityQuery.CountAsync(token);

                    var popularityPage = await popularityQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount),
                            Tax = group.Sum(item => item.TaxAmount)
                        })
                        .ToArrayAsync(token);

                    var ordered = reportKey == "most-popular-services"
                        ? popularityPage
                            .OrderByDescending(item => item.Quantity)
                            .ThenByDescending(item => item.NetSales)
                        : popularityPage
                            .OrderBy(item => item.Quantity)
                            .ThenBy(item => item.NetSales);

                    rows = ordered
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            "Service popularity by sold quantity",
                            (int)item.Quantity,
                            item.NetSales,
                            item.Tax))
                        .ToArray();

                    break;
                }

            case "average-service-value":
                {
                    var averageServiceQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await averageServiceQuery.CountAsync(token);

                    var averageServicePage = await averageServiceQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount)
                        })
                        .OrderByDescending(item =>
                            item.Quantity == 0m
                                ? 0m
                                : item.NetSales / item.Quantity)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = averageServicePage
                        .Select(item =>
                        {
                            var averageValue = item.Quantity == 0m
                                ? 0m
                                : item.NetSales / item.Quantity;

                            return new TabularReportRowResult(
                                item.ItemCodeSnapshot,
                                item.ItemNameEnglishSnapshot,
                                "Average service value",
                                (int)item.Quantity,
                                averageValue,
                                item.NetSales);
                        })
                        .ToArray();

                    break;
                }

            case "service-usage-booking-trend":
                {
                    var serviceTrendQuery = _dbContext.AppointmentServices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.DeletedAtUtc == null &&
                            item.Appointment.DeletedAtUtc == null &&
                            item.Appointment.BranchId == branch.BranchId &&
                            item.Appointment.CreatedAtUtc <= asOfUtc &&
                            item.Appointment.LocalAppointmentDate >= from &&
                            item.Appointment.LocalAppointmentDate <= to)
                        .GroupBy(item => new
                        {
                            item.Appointment.LocalAppointmentDate,
                            item.ServiceCodeSnapshot,
                            item.ServiceNameEnglishSnapshot
                        });

                    totalCount = await serviceTrendQuery.CountAsync(token);

                    rows = await serviceTrendQuery
                        .OrderBy(group => group.Key.LocalAppointmentDate)
                        .ThenByDescending(group => group.Sum(item => item.Quantity))
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.LocalAppointmentDate.ToString("dd-MM-yyyy") +
                                ":" + group.Key.ServiceCodeSnapshot,
                            group.Key.ServiceNameEnglishSnapshot,
                            group.Key.LocalAppointmentDate.ToString("dd-MM-yyyy") +
                                " · " + group.Key.ServiceCodeSnapshot,
                            group.Sum(item => item.Quantity),
                            group.Sum(item =>
                                item.UnitPriceSnapshot *
                                item.Quantity),
                            group.Count(item =>
                                item.Status ==
                                    AppointmentServiceStatuses.Completed)))
                        .ToArrayAsync(token);

                    break;
                }

            case "service-category-performance":
                var categoryQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.ServiceId != null && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.Service!.Category.Code, item.Service.Category.NameEnglish });
                totalCount = await categoryQuery.CountAsync(token); rows = await categoryQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Code, group.Key.NameEnglish, "Service category", group.Count(), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;
            case "active-packages":
                {
                    var activePackageQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Status == CustomerPackageStatuses.Active &&
                            item.StartDate <= to &&
                            item.ExpiryDate >= to);

                    totalCount = await activePackageQuery.CountAsync(token);

                    rows = await activePackageQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PackageNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd-MM-yyyy"),
                            item.Balances.Count,
                            item.PurchasedPrice,
                            item.Balances.Sum(balance => balance.RemainingQuantity)))
                        .ToArrayAsync(token);

                    break;
                }

            case "expired-packages":
            case "package-expiry-report":
                {
                    var packageExpiryQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.ExpiryDate >= from &&
                            item.ExpiryDate <= to);

                    totalCount = await packageExpiryQuery.CountAsync(token);

                    rows = await packageExpiryQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PackageNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd-MM-yyyy") +
                                " · " + item.Status,
                            item.Balances.Count,
                            item.PurchasedPrice,
                            item.Balances.Sum(balance => balance.RemainingQuantity)))
                        .ToArrayAsync(token);

                    break;
                }

            case "package-utilization":
                {
                    var packageUsageStart = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var packageUsageEnd = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var packageUtilizationQuery = _dbContext.CustomerPackageUsageTransactions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.TransactionType == CustomerPackageUsageTypes.Consume &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.OccurredAtUtc >= packageUsageStart &&
                            item.OccurredAtUtc < packageUsageEnd)
                        .GroupBy(item => new
                        {
                            item.CustomerPackage.PackageCodeSnapshot,
                            item.CustomerPackage.PackageNameEnglishSnapshot
                        });

                    totalCount = await packageUtilizationQuery.CountAsync(token);

                    rows = await packageUtilizationQuery
                        .OrderByDescending(group =>
                            group.Sum(item => Math.Abs(item.QuantityDelta)))
                        .ThenBy(group => group.Key.PackageNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.PackageCodeSnapshot,
                            group.Key.PackageNameEnglishSnapshot,
                            "Package redemption",
                            group.Count(),
                            group.Sum(item => Math.Abs(item.QuantityDelta)),
                            group.Select(item => item.CustomerPackageId)
                                .Distinct()
                                .Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "package-balance":
                {
                    var packageBalanceQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Status != CustomerPackageStatuses.Cancelled);

                    totalCount = await packageBalanceQuery.CountAsync(token);

                    rows = await packageBalanceQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PackageNameEnglishSnapshot +
                                " · " + item.Status +
                                " · Expiry " + item.ExpiryDate.ToString("dd-MM-yyyy"),
                            item.Balances.Count,
                            item.Balances.Sum(balance => balance.RemainingQuantity),
                            item.Balances.Sum(balance => balance.AllowedQuantitySnapshot)))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-wise-package":
                {
                    var customerPackageQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to)
                        .GroupBy(item => new
                        {
                            item.CustomerId,
                            item.Customer.Code,
                            item.Customer.FullName
                        });

                    totalCount = await customerPackageQuery.CountAsync(token);

                    rows = await customerPackageQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.PurchasedPrice))
                        .ThenBy(group => group.Key.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.Code,
                            group.Key.FullName,
                            "Package purchases",
                            group.Count(),
                            group.Sum(item => item.PurchasedPrice),
                            group.Count(item =>
                                item.Status == CustomerPackageStatuses.Active)))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-package":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchPackageQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.PurchaseBranchId) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to)
                        .GroupBy(item => new
                        {
                            item.PurchaseBranchId,
                            item.PurchaseBranch.Code,
                            item.PurchaseBranch.Name
                        });

                    totalCount = await branchPackageQuery.CountAsync(token);

                    rows = await branchPackageQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.PurchasedPrice))
                        .ThenBy(group => group.Key.PurchaseBranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.PurchaseBranchId.ToString(),
                            group.Key.Code + " - " + group.Key.Name,
                            "Package purchases",
                            group.Count(),
                            group.Sum(item => item.PurchasedPrice),
                            group.Count(item =>
                                item.Status == CustomerPackageStatuses.Active)))
                        .ToArrayAsync(token);

                    break;
                }

            case "package-redemption-report":
                {
                    var redemptionStart = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var redemptionEnd = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var redemptionQuery = _dbContext.CustomerPackageUsageTransactions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.TransactionType == CustomerPackageUsageTypes.Consume &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.OccurredAtUtc >= redemptionStart &&
                            item.OccurredAtUtc < redemptionEnd);

                    totalCount = await redemptionQuery.CountAsync(token);

                    rows = await redemptionQuery
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.CustomerPackage.PackageNameEnglishSnapshot +
                                " · " + item.Service.NameEnglish +
                                " · " + item.OccurredAtUtc.ToString("dd-MM-yyyy HH:mm"),
                            1,
                            Math.Abs(item.QuantityDelta),
                            item.BalanceAfter))
                        .ToArrayAsync(token);

                    break;
                }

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
                var customerSpendingQuery = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoiceStatuses.Posted && item.CustomerId != null && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.CustomerId, item.CustomerCodeSnapshot, item.CustomerNameSnapshot }).Where(group => reportKey == "customer-spending" || group.Count() > 1);
                totalCount = await customerSpendingQuery.CountAsync(token); rows = await customerSpendingQuery.OrderByDescending(group => group.Sum(item => item.GrandTotalAmount - item.RefundedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.CustomerId!.Value.ToString(), group.Key.CustomerNameSnapshot ?? "Customer", group.Key.CustomerCodeSnapshot ?? "", group.Count(), group.Sum(item => item.GrandTotalAmount - item.RefundedAmount), 0)).ToArrayAsync(token); break;
            case "active-membership":
                {
                    var activeMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CancelledAtUtc == null &&
                            item.StartDate <= to &&
                            item.ExpiryDate >= to);

                    totalCount = await activeMembershipQuery.CountAsync(token);

                    rows = await activeMembershipQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · " + item.StartDate.ToString("dd-MM-yyyy") +
                                " to " + item.ExpiryDate.ToString("dd-MM-yyyy"),
                            1,
                            item.PaidAmount,
                            item.DiscountPercentageSnapshot))
                        .ToArrayAsync(token);

                    break;
                }

            case "expired-membership":
            case "membership-expiry-upcoming":
                {
                    var expiryMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CancelledAtUtc == null &&
                            item.ExpiryDate >= from &&
                            item.ExpiryDate <= to);

                    totalCount = await expiryMembershipQuery.CountAsync(token);

                    rows = await expiryMembershipQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd-MM-yyyy"),
                            1,
                            item.PaidAmount,
                            item.DiscountPercentageSnapshot))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-renewal":
                {
                    var renewalQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.RenewedFromSubscriptionId != null &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to);

                    totalCount = await renewalQuery.CountAsync(token);

                    rows = await renewalQuery
                        .OrderByDescending(item => item.PurchaseDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · Renewed " + item.PurchaseDate.ToString("dd-MM-yyyy"),
                            1,
                            item.PaidAmount,
                            item.RenewedFromSubscriptionId ?? 0))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-utilization":
                {
                    var utilizationQuery = _dbContext.InvoiceAdjustments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.MembershipSubscriptionId != null &&
                            item.AdjustmentType == InvoiceAdjustmentTypes.MembershipDiscount &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            SubscriptionId = item.MembershipSubscriptionId!.Value,
                            CustomerName = item.MembershipSubscription!.Customer.FullName,
                            item.MembershipSubscription.PlanNameEnglishSnapshot
                        });

                    totalCount = await utilizationQuery.CountAsync(token);

                    rows = await utilizationQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.CalculatedAmount))
                        .ThenBy(group => group.Key.CustomerName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.SubscriptionId.ToString(),
                            group.Key.CustomerName,
                            group.Key.PlanNameEnglishSnapshot,
                            group.Select(item => item.InvoiceId).Distinct().Count(),
                            group.Sum(item => item.CalculatedAmount),
                            group.Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-balance":
                {
                    var balanceQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CancelledAtUtc == null &&
                            item.StartDate <= to &&
                            item.ExpiryDate >= to);

                    totalCount = await balanceQuery.CountAsync(token);

                    var balancePage = await balanceQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            CustomerName = item.Customer.FullName,
                            item.PlanNameEnglishSnapshot,
                            item.ExpiryDate,
                            item.DiscountPercentageSnapshot
                        })
                        .ToArrayAsync(token);

                    rows = balancePage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.CustomerName,
                            item.PlanNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd-MM-yyyy"),
                            1,
                            Math.Max(0, item.ExpiryDate.DayNumber - to.DayNumber + 1),
                            item.DiscountPercentageSnapshot))
                        .ToArray();

                    break;
                }

            case "customer-wise-membership":
                {
                    var customerMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to)
                        .GroupBy(item => new
                        {
                            item.CustomerId,
                            item.Customer.Code,
                            item.Customer.FullName
                        });

                    totalCount = await customerMembershipQuery.CountAsync(token);

                    rows = await customerMembershipQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.PaidAmount))
                        .ThenBy(group => group.Key.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.Code,
                            group.Key.FullName,
                            "Membership purchases",
                            group.Count(),
                            group.Sum(item => item.PaidAmount),
                            group.Average(item => item.DiscountPercentageSnapshot)))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-membership":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.PurchaseBranchId) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to)
                        .GroupBy(item => new
                        {
                            item.PurchaseBranchId,
                            item.PurchaseBranch.Code,
                            item.PurchaseBranch.Name
                        });

                    totalCount = await branchMembershipQuery.CountAsync(token);

                    rows = await branchMembershipQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.PaidAmount))
                        .ThenBy(group => group.Key.PurchaseBranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.PurchaseBranchId.ToString(),
                            group.Key.Code + " - " + group.Key.Name,
                            "Membership purchases",
                            group.Count(),
                            group.Sum(item => item.PaidAmount),
                            group.Average(item => item.DiscountPercentageSnapshot)))
                        .ToArrayAsync(token);

                    break;
                }

            case "unused-membership-report":
                {
                    var unusedMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CancelledAtUtc == null &&
                            item.StartDate <= to &&
                            item.ExpiryDate >= to &&
                            !_dbContext.InvoiceAdjustments.Any(adjustment =>
                                adjustment.SalonId == branch.SalonId &&
                                adjustment.MembershipSubscriptionId == item.Id &&
                                adjustment.AdjustmentType ==
                                    InvoiceAdjustmentTypes.MembershipDiscount &&
                                adjustment.Invoice.Status == InvoiceStatuses.Posted &&
                                adjustment.CreatedAtUtc <= asOfUtc));

                    totalCount = await unusedMembershipQuery.CountAsync(token);

                    rows = await unusedMembershipQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd-MM-yyyy"),
                            0,
                            item.PaidAmount,
                            item.DiscountPercentageSnapshot))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-discount-report":
                {
                    var membershipDiscountQuery = _dbContext.InvoiceAdjustments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.MembershipSubscriptionId != null &&
                            item.AdjustmentType == InvoiceAdjustmentTypes.MembershipDiscount &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.MembershipSubscription!.PlanCodeSnapshot,
                            item.MembershipSubscription.PlanNameEnglishSnapshot
                        });

                    totalCount = await membershipDiscountQuery.CountAsync(token);

                    rows = await membershipDiscountQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.CalculatedAmount))
                        .ThenBy(group => group.Key.PlanNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.PlanCodeSnapshot,
                            group.Key.PlanNameEnglishSnapshot,
                            "Membership discount",
                            group.Count(),
                            group.Sum(item => item.CalculatedAmount),
                            group.Select(item => item.InvoiceId).Distinct().Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-performance":
                var membershipPerformanceQuery = _dbContext.MembershipSubscriptions.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.PurchaseBranchId == branch.BranchId && item.PurchaseDate >= from && item.PurchaseDate <= to)
                    .GroupBy(item => new { item.PlanCodeSnapshot, item.PlanNameEnglishSnapshot });
                totalCount = await membershipPerformanceQuery.CountAsync(token); rows = await membershipPerformanceQuery.OrderByDescending(group => group.Sum(item => item.PaidAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.PlanCodeSnapshot, group.Key.PlanNameEnglishSnapshot, "Membership sales", group.Count(), group.Sum(item => item.PaidAmount), group.Sum(item => item.DiscountPercentageSnapshot))).ToArrayAsync(token); break;
            case "loyalty-activity":
                var loyaltyStart = from.ToDateTime(TimeOnly.MinValue); var loyaltyEnd = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
                var loyaltyActivityQuery = _dbContext.LoyaltyTransactions.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.OccurredAtUtc >= loyaltyStart && item.OccurredAtUtc < loyaltyEnd)
                    .GroupBy(item => item.TransactionType);
                totalCount = await loyaltyActivityQuery.CountAsync(token); rows = await loyaltyActivityQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Loyalty transactions", group.Count(), group.Sum(item => item.PointsDelta), 0)).ToArrayAsync(token); break;
            case "employee-sales":
                var employeeSalesQuery = _dbContext.InvoiceLineEmployees.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc && item.IsPrimary && item.InvoiceLine.Invoice.BranchId == branch.BranchId && item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.LineType == InvoiceLineTypes.Service && item.InvoiceLine.Invoice.LocalBusinessDate >= from && item.InvoiceLine.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value) && (!serviceFilterId.HasValue || item.InvoiceLine.ServiceId == serviceFilterId.Value))
                    .GroupBy(item => new { item.EmployeeCodeSnapshot, item.EmployeeNameEnglishSnapshot });
                totalCount = await employeeSalesQuery.CountAsync(token); rows = await employeeSalesQuery.OrderByDescending(group => group.Sum(item => item.InvoiceLine.LineTotalAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.EmployeeCodeSnapshot, group.Key.EmployeeNameEnglishSnapshot, "Primary service sales", group.Count(), group.Sum(item => item.InvoiceLine.LineTotalAmount), 0)).ToArrayAsync(token); break;
            case "staff-target-vs-achievement":
                {
                    var employeeQuery = _dbContext.EmployeeBranchAssignments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.IsActive &&
                            item.DeletedAtUtc == null &&
                            item.Employee.IsActive &&
                            item.Employee.DeletedAtUtc == null &&
                            item.CreatedAtUtc <= asOfUtc)
                        .OrderBy(item => item.Employee.NameEnglish)
                        .Select(item => new
                        {
                            item.EmployeeId,
                            item.Employee.Code,
                            item.Employee.NameEnglish,
                            item.Employee.Target
                        });

                    totalCount = await employeeQuery.CountAsync(token);

                    var employeePage = await employeeQuery
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    var employeeIds = employeePage
                        .Select(item => item.EmployeeId)
                        .ToArray();

                    var achievementRows = await _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            employeeIds.Contains(item.EmployeeId) &&
                            item.IsPrimary &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => item.EmployeeId)
                        .Select(group => new
                        {
                            EmployeeId = group.Key,
                            Transactions = group.Count(),
                            Achievement = group.Sum(item => item.InvoiceLine.LineTotalAmount)
                        })
                        .ToArrayAsync(token);

                    var achievementByEmployee = achievementRows
                        .ToDictionary(item => item.EmployeeId);

                    rows = employeePage
                        .Select(item =>
                        {
                            achievementByEmployee.TryGetValue(
                                item.EmployeeId,
                                out var achievement);

                            var achieved = achievement?.Achievement ?? 0m;
                            var target = (decimal)item.Target;
                            var percentage = target > 0m
                                ? (achieved / target) * 100m
                                : 0m;

                            return new TabularReportRowResult(
                                item.Code,
                                item.NameEnglish,
                                $"Target {target:0.###} · Achievement {percentage:0.##}%",
                                achievement?.Transactions ?? 0,
                                achieved,
                                target);
                        })
                        .ToArray();

                    break;
                }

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
            case "brand-wise-sales":
                {
                    var brandQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.ProductId != null &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => item.Product!.Brand ?? "Unbranded");

                    totalCount = await brandQuery.CountAsync(token);

                    rows = await brandQuery
                        .OrderByDescending(group => group.Sum(item => item.LineTotalAmount))
                        .ThenBy(group => group.Key)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key,
                            group.Key,
                            "Product brand sales",
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item => item.LineTotalAmount),
                            group.Sum(item => item.ProductTotalCostSnapshot ?? 0m)))
                        .ToArrayAsync(token);

                    break;
                }

            case "staff-product-sales":
                {
                    var staffProductQuery = _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsPrimary &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Product &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        });

                    totalCount = await staffProductQuery.CountAsync(token);

                    rows = await staffProductQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.InvoiceLine.LineTotalAmount))
                        .ThenBy(group => group.Key.EmployeeNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            "Primary product sales",
                            (int)group.Sum(item => item.InvoiceLine.Quantity),
                            group.Sum(item => item.InvoiceLine.LineTotalAmount),
                            group.Sum(item =>
                                item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "top-selling-products-report":
            case "slow-moving-products":
                {
                    var branchProducts = await _dbContext.BranchProductSettings
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.IsActive &&
                            item.DeletedAtUtc == null &&
                            item.Product.IsActive &&
                            item.Product.DeletedAtUtc == null)
                        .Select(item => new
                        {
                            item.ProductId,
                            item.Product.Code,
                            item.Product.NameEnglish
                        })
                        .OrderBy(item => item.NameEnglish)
                        .ToArrayAsync(token);

                    if (branchProducts.Length == 0)
                    {
                        branchProducts = await _dbContext.Products
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.IsActive &&
                                item.DeletedAtUtc == null)
                            .Select(item => new
                            {
                                ProductId = item.Id,
                                item.Code,
                                item.NameEnglish
                            })
                            .OrderBy(item => item.NameEnglish)
                            .ToArrayAsync(token);
                    }

                    var productIds = branchProducts
                        .Select(item => item.ProductId)
                        .ToArray();

                    var sales = await _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.ProductId != null &&
                            productIds.Contains(item.ProductId.Value) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => item.ProductId!.Value)
                        .Select(group => new
                        {
                            ProductId = group.Key,
                            SoldQuantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount),
                            Cost = group.Sum(item =>
                                item.ProductTotalCostSnapshot ?? 0m)
                        })
                        .ToArrayAsync(token);

                    var salesByProduct = sales
                        .ToDictionary(item => item.ProductId);

                    var stockByProduct = await _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            productIds.Contains(item.ProductId))
                        .ToDictionaryAsync(
                            item => item.ProductId,
                            item => item.QuantityOnHand,
                            token);

                    var rankedProducts = branchProducts
                        .Select(item =>
                        {
                            salesByProduct.TryGetValue(
                                item.ProductId,
                                out var sale);

                            return new
                            {
                                item.ProductId,
                                item.Code,
                                item.NameEnglish,
                                SoldQuantity = sale?.SoldQuantity ?? 0m,
                                NetSales = sale?.NetSales ?? 0m,
                                Cost = sale?.Cost ?? 0m,
                                StockOnHand =
                                    stockByProduct.TryGetValue(
                                        item.ProductId,
                                        out var stock)
                                        ? stock
                                        : 0m
                            };
                        });

                    rankedProducts = reportKey == "top-selling-products-report"
                        ? rankedProducts
                            .OrderByDescending(item => item.SoldQuantity)
                            .ThenByDescending(item => item.NetSales)
                            .ThenBy(item => item.NameEnglish)
                        : rankedProducts
                            .OrderBy(item => item.SoldQuantity)
                            .ThenBy(item => item.NetSales)
                            .ThenBy(item => item.NameEnglish);

                    var rankedProductArray = rankedProducts.ToArray();

                    totalCount = rankedProductArray.Length;

                    rows = rankedProductArray
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            reportKey == "top-selling-products-report"
                                ? item.Code
                                : item.ProductId.ToString(),
                            item.NameEnglish,
                            item.SoldQuantity == 0m
                                ? $"{item.Code} · No sales in selected period"
                                : item.Code,
                            (int)item.SoldQuantity,
                            item.NetSales,
                            reportKey == "slow-moving-products"
                                ? item.StockOnHand
                                : item.Cost))
                        .ToArray();

                    break;
                }

            case "product-profitability":
                {
                    var profitabilityQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await profitabilityQuery.CountAsync(token);

                    var profitPage = await profitabilityQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            Revenue = group.Sum(item => item.LineTotalAmount),
                            Cost = group.Sum(item =>
                                item.ProductTotalCostSnapshot ?? 0m)
                        })
                        .OrderByDescending(item => item.Revenue - item.Cost)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = profitPage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            $"Revenue {item.Revenue:0.###} · Cost {item.Cost:0.###}",
                            (int)item.Quantity,
                            item.Revenue - item.Cost,
                            item.Revenue))
                        .ToArray();

                    break;
                }

            case "product-discount-report":
                {
                    var productDiscountQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await productDiscountQuery.CountAsync(token);

                    rows = await productDiscountQuery
                        .OrderByDescending(group => group.Sum(item =>
                            item.LineAdjustmentAmount +
                            item.AllocatedInvoiceAdjustmentAmount))
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            "Product discount",
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item =>
                                item.LineAdjustmentAmount +
                                item.AllocatedInvoiceAdjustmentAmount),
                            group.Sum(item => item.LineTotalAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-return-report":
                {
                    var returnQuery = _dbContext.SalesReturnLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Product &&
                            item.SalesReturn.Status == SalesReturnStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.SalesReturn.CreatedAtUtc <= asOfUtc &&
                            item.SalesReturn.LocalBusinessDate >= from &&
                            item.SalesReturn.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.InvoiceLine.ItemCodeSnapshot,
                            item.InvoiceLine.ItemNameEnglishSnapshot
                        });

                    totalCount = await returnQuery.CountAsync(token);

                    rows = await returnQuery
                        .OrderByDescending(group => group.Sum(item => item.ReturnTotalAmount))
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            "Posted product returns",
                            (int)group.Sum(item => item.ReturnedQuantity),
                            group.Sum(item => item.ReturnTotalAmount),
                            group.Sum(item => item.TaxAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-tax-report":
                {
                    var productTaxQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await productTaxQuery.CountAsync(token);

                    rows = await productTaxQuery
                        .OrderByDescending(group => group.Sum(item => item.TaxAmount))
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            "Product tax",
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item => item.TaxAmount),
                            group.Sum(item => item.TaxableBaseAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-performance":
                var productQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.LineType == InvoiceLineTypes.Product && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!productFilterId.HasValue || item.ProductId == productFilterId.Value))
                    .GroupBy(item => new { item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await productQuery.CountAsync(token); rows = await productQuery.OrderByDescending(group => group.Sum(item => item.LineTotalAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, "Product sales", (int)group.Sum(item => item.Quantity), group.Sum(item => item.LineTotalAmount), group.Sum(item => item.ProductTotalCostSnapshot ?? 0))).ToArrayAsync(token); break;
            case "current-stock-report":
                {
                    var currentStockQuery = _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Product.TrackStock);

                    totalCount = await currentStockQuery.CountAsync(token);

                    rows = await currentStockQuery
                        .OrderBy(item => item.Product.NameEnglish)
                        .ThenBy(item => item.ProductId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ProductId.ToString(),
                            item.Product.NameEnglish,
                            item.Product.Code,
                            (int)item.QuantityOnHand,
                            item.QuantityOnHand * item.AverageUnitCost,
                            item.QuantityReserved))
                        .ToArrayAsync(token);

                    break;
                }

            case "stock-in-report":
            case "stock-out-report":
                {
                    var isStockIn = reportKey == "stock-in-report";

                    var stockFlowQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to &&
                            (isStockIn
                                ? item.QuantityDelta > 0m
                                : item.QuantityDelta < 0m));

                    totalCount = await stockFlowQuery.CountAsync(token);

                    var stockFlowPage = await stockFlowQuery
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.Product.NameEnglish,
                            item.Product.Code,
                            item.StockTransaction.TransactionType,
                            item.StockTransaction.TransactionNumber,
                            item.StockTransaction.LocalBusinessDate,
                            item.QuantityDelta,
                            item.QuantityAfter,
                            item.UnitCostSnapshot
                        })
                        .ToArrayAsync(token);

                    rows = stockFlowPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.NameEnglish,
                            $"{item.LocalBusinessDate:dd-MM-yyyy} · {item.TransactionType} · {item.TransactionNumber} · {item.Code}",
                            1,
                            Math.Abs(item.QuantityDelta),
                            item.QuantityAfter))
                        .ToArray();

                    break;
                }

            case "stock-transfer-report":
                {
                    var transferQuery = _dbContext.InventoryTransfers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            (item.SourceBranchId == branch.BranchId ||
                             item.DestinationBranchId == branch.BranchId) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalTransferDate >= from &&
                            item.LocalTransferDate <= to);

                    totalCount = await transferQuery.CountAsync(token);

                    var transferPage = await transferQuery
                        .OrderByDescending(item => item.LocalTransferDate)
                        .ThenBy(item => item.TransferNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.TransferNumber,
                            item.LocalTransferDate,
                            item.Status,
                            SourceCode = item.SourceBranch.Code,
                            SourceName = item.SourceBranch.Name,
                            DestinationCode = item.DestinationBranch.Code,
                            DestinationName = item.DestinationBranch.Name,
                            LineCount = item.Lines.Count(),
                            ShippedQuantity = item.Lines.Sum(line => line.ShippedQuantity),
                            ReceivedQuantity = item.Lines.Sum(line => line.ReceivedQuantity)
                        })
                        .ToArrayAsync(token);

                    rows = transferPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.TransferNumber ?? $"Transfer {item.Id}",
                            $"{item.LocalTransferDate:dd-MM-yyyy} · {item.SourceCode} {item.SourceName} → {item.DestinationCode} {item.DestinationName} · {item.Status}",
                            item.LineCount,
                            item.ShippedQuantity,
                            item.ReceivedQuantity))
                        .ToArray();

                    break;
                }

            case "stock-adjustment-report":
                {
                    var adjustmentQuery = _dbContext.StockTransactions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.TransactionType == StockTransactionTypes.ManualAdjustment &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to);

                    totalCount = await adjustmentQuery.CountAsync(token);

                    var adjustmentPage = await adjustmentQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.TransactionNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.TransactionNumber,
                            item.LocalBusinessDate,
                            item.Reason,
                            MovementCount = item.Movements.Count(),
                            QuantityDelta = item.Movements.Sum(movement => movement.QuantityDelta),
                            CostImpact = item.Movements.Sum(movement =>
                                movement.QuantityDelta * movement.UnitCostSnapshot)
                        })
                        .ToArrayAsync(token);

                    rows = adjustmentPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.TransactionNumber,
                            $"{item.LocalBusinessDate:dd-MM-yyyy} · {item.Reason ?? "Manual adjustment"}",
                            item.MovementCount,
                            item.QuantityDelta,
                            item.CostImpact))
                        .ToArray();

                    break;
                }

            case "purchase-receipt-report":
                {
                    var receiptQuery = _dbContext.GoodsReceipts
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalReceiptDate >= from &&
                            item.LocalReceiptDate <= to);

                    totalCount = await receiptQuery.CountAsync(token);

                    rows = await receiptQuery
                        .OrderByDescending(item => item.LocalReceiptDate)
                        .ThenBy(item => item.ReceiptNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.ReceiptNumber ?? item.Id.ToString(),
                            item.LocalReceiptDate.ToString("dd-MM-yyyy") +
                                " · " + item.Supplier.NameEnglish +
                                " · " + item.Status +
                                (item.SupplierInvoiceNumber == null
                                    ? string.Empty
                                    : " · Invoice " + item.SupplierInvoiceNumber),
                            item.Lines.Count(),
                            item.TotalAmount,
                            item.TaxAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "purchase-return-report-inventory":
                {
                    var supplierReturnQuery = _dbContext.StockTransactions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.TransactionType == StockTransactionTypes.SupplierReturn &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to);

                    totalCount = await supplierReturnQuery.CountAsync(token);

                    var supplierReturnPage = await supplierReturnQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.TransactionNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.TransactionNumber,
                            item.LocalBusinessDate,
                            item.SourceReferenceNumber,
                            item.Reason,
                            MovementCount = item.Movements.Count(),
                            Quantity = item.Movements.Sum(movement =>
                                Math.Abs(movement.QuantityDelta)),
                            CostAmount = item.Movements.Sum(movement =>
                                Math.Abs(movement.QuantityDelta) *
                                movement.UnitCostSnapshot)
                        })
                        .ToArrayAsync(token);

                    rows = supplierReturnPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.TransactionNumber,
                            $"{item.LocalBusinessDate:dd-MM-yyyy} · {item.SourceReferenceNumber ?? "Supplier return"} · {item.Reason ?? string.Empty}",
                            item.MovementCount,
                            item.Quantity,
                            item.CostAmount))
                        .ToArray();

                    break;
                }

            case "out-of-stock-report":
                {
                    var outOfStockQuery = _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Product.TrackStock &&
                            item.QuantityOnHand <= 0m);

                    totalCount = await outOfStockQuery.CountAsync(token);

                    rows = await outOfStockQuery
                        .OrderBy(item => item.Product.NameEnglish)
                        .ThenBy(item => item.ProductId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ProductId.ToString(),
                            item.Product.NameEnglish,
                            item.Product.Code,
                            0,
                            item.AverageUnitCost,
                            item.QuantityReserved))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-consumption-report":
                {
                    var consumptionQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.StockTransaction.TransactionType == StockTransactionTypes.PosSale &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ProductId,
                            item.Product.Code,
                            item.Product.NameEnglish
                        });

                    totalCount = await consumptionQuery.CountAsync(token);

                    var consumptionPage = await consumptionQuery
                        .Select(group => new
                        {
                            group.Key.ProductId,
                            group.Key.Code,
                            group.Key.NameEnglish,
                            Quantity = group.Sum(item =>
                                Math.Abs(item.QuantityDelta)),
                            CostAmount = group.Sum(item =>
                                Math.Abs(item.QuantityDelta) *
                                item.UnitCostSnapshot),
                            MovementCount = group.Count()
                        })
                        .OrderByDescending(item => item.Quantity)
                        .ThenBy(item => item.NameEnglish)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = consumptionPage
                        .Select(item => new TabularReportRowResult(
                            item.ProductId.ToString(),
                            item.NameEnglish,
                            item.Code,
                            item.MovementCount,
                            item.Quantity,
                            item.CostAmount))
                        .ToArray();

                    break;
                }

            case "wastage-report":
                {
                    var wastageQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.StockTransaction.TransactionType == StockTransactionTypes.DamageWastage &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to);

                    totalCount = await wastageQuery.CountAsync(token);

                    rows = await wastageQuery
                        .OrderByDescending(item => item.StockTransaction.LocalBusinessDate)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Product.NameEnglish,
                            item.StockTransaction.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · " +
                                (item.StockTransaction.Reason ?? "Damage / wastage"),
                            1,
                            Math.Abs(item.QuantityDelta),
                            Math.Abs(item.QuantityDelta) * item.UnitCostSnapshot))
                        .ToArrayAsync(token);

                    break;
                }

            case "stock-ledger":
                {
                    var ledgerQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to);

                    totalCount = await ledgerQuery.CountAsync(token);

                    rows = await ledgerQuery
                        .OrderBy(item => item.StockTransaction.LocalBusinessDate)
                        .ThenBy(item => item.OccurredAtUtc)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Product.NameEnglish,
                            item.StockTransaction.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · " + item.StockTransaction.TransactionNumber +
                                " · " + item.StockTransaction.TransactionType,
                            1,
                            item.QuantityDelta,
                            item.QuantityAfter))
                        .ToArrayAsync(token);

                    break;
                }

            case "stock-valuation":
                var stockValuationQuery = _dbContext.BranchStockBalances.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId).OrderByDescending(item => item.QuantityOnHand * item.AverageUnitCost).ThenBy(item => item.ProductId)
                    .Select(item => new TabularReportRowResult(item.ProductId.ToString(), item.Product.NameEnglish, item.Product.Code, (int)item.QuantityOnHand, item.QuantityOnHand * item.AverageUnitCost, item.AverageUnitCost));
                totalCount = await stockValuationQuery.CountAsync(token); rows = await stockValuationQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "low-stock":
                var lowStockQuery = _dbContext.BranchStockBalances.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId && item.Product.BranchSettings.Any(setting => setting.BranchId == branch.BranchId && setting.DeletedAtUtc == null && item.QuantityOnHand <= setting.ReorderLevel)).OrderBy(item => item.QuantityOnHand).ThenBy(item => item.ProductId)
                    .Select(item => new TabularReportRowResult(item.ProductId.ToString(), item.Product.NameEnglish, item.Product.Code, (int)item.QuantityOnHand, item.AverageUnitCost, 0));
                totalCount = await lowStockQuery.CountAsync(token); rows = await lowStockQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "stock-movement":
                var stockMovementQuery = _dbContext.StockMovements.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.StockTransaction.LocalBusinessDate >= from && item.StockTransaction.LocalBusinessDate <= to).OrderByDescending(item => item.OccurredAtUtc).ThenBy(item => item.Id)
                    .Select(item => new TabularReportRowResult(item.Id.ToString(), item.Product.NameEnglish, item.StockTransaction.TransactionType, 1, item.QuantityDelta, item.QuantityAfter));
                totalCount = await stockMovementQuery.CountAsync(token); rows = await stockMovementQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "purchase-register":
                {
                    var purchaseRegisterQuery = _dbContext.PurchaseOrders
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalOrderDate >= from &&
                            item.LocalOrderDate <= to);

                    totalCount = await purchaseRegisterQuery.CountAsync(token);

                    rows = await purchaseRegisterQuery
                        .OrderByDescending(item => item.LocalOrderDate)
                        .ThenBy(item => item.PurchaseOrderNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.PurchaseOrderNumber ?? item.Id.ToString(),
                            item.SupplierNameEnglishSnapshot,
                            item.LocalOrderDate.ToString("dd-MM-yyyy") +
                                " · " + item.Status,
                            item.Lines.Count,
                            item.TotalAmount,
                            item.TaxAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-purchase":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchPurchaseQuery = _dbContext.GoodsReceipts
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == GoodsReceiptStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalReceiptDate >= from &&
                            item.LocalReceiptDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Branch.Code,
                            item.Branch.Name
                        });

                    totalCount = await branchPurchaseQuery.CountAsync(token);

                    rows = await branchPurchaseQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.TotalAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.BranchId.ToString(),
                            group.Key.Code + " - " + group.Key.Name,
                            "Posted purchase receipts",
                            group.Count(),
                            group.Sum(item => item.TotalAmount),
                            group.Sum(item => item.TaxAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-wise-purchase":
                {
                    var productPurchaseQuery = _dbContext.GoodsReceiptLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.GoodsReceipt.BranchId == branch.BranchId &&
                            item.GoodsReceipt.Status == GoodsReceiptStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.GoodsReceipt.CreatedAtUtc <= asOfUtc &&
                            item.GoodsReceipt.LocalReceiptDate >= from &&
                            item.GoodsReceipt.LocalReceiptDate <= to)
                        .GroupBy(item => new
                        {
                            item.ProductId,
                            item.ProductCodeSnapshot,
                            item.ProductNameEnglishSnapshot
                        });

                    totalCount = await productPurchaseQuery.CountAsync(token);

                    rows = await productPurchaseQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.TotalAmount))
                        .ThenBy(group => group.Key.ProductNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ProductCodeSnapshot,
                            group.Key.ProductNameEnglishSnapshot,
                            "Posted purchase receipt lines",
                            (int)group.Sum(item => item.AcceptedQuantity),
                            group.Sum(item => item.TotalAmount),
                            group.Sum(item => item.TaxAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "purchase-cost-report":
                {
                    var purchaseCostQuery = _dbContext.GoodsReceiptLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.GoodsReceipt.BranchId == branch.BranchId &&
                            item.GoodsReceipt.Status == GoodsReceiptStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.GoodsReceipt.CreatedAtUtc <= asOfUtc &&
                            item.GoodsReceipt.LocalReceiptDate >= from &&
                            item.GoodsReceipt.LocalReceiptDate <= to)
                        .GroupBy(item => new
                        {
                            item.ProductCodeSnapshot,
                            item.ProductNameEnglishSnapshot
                        });

                    totalCount = await purchaseCostQuery.CountAsync(token);

                    var purchaseCostPage = await purchaseCostQuery
                        .Select(group => new
                        {
                            group.Key.ProductCodeSnapshot,
                            group.Key.ProductNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.AcceptedQuantity),
                            CostAmount = group.Sum(item =>
                                item.AcceptedQuantity *
                                item.UnitCostSnapshot)
                        })
                        .OrderByDescending(item => item.CostAmount)
                        .ThenBy(item => item.ProductNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = purchaseCostPage
                        .Select(item =>
                        {
                            var averageCost = item.Quantity == 0m
                                ? 0m
                                : item.CostAmount / item.Quantity;

                            return new TabularReportRowResult(
                                item.ProductCodeSnapshot,
                                item.ProductNameEnglishSnapshot,
                                "Weighted purchase cost",
                                (int)item.Quantity,
                                item.CostAmount,
                                averageCost);
                        })
                        .ToArray();

                    break;
                }

            case "purchase-tax-report":
                {
                    var purchaseTaxQuery = _dbContext.GoodsReceipts
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == GoodsReceiptStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalReceiptDate >= from &&
                            item.LocalReceiptDate <= to);

                    totalCount = await purchaseTaxQuery.CountAsync(token);

                    rows = await purchaseTaxQuery
                        .OrderByDescending(item => item.LocalReceiptDate)
                        .ThenBy(item => item.ReceiptNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ReceiptNumber ?? item.Id.ToString(),
                            item.Supplier.NameEnglish,
                            item.LocalReceiptDate.ToString("dd-MM-yyyy"),
                            item.Lines.Count,
                            item.TaxAmount,
                            item.SubtotalAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "purchase-performance":
                var purchaseQuery = _dbContext.PurchaseOrders.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.LocalOrderDate >= from && item.LocalOrderDate <= to)
                    .GroupBy(item => new { item.SupplierCodeSnapshot, item.SupplierNameEnglishSnapshot });
                totalCount = await purchaseQuery.CountAsync(token); rows = await purchaseQuery.OrderByDescending(group => group.Sum(item => item.TotalAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.SupplierCodeSnapshot, group.Key.SupplierNameEnglishSnapshot, "Purchase orders", group.Count(), group.Sum(item => item.TotalAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;

            case "cash-collection":
            case "knet-collection":
            case "card-collection":
            case "online-payment-collection":
            case "wamd-payment-collection":
                {
                    var methodCodes = GetCollectionMethodCodes(reportKey);

                    var paymentQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            methodCodes.Contains(item.MethodCodeSnapshot) &&
                            item.Direction == InvoicePaymentDirections.Payment &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await paymentQuery.CountAsync(token);

                    rows = await paymentQuery
                        .OrderByDescending(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Invoice.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · Invoice " +
                                (item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString()),
                            1,
                            item.Amount,
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "cashier-wise-collection":
                {
                    var cashierQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Direction == InvoicePaymentDirections.Payment &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item =>
                            item.Invoice.CashierNameSnapshot ??
                            "Unknown Cashier");

                    totalCount = await cashierQuery.CountAsync(token);

                    rows = await cashierQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.Amount))
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key,
                            group.Key,
                            "Succeeded collections",
                            group.Count(),
                            group.Sum(item => item.Amount),
                            group.Select(item => item.InvoiceId)
                                .Distinct()
                                .Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "staff-wise-collection":
                {
                    var payments = await _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.Direction,
                            item.Amount,
                            InvoiceTotal = item.Invoice.GrandTotalAmount
                        })
                        .ToArrayAsync(token);

                    var invoiceIds = payments
                        .Select(item => item.InvoiceId)
                        .Distinct()
                        .ToArray();

                    var staffShares = await _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            invoiceIds.Contains(item.InvoiceId) &&
                            item.IsPrimary &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.CreatedAtUtc <= asOfUtc)
                        .GroupBy(item => new
                        {
                            item.InvoiceId,
                            item.EmployeeId,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        })
                        .Select(group => new
                        {
                            group.Key.InvoiceId,
                            group.Key.EmployeeId,
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            ServiceValue = group.Sum(item =>
                                item.InvoiceLine.LineTotalAmount)
                        })
                        .ToArrayAsync(token);

                    var allocations =
                        from payment in payments
                        join staff in staffShares
                            on payment.InvoiceId equals staff.InvoiceId
                        where payment.InvoiceTotal > 0m &&
                              staff.ServiceValue > 0m
                        let share =
                            staff.ServiceValue /
                            payment.InvoiceTotal
                        let allocated =
                            payment.Amount * share
                        select new
                        {
                            staff.EmployeeId,
                            staff.EmployeeCodeSnapshot,
                            staff.EmployeeNameEnglishSnapshot,
                            payment.Id,
                            payment.Direction,
                            Allocated = allocated
                        };

                    var staffRows = allocations
                        .GroupBy(item => new
                        {
                            item.EmployeeId,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        })
                        .Select(group => new
                        {
                            group.Key.EmployeeId,
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            PaymentCount = group
                                .Select(item => item.Id)
                                .Distinct()
                                .Count(),
                            Refunds = group
                                .Where(item =>
                                    item.Direction ==
                                    InvoicePaymentDirections.Refund)
                                .Sum(item => item.Allocated),
                            NetCollection = group.Sum(item =>
                                item.Direction ==
                                InvoicePaymentDirections.Refund
                                    ? -item.Allocated
                                    : item.Allocated)
                        })
                        .OrderByDescending(item => item.NetCollection)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ToArray();

                    totalCount = staffRows.Length;

                    rows = staffRows
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot,
                            "Allocated by primary service share",
                            item.PaymentCount,
                            item.NetCollection,
                            item.Refunds))
                        .ToArray();

                    break;
                }

            case "cash-short-excess-report":
                {
                    var varianceQuery = _dbContext.CashRegisterSessions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.BusinessDate >= from &&
                            item.BusinessDate <= to &&
                            item.Status == CashRegisterStatuses.Closed);

                    totalCount = await varianceQuery.CountAsync(token);

                    var variancePage = await varianceQuery
                        .OrderByDescending(item => item.BusinessDate)
                        .ThenByDescending(item => item.ClosedAtUtc)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.BusinessDate,
                            item.CashierUserId,
                            item.ExpectedCashAmount,
                            item.DeclaredCashAmount,
                            item.VarianceAmount
                        })
                        .ToArrayAsync(token);

                    var cashierIds = variancePage
                        .Select(item => item.CashierUserId)
                        .Distinct()
                        .ToArray();

                    var cashierNames = await _dbContext.AppUsers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            cashierIds.Contains(item.Id))
                        .ToDictionaryAsync(
                            item => item.Id,
                            item => item.FullName,
                            token);

                    rows = variancePage
                        .Select(item =>
                        {
                            var expected = item.ExpectedCashAmount ?? 0m;
                            var declared = item.DeclaredCashAmount ?? 0m;
                            var variance = item.VarianceAmount ?? declared - expected;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                cashierNames.TryGetValue(item.CashierUserId, out var cashier)
                                    ? cashier
                                    : $"User {item.CashierUserId}",
                                item.BusinessDate.ToString("dd-MM-yyyy") +
                                    $" · Expected {expected:0.###} · Declared {declared:0.###}",
                                1,
                                variance,
                                Math.Abs(variance));
                        })
                        .ToArray();

                    break;
                }

            case "refund-report":
                {
                    var refundQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Direction == InvoicePaymentDirections.Refund &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await refundQuery.CountAsync(token);

                    rows = await refundQuery
                        .OrderByDescending(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.PaymentNumber,
                            item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString(),
                            item.Invoice.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · " + item.MethodNameSnapshot +
                                " · " + (item.Reason ?? "Refund"),
                            1,
                            item.Amount,
                            item.SalesReturnId ?? 0))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-collection-report":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var collectionQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Invoice.Branch.Code,
                            item.Invoice.Branch.Name
                        });

                    totalCount = await collectionQuery.CountAsync(token);

                    var collectionPage = await collectionQuery
                        .Select(group => new
                        {
                            group.Key.BranchId,
                            BranchCode = group.Key.Code,
                            BranchName = group.Key.Name,
                            TransactionCount = group.Count(),
                            Refunds = group
                                .Where(item =>
                                    item.Direction == InvoicePaymentDirections.Refund)
                                .Sum(item => (decimal?)item.Amount) ?? 0m,
                            Net = group.Sum(item =>
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount)
                        })
                        .OrderByDescending(item => item.Net)
                        .ThenBy(item => item.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = collectionPage
                        .Select(item => new TabularReportRowResult(
                            item.BranchId.ToString(),
                            $"{item.BranchCode} - {item.BranchName}",
                            "Succeeded collections and refunds",
                            item.TransactionCount,
                            item.Net,
                            item.Refunds))
                        .ToArray();

                    break;
                }

            case "branch-service-performance":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchServiceQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.Invoice.BranchId) &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.Invoice.BranchId,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await branchServiceQuery.CountAsync(token);

                    rows = await branchServiceQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.LineTotalAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.ItemCodeSnapshot}",
                            group.Key.ItemNameEnglishSnapshot,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item => item.LineTotalAmount),
                            group.Sum(item => item.TaxAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-product-sales":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchProductQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.Invoice.BranchId) &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.Invoice.BranchId,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await branchProductQuery.CountAsync(token);

                    rows = await branchProductQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.LineTotalAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.ItemCodeSnapshot}",
                            group.Key.ItemNameEnglishSnapshot,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item => item.LineTotalAmount),
                            group.Sum(item =>
                                item.ProductTotalCostSnapshot ?? 0m)))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-customer-count":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchCustomerQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Branch.Code,
                            item.Branch.Name
                        });

                    totalCount = await branchCustomerQuery.CountAsync(token);

                    var customerPage = await branchCustomerQuery
                        .Select(group => new
                        {
                            group.Key.BranchId,
                            BranchCode = group.Key.Code,
                            BranchName = group.Key.Name,
                            RegisteredCustomers = group
                                .Where(item => item.CustomerId != null)
                                .Select(item => item.CustomerId)
                                .Distinct()
                                .Count(),
                            GuestCustomers = group
                                .Where(item => item.CustomerId == null)
                                .Select(item =>
                                    item.GuestMobileNormalized ??
                                    item.GuestName ??
                                    item.InvoiceNumber ??
                                    "Guest")
                                .Distinct()
                                .Count(),
                            InvoiceCount = group.Count(),
                            NetSales = group.Sum(item =>
                                item.GrandTotalAmount -
                                item.RefundedAmount)
                        })
                        .OrderByDescending(item =>
                            item.RegisteredCustomers +
                            item.GuestCustomers)
                        .ThenBy(item => item.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = customerPage
                        .Select(item => new TabularReportRowResult(
                            item.BranchId.ToString(),
                            $"{item.BranchCode} - {item.BranchName}",
                            $"Registered {item.RegisteredCustomers} · Guests {item.GuestCustomers}",
                            item.RegisteredCustomers + item.GuestCustomers,
                            item.NetSales,
                            item.InvoiceCount))
                        .ToArray();

                    break;
                }

            case "branch-staff-performance":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var staffQuery = _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.InvoiceLine.Invoice.BranchId) &&
                            item.IsPrimary &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.InvoiceLine.Invoice.BranchId,
                            BranchCode = item.InvoiceLine.Invoice.Branch.Code,
                            BranchName = item.InvoiceLine.Invoice.Branch.Name,
                            item.EmployeeId,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        });

                    totalCount = await staffQuery.CountAsync(token);

                    rows = await staffQuery
                        .OrderByDescending(group =>
                            group.Sum(item =>
                                item.InvoiceLine.LineTotalAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .ThenBy(group => group.Key.EmployeeNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.EmployeeId}",
                            group.Key.EmployeeNameEnglishSnapshot,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            group.Count(),
                            group.Sum(item =>
                                item.InvoiceLine.LineTotalAmount),
                            group.Sum(item =>
                                item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-inventory":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var inventoryQuery = _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId));

                    totalCount = await inventoryQuery.CountAsync(token);

                    rows = await inventoryQuery
                        .OrderBy(item => item.BranchId)
                        .ThenBy(item => item.Product.NameEnglish)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            $"{item.BranchId}:{item.ProductId}",
                            item.Product.NameEnglish,
                            item.Branch.Code + " - " + item.Branch.Name +
                                " · " + item.Product.Code,
                            (int)item.QuantityOnHand,
                            item.QuantityOnHand * item.AverageUnitCost,
                            item.QuantityReserved))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-stock-movement":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var movementQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to);

                    totalCount = await movementQuery.CountAsync(token);

                    rows = await movementQuery
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Product.NameEnglish,
                            item.Branch.Code + " - " + item.Branch.Name +
                                " · " + item.StockTransaction.TransactionType,
                            1,
                            item.QuantityDelta,
                            item.QuantityAfter))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-stock-valuation":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var valuationQuery = _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId))
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Branch.Code,
                            item.Branch.Name
                        });

                    totalCount = await valuationQuery.CountAsync(token);

                    var valuationPage = await valuationQuery
                        .Select(group => new
                        {
                            group.Key.BranchId,
                            BranchCode = group.Key.Code,
                            BranchName = group.Key.Name,
                            ProductCount = group.Count(),
                            Quantity = group.Sum(item =>
                                item.QuantityOnHand),
                            Value = group.Sum(item =>
                                item.QuantityOnHand *
                                item.AverageUnitCost)
                        })
                        .OrderByDescending(item => item.Value)
                        .ThenBy(item => item.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = valuationPage
                        .Select(item => new TabularReportRowResult(
                            item.BranchId.ToString(),
                            $"{item.BranchCode} - {item.BranchName}",
                            $"Products {item.ProductCount}",
                            item.ProductCount,
                            item.Value,
                            item.Quantity))
                        .ToArray();

                    break;
                }

            case "branch-wise-discount":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var discountQuery = _dbContext.InvoiceAdjustments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.Invoice.BranchId) &&
                            item.CalculatedAmount > 0m &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.Invoice.BranchId,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.AdjustmentType
                        });

                    totalCount = await discountQuery.CountAsync(token);

                    rows = await discountQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.CalculatedAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.AdjustmentType}",
                            group.Key.AdjustmentType,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            group.Count(),
                            group.Sum(item => item.CalculatedAmount),
                            group.Select(item => item.InvoiceId)
                                .Distinct()
                                .Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-payment-method":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var paymentQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.MethodCodeSnapshot,
                            item.MethodNameSnapshot
                        });

                    totalCount = await paymentQuery.CountAsync(token);

                    rows = await paymentQuery
                        .OrderByDescending(group =>
                            group.Sum(item =>
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount))
                        .ThenBy(group => group.Key.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.MethodCodeSnapshot}",
                            group.Key.MethodNameSnapshot,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            group.Count(),
                            group.Sum(item =>
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount),
                            group
                                .Where(item =>
                                    item.Direction == InvoicePaymentDirections.Refund)
                                .Sum(item => (decimal?)item.Amount) ?? 0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "receivable-report":
                {
                    var receivableQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.BalanceDueAmount > 0m &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to);

                    totalCount = await receivableQuery.CountAsync(token);

                    var receivablePage = await receivableQuery
                        .OrderByDescending(item => item.BalanceDueAmount)
                        .ThenBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.CustomerMobileSnapshot,
                            item.GuestName,
                            item.GuestMobileNormalized,
                            item.GrandTotalAmount,
                            item.BalanceDueAmount
                        })
                        .ToArrayAsync(token);

                    rows = receivablePage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot ??
                                item.GuestName ??
                                "Walk-in Customer";

                            var mobile =
                                item.CustomerMobileSnapshot ??
                                item.GuestMobileNormalized ??
                                string.Empty;

                            var customerText = string.IsNullOrWhiteSpace(mobile)
                                ? customerName
                                : $"{customerName} · {mobile}";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · {customerText}",
                                1,
                                item.BalanceDueAmount,
                                item.GrandTotalAmount);
                        })
                        .ToArray();

                    break;
                }

            case "customer-outstanding":
                {
                    var customerOutstandingQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.BalanceDueAmount > 0m &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.CustomerId,
                            Name =
                                item.CustomerNameSnapshot ??
                                item.GuestName ??
                                "Walk-in Customer",
                            Mobile =
                                item.CustomerMobileSnapshot ??
                                item.GuestMobileNormalized ??
                                string.Empty
                        });

                    totalCount = await customerOutstandingQuery.CountAsync(token);

                    var customerOutstandingPage = await customerOutstandingQuery
                        .Select(group => new
                        {
                            group.Key.CustomerId,
                            group.Key.Name,
                            group.Key.Mobile,
                            InvoiceCount = group.Count(),
                            Outstanding = group.Sum(item => item.BalanceDueAmount),
                            Invoiced = group.Sum(item => item.GrandTotalAmount)
                        })
                        .OrderByDescending(item => item.Outstanding)
                        .ThenBy(item => item.Name)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = customerOutstandingPage
                        .Select(item => new TabularReportRowResult(
                            item.CustomerId?.ToString() ?? $"{item.Name}:{item.Mobile}",
                            item.Name,
                            string.IsNullOrWhiteSpace(item.Mobile)
                                ? "No mobile"
                                : item.Mobile,
                            item.InvoiceCount,
                            item.Outstanding,
                            item.Invoiced))
                        .ToArray();

                    break;
                }

            case "refund-return-report":
                {
                    var returnQuery = _dbContext.SalesReturns
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == SalesReturnStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)));

                    totalCount = await returnQuery.CountAsync(token);

                    rows = await returnQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.ReturnNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ReturnNumber,
                            item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString(),
                            item.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · " + item.Reason,
                            item.Lines.Count,
                            item.ReturnTotalAmount,
                            item.TaxAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "cancelled-invoice-report":
                {
                    // The invoice domain keeps commercial states as DRAFT / POSTED / VOIDED.
                    // A cancelled posted invoice is therefore represented by a VOIDED invoice;
                    // keep this report separate so its title, filters and detail view remain explicit.
                    var cancelledQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Voided &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    totalCount = await cancelledQuery.CountAsync(token);

                    var cancelledPage = await cancelledQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.GuestName,
                            item.VoidReason,
                            item.GrandTotalAmount,
                            item.RefundedAmount,
                            BranchCode = item.Branch.Code,
                            BranchName = item.Branch.Name
                        })
                        .ToArrayAsync(token);

                    var cancelledEmployees =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            cancelledPage.Select(item => item.Id).ToArray(),
                            token);

                    rows = cancelledPage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot ??
                                item.GuestName ??
                                "Walk-in Customer";

                            var employeeText =
                                cancelledEmployees.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.BranchCode} - {item.BranchName} · " +
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · {customerName}" +
                                employeeText +
                                $" · {item.VoidReason ?? "Cancelled"}",
                                1,
                                item.GrandTotalAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }

            case "void-invoice-report":
                {
                    var voidQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Voided &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    totalCount = await voidQuery.CountAsync(token);

                    var voidPage = await voidQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.GuestName,
                            item.VoidReason,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            voidPage.Select(item => item.Id).ToArray(),
                            token);

                    rows = voidPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : " · Employee: Not assigned";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · " +
                                $"{item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer"}" +
                                employeeText +
                                $" · {item.VoidReason ?? "No reason recorded"}",
                                1,
                                item.GrandTotalAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }


            case "net-sales-vs-gross-sales":
                {
                    var netGrossQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)))
                        .GroupBy(item => item.LocalBusinessDate);

                    totalCount = await netGrossQuery.CountAsync(token);

                    var netGrossPage = await netGrossQuery
                        .Select(group => new
                        {
                            Date = group.Key,
                            InvoiceCount = group.Count(),
                            GrossSales = group.Sum(item => item.GrossAmount),
                            NetSales = group.Sum(item =>
                                item.GrandTotalAmount -
                                item.RefundedAmount)
                        })
                        .OrderBy(item => item.Date)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = netGrossPage
                        .Select(item => new TabularReportRowResult(
                            item.Date.ToString("dd-MM-yyyy"),
                            item.Date.ToString("dd-MM-yyyy"),
                            "Gross vs net sales",
                            item.InvoiceCount,
                            item.GrossSales,
                            item.NetSales))
                        .ToArray();

                    break;
                }

            case "daily-sales":
                {
                    var dailyInvoiceQuery =
                        _dbContext.SalonInvoices
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.CreatedAtUtc <= asOfUtc &&
                                item.BranchId == branch.BranchId &&
                                item.Status == InvoiceStatuses.Posted &&
                                item.LocalBusinessDate == from).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    var dailyTotal = await dailyInvoiceQuery
                        .GroupBy(_ => 1)
                        .Select(group => new
                        {
                            InvoiceCount = group.Count(),

                            NetSales = group.Sum(item =>
                                item.GrandTotalAmount -
                                item.RefundedAmount),

                            Refunds = group.Sum(item =>
                                item.RefundedAmount)
                        })
                        .SingleOrDefaultAsync(token);

                    if (dailyTotal is null)
                    {
                        totalCount = 0;
                        rows = [];
                    }
                    else
                    {
                        totalCount = 1;

                        rows =
                        [
                            new TabularReportRowResult(
                from.ToString("dd-MM-yyyy"),
                from.ToString("dd-MM-yyyy"),
                "Daily sales",
                dailyTotal.InvoiceCount,
                dailyTotal.NetSales,
                dailyTotal.Refunds)
                        ];
                    }

                    break;
                }

            case "invoice-wise-sales":
                {
                    var invoiceQuery =
                        _dbContext.SalonInvoices
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.CreatedAtUtc <= asOfUtc &&
                                item.BranchId == branch.BranchId &&
                                item.Status == InvoiceStatuses.Posted &&
                                item.LocalBusinessDate >= from &&
                                item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    if (filters.InvoiceId is long invoiceId)
                    {
                        invoiceQuery = invoiceQuery.Where(item => item.Id == invoiceId);
                    }

                    totalCount =
                        await invoiceQuery.CountAsync(token);

                    var invoicePage = await invoiceQuery
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.CustomerMobileSnapshot,
                            item.GuestName,
                            item.GuestMobileNormalized,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            invoicePage.Select(item => item.Id).ToArray(),
                            token);

                    rows = invoicePage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot
                                ?? item.GuestName
                                ?? "Walk-in Customer";

                            var customerMobile =
                                item.CustomerMobileSnapshot
                                ?? item.GuestMobileNormalized
                                ?? string.Empty;

                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : " · Employee: Not assigned";

                            var detail =
                                string.IsNullOrWhiteSpace(customerMobile)
                                    ? $"{item.LocalBusinessDate:dd-MM-yyyy} · {customerName}{employeeText}"
                                    : $"{item.LocalBusinessDate:dd-MM-yyyy} · {customerName} · {customerMobile}{employeeText}";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber
                                    ?? item.Id.ToString(),
                                detail,
                                1,
                                item.GrandTotalAmount -
                                    item.RefundedAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }


            case "customer-wise-sales":
                {
                    var customerGroups =
                        _dbContext.SalonInvoices
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.CreatedAtUtc <= asOfUtc &&
                                item.BranchId == branch.BranchId &&
                                item.Status == InvoiceStatuses.Posted &&
                                item.LocalBusinessDate >= from &&
                                item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)))
                            .GroupBy(item => new
                            {
                                item.CustomerId,

                                Name =
                                    item.CustomerNameSnapshot
                                    ?? item.GuestName
                                    ?? "Walk-in Customer",

                                Mobile =
                                    item.CustomerMobileSnapshot
                                    ?? item.GuestMobileNormalized
                                    ?? ""
                            });

                    totalCount =
                        await customerGroups.CountAsync(token);

                    var customerPage = await customerGroups
                        .Select(group => new
                        {
                            group.Key.CustomerId,
                            group.Key.Name,
                            group.Key.Mobile,

                            InvoiceCount =
                                group.Count(),

                            NetSales =
                                group.Sum(item =>
                                    item.GrandTotalAmount -
                                    item.RefundedAmount),

                            Refunds =
                                group.Sum(item =>
                                    item.RefundedAmount)
                        })
                        .OrderByDescending(item =>
                            item.NetSales)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = customerPage
                        .Select(item =>
                            new TabularReportRowResult(
                                item.CustomerId?.ToString()
                                    ?? $"{item.Name}:{item.Mobile}",

                                item.Name,

                                string.IsNullOrWhiteSpace(
                                    item.Mobile)
                                    ? "Walk-in / no mobile"
                                    : item.Mobile,

                                item.InvoiceCount,
                                item.NetSales,
                                item.Refunds))
                        .ToArray();

                    break;
                }

            case "sales-summary":
                var dailyGroups = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoiceStatuses.Posted && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id))).GroupBy(item => item.LocalBusinessDate);
                totalCount = await dailyGroups.CountAsync(token);
                var dailyPage = await dailyGroups.Select(group => new { Date = group.Key, Count = group.Count(), Net = group.Sum(item => item.GrandTotalAmount - item.RefundedAmount), Refunds = group.Sum(item => item.RefundedAmount) }).OrderBy(item => item.Date).Skip(skip).Take(pageSize).ToArrayAsync(token);
                rows = dailyPage.Select(item => new TabularReportRowResult(item.Date.ToString("dd-MM-yyyy"), item.Date.ToString("dd-MM-yyyy"), "Daily sales", item.Count, item.Net, item.Refunds)).ToArray(); break;
            case "tax-summary":
                var taxPageGroups = _dbContext.InvoiceLineTaxComponents.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.BranchId == branch.BranchId && item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.Invoice.LocalBusinessDate >= from && item.InvoiceLine.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceLine.InvoiceId)) && (!serviceFilterId.HasValue || item.InvoiceLine.ServiceId == serviceFilterId.Value) && (!productFilterId.HasValue || item.InvoiceLine.ProductId == productFilterId.Value))
                    .GroupBy(item => new { item.ComponentCodeSnapshot, item.ComponentNameEnglishSnapshot, item.TaxRatePercentage });
                totalCount = await taxPageGroups.CountAsync(token);
                rows = await taxPageGroups.OrderBy(group => group.Key.ComponentCodeSnapshot).ThenBy(group => group.Key.TaxRatePercentage).Skip(skip).Take(pageSize)
                    .Select(group => new TabularReportRowResult(group.Key.ComponentCodeSnapshot, group.Key.ComponentNameEnglishSnapshot, group.Key.ComponentCodeSnapshot, group.Count(), group.Sum(item => item.TaxAmount), group.Sum(item => item.TaxableAmount))).ToArrayAsync(token); break;
            case "discount-performance":
                var discountPageQuery = _dbContext.InvoiceAdjustments.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to && item.CalculatedAmount > 0).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)))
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
                rows = refundPage.Select(item => new TabularReportRowResult(item.Date.ToString("dd-MM-yyyy"), item.Date.ToString("dd-MM-yyyy"), "Refunds", item.Count, item.Amount, item.Invoices)).ToArray(); break;
            case "sales-performance":
                var salesPageQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.LineType, item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await salesPageQuery.CountAsync(token); rows = await salesPageQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.LineType + ":" + group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, group.Key.LineType, (int)group.Sum(item => item.Quantity), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.LineAdjustmentAmount + item.AllocatedInvoiceAdjustmentAmount))).ToArrayAsync(token); break;
            //case "branch-performance":
            //    var branchRows = (await GetBranchPerformanceAsync(from, to, token)).Rows;
            //    totalCount = branchRows.Count; rows = branchRows.Skip(skip).Take(pageSize).Select(item => new TabularReportRowResult(item.BranchId.ToString(), item.BranchName, item.BranchCode + " / " + item.CurrencyCode, item.InvoiceCount, item.NetSales, item.Refunds)).ToArray(); break;
            case "branch-performance":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToHashSet();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    if (hasActiveSalesFilters)
                    {
                        // Filtered branch totals must use the SAME invoice set
                        // as invoice-level Details and filtered PDF/CSV.
                        var matched = await _dbContext.SalonInvoices
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                reportBranchIds.Contains(item.BranchId) &&
                                item.Status == InvoiceStatuses.Posted &&
                                item.CreatedAtUtc <= asOfUtc &&
                                item.LocalBusinessDate >= from &&
                                item.LocalBusinessDate <= to &&
                                matchingSalesInvoiceIds.Contains(item.Id))
                            .GroupBy(item => new
                            {
                                item.BranchId,
                                item.Branch.Code,
                                item.Branch.Name
                            })
                            .Select(group => new
                            {
                                group.Key.BranchId,
                                group.Key.Code,
                                group.Key.Name,
                                InvoiceCount = group.Count(),
                                Net = group.Sum(item => item.GrandTotalAmount - item.RefundedAmount),
                                Refunds = group.Sum(item => item.RefundedAmount)
                            })
                            .OrderBy(item => item.BranchId)
                            .ToArrayAsync(token);

                        totalCount = matched.Length;
                        rows = matched.Skip(skip).Take(pageSize)
                            .Select(item => new TabularReportRowResult(
                                item.BranchId.ToString(),
                                item.Code + " - " + item.Name,
                                "Filtered branch sales",
                                item.InvoiceCount,
                                item.Net,
                                item.Refunds))
                            .ToArray();
                    }
                    else
                    {
                    var branchRows = (await GetBranchPerformanceCoreAsync(
                            from,
                            to,
                            asOfUtc,
                            token))
                        .Rows
                        .Where(item =>
                            reportBranchIds.Contains(item.BranchId))
                        .ToArray();

                    totalCount = branchRows.Length;

                    rows = branchRows
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item =>
                            new TabularReportRowResult(
                                item.BranchId.ToString(),
                                $"{item.BranchCode} - {item.BranchName}",
                                item.CurrencyCode,
                                item.InvoiceCount,
                                item.NetSales,
                                item.Refunds))
                        .ToArray();
                    }

                    break;
                }
            default: throw new KeyNotFoundException($"Report '{reportKey}' was not found.");
        }
        return new TabularReportResult(
            requestedReportKey,
            "summary",
            resultBranchId,
            from,
            to,
            asOfUtc,
            resultCurrencyCode,
            resultCurrencyDigits,
            page,
            pageSize,
            totalCount,
            rows,
            resultBranchId > 0
                ? $"{branch.Code} - {branch.Name}"
                : "All Branches");
    }

    public async Task<TabularReportResult> GetSalesDetailReportAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        int page,
        int pageSize,
        CancellationToken token = default,
        long? branchFilterId = null,
        ReportFilterSelection? filters = null)
    {
        var requestedReportKey = reportKey;
        reportKey = ReportKeys.Normalize(reportKey);
        filters ??= new ReportFilterSelection();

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

        var branch = await GetReportBranchAsync(branchFilterId, token);
        var skip = (page - 1) * pageSize;
        var hasActiveSalesFilters = filters.InvoiceId.HasValue ||
            filters.ServiceId.HasValue || filters.EmployeeId.HasValue ||
            filters.CustomerId.HasValue || filters.ProductId.HasValue ||
            !string.IsNullOrWhiteSpace(filters.PaymentMethodCode);
        var matchingSalesInvoiceIds = MatchingSalesInvoiceIds(filters);
        var serviceFilterId = filters.ServiceId;
        var employeeFilterId = filters.EmployeeId;
        var productFilterId = filters.ProductId;

        TabularReportRowResult[] rows;
        int totalCount;

        switch (reportKey)
        {
            case "daily-sales":
                {
                    // One row per service line; multiple assigned staff do not
                    // multiply service amounts or invoice line counts.
                    var filteredLines = _dbContext.InvoiceLines.AsNoTracking()
                        .Where(item => item.SalonId == branch.SalonId &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate == from)
                        .Where(item =>
                            (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) &&
                            (!filters.InvoiceId.HasValue || item.InvoiceId == filters.InvoiceId.Value) &&
                            (!serviceFilterId.HasValue || item.ServiceId == serviceFilterId.Value) &&
                            (!productFilterId.HasValue || item.ProductId == productFilterId.Value) &&
                            (!employeeFilterId.HasValue || _dbContext.InvoiceLineEmployees.Any(employee =>
                                employee.InvoiceLineId == item.Id &&
                                employee.EmployeeId == employeeFilterId.Value)));

                    totalCount = await filteredLines.CountAsync(token);
                    var pageLines = await filteredLines
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.DisplayOrder)
                        .ThenBy(item => item.Id)
                        .Skip(skip).Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CustomerNameSnapshot,
                            item.Invoice.GuestName,
                            item.Invoice.CustomerMobileSnapshot,
                            item.Invoice.GuestMobileNormalized,
                            item.ItemNameEnglishSnapshot,
                            item.ItemNameArabicSnapshot,
                            item.ItemCodeSnapshot,
                            item.ChargedUnitPriceSnapshot,
                            item.LineTotalAmount
                        })
                        .ToArrayAsync(token);

                    var employees = await GetAssignedEmployeeNamesByLineAsync(
                        pageLines.Select(item => item.Id).ToArray(), token);

                    rows = pageLines.Select(item =>
                    {
                        var customerName = !string.IsNullOrWhiteSpace(item.CustomerNameSnapshot)
                            ? item.CustomerNameSnapshot
                            : !string.IsNullOrWhiteSpace(item.GuestName)
                                ? item.GuestName : "Walk-in Customer";
                        var customerMobile = item.CustomerMobileSnapshot ??
                            item.GuestMobileNormalized ?? string.Empty;
                        var serviceName = string.IsNullOrWhiteSpace(item.ItemNameEnglishSnapshot)
                            ? item.ItemCodeSnapshot : item.ItemNameEnglishSnapshot;
                        if (!string.IsNullOrWhiteSpace(item.ItemNameArabicSnapshot) &&
                            !string.Equals(serviceName, item.ItemNameArabicSnapshot, StringComparison.Ordinal))
                        {
                            serviceName += Environment.NewLine + item.ItemNameArabicSnapshot;
                        }

                        // Never attribute an unassigned line to a cashier.
                        var employeeNames = employees.TryGetValue(item.Id, out var assigned)
                            ? assigned : "—";

                        return new TabularReportRowResult(
                            item.Id.ToString(),
                            item.InvoiceNumber ?? item.Id.ToString(),
                            $"{item.LocalBusinessDate:dd/MM/yyyy} | {customerName} | {customerMobile} | {serviceName} | {employeeNames}",
                            1,
                            item.LineTotalAmount,
                            item.ChargedUnitPriceSnapshot);
                    }).ToArray();
                    break;
                }

            case "sales-summary":
            case "customer-wise-sales":
            case "net-sales-vs-gross-sales":
                {
                    var invoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    invoices = reportKey == "daily-sales"
                        ? invoices.Where(item => item.LocalBusinessDate == from)
                        : invoices.Where(item => item.LocalBusinessDate >= from && item.LocalBusinessDate <= to);

                    totalCount = await invoices.CountAsync(token);

                    var invoicePage = await invoices
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.CustomerMobileSnapshot,
                            item.GuestName,
                            item.GuestMobileNormalized,
                            item.GrossAmount,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            invoicePage.Select(item => item.Id).ToArray(),
                            token);

                    rows = invoicePage
                        .Select(item =>
                        {
                            var invoiceNumber = item.InvoiceNumber ?? item.Id.ToString();
                            var customerName = item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer";
                            var mobile = item.CustomerMobileSnapshot ?? item.GuestMobileNormalized ?? string.Empty;
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            var label = reportKey == "customer-wise-sales"
                                ? customerName
                                : invoiceNumber;

                            var detail = reportKey switch
                            {
                                "customer-wise-sales" =>
                                    $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {invoiceNumber}" +
                                    (string.IsNullOrWhiteSpace(mobile) ? string.Empty : $" · {mobile}") +
                                    employeeText,
                                "daily-sales" =>
                                    $"{customerName}" +
                                    (string.IsNullOrWhiteSpace(mobile) ? string.Empty : $" · {mobile}") +
                                    employeeText,
                                _ =>
                                    $"{item.LocalBusinessDate:dd-MM-yyyy} · {customerName}" +
                                    (string.IsNullOrWhiteSpace(mobile) ? string.Empty : $" · {mobile}") +
                                    employeeText
                            };

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                label,
                                detail,
                                1,
                                reportKey == "net-sales-vs-gross-sales"
                                    ? item.GrossAmount
                                    : item.GrandTotalAmount - item.RefundedAmount,
                                reportKey == "net-sales-vs-gross-sales"
                                    ? item.GrandTotalAmount - item.RefundedAmount
                                    : item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }

            case "invoice-wise-sales":
                {
                    var invoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    if (filters.InvoiceId is long invoiceId)
                    {
                        invoices = invoices.Where(item => item.Id == invoiceId);
                    }

                    // Details stay invoice-level so the invoice count always
                    // reconciles with the summary. Line items are folded into
                    // the invoice detail text instead of becoming extra rows.
                    totalCount = await invoices.CountAsync(token);

                    var invoicePage = await invoices
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.CustomerMobileSnapshot,
                            item.GuestName,
                            item.GuestMobileNormalized,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var invoiceIds = invoicePage
                        .Select(item => item.Id)
                        .ToArray();

                    var detailLines = await _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            invoiceIds.Contains(item.InvoiceId) &&
                            item.CreatedAtUtc <= asOfUtc)
                        .OrderBy(item => item.InvoiceId)
                        .ThenBy(item => item.DisplayOrder)
                        .ThenBy(item => item.Id)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            item.Quantity
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            detailLines.Select(item => item.Id).ToArray(),
                            token);

                    var detailByInvoice = detailLines
                        .GroupBy(item => item.InvoiceId)
                        .ToDictionary(
                            group => group.Key,
                            group => string.Join(
                                "; ",
                                group.Select(line =>
                                {
                                    var itemName =
                                        string.IsNullOrWhiteSpace(line.ItemNameEnglishSnapshot)
                                            ? line.ItemCodeSnapshot
                                            : line.ItemNameEnglishSnapshot;

                                    var employeeText =
                                        employeeNamesByLine.TryGetValue(
                                            line.Id,
                                            out var employeeNames)
                                            ? $" · Employee: {employeeNames}"
                                            : " · Employee: Not assigned";

                                    return $"{itemName} x {line.Quantity:0.###}{employeeText}";
                                })));

                    rows = invoicePage
                        .Select(item =>
                        {
                            var invoiceNumber =
                                item.InvoiceNumber ?? item.Id.ToString();

                            var customerName =
                                item.CustomerNameSnapshot
                                ?? item.GuestName
                                ?? "Walk-in Customer";

                            var mobile =
                                item.CustomerMobileSnapshot
                                ?? item.GuestMobileNormalized
                                ?? string.Empty;

                            var itemDetails =
                                detailByInvoice.TryGetValue(
                                    item.Id,
                                    out var details)
                                    ? details
                                    : "No invoice lines";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                invoiceNumber,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · {customerName}" +
                                (string.IsNullOrWhiteSpace(mobile)
                                    ? string.Empty
                                    : $" · {mobile}") +
                                $" · Items: {itemDetails}",
                                1,
                                item.GrandTotalAmount - item.RefundedAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }


            case "service-performance":
            case "service-wise-quantity":
            case "service-wise-revenue":
            case "service-wise-discount":
            case "service-wise-tax":
                {
                    var serviceLines = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!serviceFilterId.HasValue || item.ServiceId == serviceFilterId.Value) && (!employeeFilterId.HasValue || _dbContext.InvoiceLineEmployees.Any(emp => emp.InvoiceLineId == item.Id && emp.IsPrimary && emp.EmployeeId == employeeFilterId.Value)));

                    totalCount = await serviceLines.CountAsync(token);

                    var servicePage = await serviceLines
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            item.Quantity,
                            item.LineAdjustmentAmount,
                            item.AllocatedInvoiceAdjustmentAmount,
                            item.TaxableBaseAmount,
                            item.LineTotalAmount,
                            item.TaxAmount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CustomerNameSnapshot,
                            item.Invoice.GuestName
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            servicePage.Select(item => item.Id).ToArray(),
                            token);

                    rows = servicePage
                        .Select(item =>
                        {
                            var customerName = item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer";
                            var employeeName =
                                employeeNamesByLine.TryGetValue(
                                    item.Id,
                                    out var names)
                                    ? names
                                    : "Not assigned";

                            var value = reportKey switch
                            {
                                "service-wise-quantity" => item.Quantity,
                                "service-wise-discount" =>
                                    item.LineAdjustmentAmount +
                                    item.AllocatedInvoiceAdjustmentAmount,
                                "service-wise-tax" => item.TaxAmount,
                                _ => item.LineTotalAmount
                            };

                            var secondaryValue = reportKey switch
                            {
                                "service-wise-quantity" => item.LineTotalAmount,
                                "service-wise-discount" => item.LineTotalAmount,
                                "service-wise-tax" => item.TaxableBaseAmount,
                                _ => item.TaxAmount
                            };

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.ItemNameEnglishSnapshot,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber} · Employee: {employeeName} · {customerName} · Qty {item.Quantity:0.###}",
                                1,
                                value,
                                secondaryValue);
                        })
                        .ToArray();

                    break;
                }

            case "employee-sales":
                {
                    var staffServiceLines = _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsPrimary &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value) && (!serviceFilterId.HasValue || item.InvoiceLine.ServiceId == serviceFilterId.Value));

                    totalCount = await staffServiceLines.CountAsync(token);

                    var staffPage = await staffServiceLines
                        .OrderBy(item => item.InvoiceLine.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ThenBy(item => item.InvoiceLine.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.InvoiceLine.ItemCodeSnapshot,
                            item.InvoiceLine.Quantity,
                            item.InvoiceLine.LineTotalAmount,
                            item.InvoiceLine.TaxAmount,
                            item.InvoiceLine.Invoice.InvoiceNumber,
                            item.InvoiceLine.Invoice.LocalBusinessDate,
                            item.InvoiceLine.Invoice.CustomerNameSnapshot,
                            item.InvoiceLine.Invoice.GuestName
                        })
                        .ToArrayAsync(token);

                    rows = staffPage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot ??
                                item.GuestName ??
                                "Walk-in Customer";
                            var serviceName = string.IsNullOrWhiteSpace(item.ItemNameEnglishSnapshot)
                                ? item.ItemCodeSnapshot
                                : item.ItemNameEnglishSnapshot;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.EmployeeNameEnglishSnapshot,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · {serviceName} · Invoice {item.InvoiceNumber} · {customerName} · Service Qty {item.Quantity:0.###}",
                                1,
                                item.LineTotalAmount,
                                item.TaxAmount);
                        })
                        .ToArray();

                    break;
                }

            case "product-performance":
            case "top-selling-products-report":
            case "slow-moving-products":
                {
                    var productLines = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!productFilterId.HasValue || item.ProductId == productFilterId.Value));

                    totalCount = await productLines.CountAsync(token);

                    if (totalCount > 0)
                    {
                        var productPage = await productLines
                            .OrderBy(item => item.Invoice.LocalBusinessDate)
                            .ThenBy(item => item.Invoice.InvoiceNumber)
                            .ThenBy(item => item.Id)
                            .Skip(skip)
                            .Take(pageSize)
                            .Select(item => new
                            {
                                item.Id,
                                item.ItemCodeSnapshot,
                                item.ItemNameEnglishSnapshot,
                                item.Quantity,
                                item.LineTotalAmount,
                                item.ProductTotalCostSnapshot,
                                item.Invoice.InvoiceNumber,
                                item.Invoice.LocalBusinessDate,
                                item.Invoice.CustomerNameSnapshot,
                                item.Invoice.GuestName
                            })
                            .ToArrayAsync(token);

                        var employeeNamesByLine =
                            await GetPrimaryEmployeeNamesByLineAsync(
                                productPage.Select(item => item.Id).ToArray(),
                                token);

                        rows = productPage
                            .Select(item =>
                            {
                                var customerName =
                                    item.CustomerNameSnapshot ??
                                    item.GuestName ??
                                    "Walk-in Customer";
                                var employeeText =
                                    employeeNamesByLine.TryGetValue(
                                        item.Id,
                                        out var employeeNames)
                                        ? $" · Employee: {employeeNames}"
                                        : string.Empty;

                                return new TabularReportRowResult(
                                    item.Id.ToString(),
                                    item.ItemNameEnglishSnapshot,
                                    $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber} · {item.ItemCodeSnapshot} · {customerName}{employeeText} · Qty {item.Quantity:0.###}",
                                    1,
                                    item.LineTotalAmount,
                                    item.ProductTotalCostSnapshot ?? 0m);
                            })
                            .ToArray();
                    }
                    else if (
                        reportKey == "top-selling-products-report" ||
                        reportKey == "slow-moving-products")
                    {
                        var branchProducts = await _dbContext.BranchProductSettings
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.BranchId == branch.BranchId &&
                                item.IsActive &&
                                item.DeletedAtUtc == null &&
                                item.Product.IsActive &&
                                item.Product.DeletedAtUtc == null)
                            .Select(item => new
                            {
                                item.ProductId,
                                item.Product.Code,
                                item.Product.NameEnglish,
                                item.Product.CostPrice
                            })
                            .OrderBy(item => item.NameEnglish)
                            .ToArrayAsync(token);

                        if (branchProducts.Length == 0)
                        {
                            branchProducts = await _dbContext.Products
                                .AsNoTracking()
                                .Where(item =>
                                    item.SalonId == branch.SalonId &&
                                    item.IsActive &&
                                    item.DeletedAtUtc == null)
                                .Select(item => new
                                {
                                    ProductId = item.Id,
                                    item.Code,
                                    item.NameEnglish,
                                    item.CostPrice
                                })
                                .OrderBy(item => item.NameEnglish)
                                .ToArrayAsync(token);
                        }

                        totalCount = branchProducts.Length;

                        rows = branchProducts
                            .Skip(skip)
                            .Take(pageSize)
                            .Select(item => new TabularReportRowResult(
                                item.ProductId.ToString(),
                                item.NameEnglish,
                                item.Code + " · No sale transaction in selected period",
                                0,
                                0m,
                                item.CostPrice))
                            .ToArray();
                    }
                    else
                    {
                        rows = [];
                    }

                    break;
                }

            case "discount-performance":
                {
                    var discountQuery = _dbContext.InvoiceAdjustments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to &&
                            item.CalculatedAmount > 0m).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)));

                    totalCount = await discountQuery.CountAsync(token);

                    var discountPage = await discountQuery
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceLineId,
                            item.AdjustmentType,
                            item.Scope,
                            item.RequestedValue,
                            item.CalculatedAmount,
                            item.Reason,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate
                        })
                        .ToArrayAsync(token);

                    var discountLineIds = discountPage
                        .Where(item => item.InvoiceLineId.HasValue)
                        .Select(item => item.InvoiceLineId!.Value)
                        .Distinct()
                        .ToArray();

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            discountLineIds,
                            token);

                    rows = discountPage
                        .Select(item =>
                        {
                            var employeeText =
                                item.InvoiceLineId.HasValue &&
                                employeeNamesByLine.TryGetValue(
                                    item.InvoiceLineId.Value,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.AdjustmentType,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber} · {item.Scope}{employeeText}" +
                                (string.IsNullOrWhiteSpace(item.Reason)
                                    ? string.Empty
                                    : $" · {item.Reason}"),
                                1,
                                item.CalculatedAmount,
                                item.RequestedValue);
                        })
                        .ToArray();

                    break;
                }

            case "refund-return-report":
                {
                    var returnLines = _dbContext.SalesReturnLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.SalesReturn.Status == SalesReturnStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.SalesReturn.CreatedAtUtc <= asOfUtc &&
                            item.SalesReturn.LocalBusinessDate >= from &&
                            item.SalesReturn.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.SalesReturn.InvoiceId)));

                    totalCount = await returnLines.CountAsync(token);

                    var returnPage = await returnLines
                        .OrderBy(item => item.SalesReturn.LocalBusinessDate)
                        .ThenBy(item => item.SalesReturn.ReturnNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceLineId,
                            item.ReturnedQuantity,
                            item.ReturnTotalAmount,
                            item.TaxAmount,
                            item.Reason,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.SalesReturn.ReturnNumber,
                            item.SalesReturn.LocalBusinessDate,
                            item.SalesReturn.Invoice.InvoiceNumber
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            returnPage.Select(item => item.InvoiceLineId).Distinct().ToArray(),
                            token);

                    rows = returnPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByLine.TryGetValue(
                                    item.InvoiceLineId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.ReturnNumber,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber} · {item.ItemNameEnglishSnapshot}{employeeText} · Qty {item.ReturnedQuantity:0.###} · {item.Reason}",
                                1,
                                item.ReturnTotalAmount,
                                item.TaxAmount);
                        })
                        .ToArray();

                    break;
                }

            case "cancelled-invoice-report":
                {
                    var cancelledInvoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Voided &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    // Keep cancelled details at invoice level. This prevents
                    // one cancelled invoice with multiple items from inflating
                    // the detail count beyond the summary invoice count.
                    totalCount = await cancelledInvoices.CountAsync(token);

                    var cancelledPage = await cancelledInvoices
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.GuestName,
                            item.VoidReason,
                            item.GrandTotalAmount,
                            item.RefundedAmount,
                            BranchCode = item.Branch.Code,
                            BranchName = item.Branch.Name
                        })
                        .ToArrayAsync(token);

                    var invoiceIds = cancelledPage
                        .Select(item => item.Id)
                        .ToArray();

                    var cancelledLines = await _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            invoiceIds.Contains(item.InvoiceId) &&
                            item.CreatedAtUtc <= asOfUtc)
                        .OrderBy(item => item.InvoiceId)
                        .ThenBy(item => item.DisplayOrder)
                        .ThenBy(item => item.Id)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            item.Quantity
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            cancelledLines.Select(item => item.Id).ToArray(),
                            token);

                    var detailByInvoice = cancelledLines
                        .GroupBy(item => item.InvoiceId)
                        .ToDictionary(
                            group => group.Key,
                            group => string.Join(
                                "; ",
                                group.Select(line =>
                                {
                                    var itemName =
                                        string.IsNullOrWhiteSpace(line.ItemNameEnglishSnapshot)
                                            ? line.ItemCodeSnapshot
                                            : line.ItemNameEnglishSnapshot;

                                    var employeeText =
                                        employeeNamesByLine.TryGetValue(
                                            line.Id,
                                            out var employeeNames)
                                            ? $" · Employee: {employeeNames}"
                                            : " · Employee: Not assigned";

                                    return $"{itemName} x {line.Quantity:0.###}{employeeText}";
                                })));

                    rows = cancelledPage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot
                                ?? item.GuestName
                                ?? "Walk-in Customer";

                            var itemDetails =
                                detailByInvoice.TryGetValue(
                                    item.Id,
                                    out var details)
                                    ? details
                                    : "No invoice lines";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.BranchCode} - {item.BranchName} · " +
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · {customerName} · " +
                                $"Items: {itemDetails} · {item.VoidReason ?? "Cancelled"}",
                                1,
                                item.GrandTotalAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }


            case "void-invoice-report":
                {
                    var voidInvoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Voided &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    totalCount = await voidInvoices.CountAsync(token);

                    var voidPage = await voidInvoices
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.GuestName,
                            item.VoidReason,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            voidPage.Select(item => item.Id).ToArray(),
                            token);

                    rows = voidPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · {item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer"}{employeeText} · {item.VoidReason ?? "No reason recorded"}",
                                1,
                                item.GrandTotalAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }

            case "tax-summary":
                {
                    var taxLines = _dbContext.InvoiceLineTaxComponents
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceLine.InvoiceId)) && (!serviceFilterId.HasValue || item.InvoiceLine.ServiceId == serviceFilterId.Value) && (!productFilterId.HasValue || item.InvoiceLine.ProductId == productFilterId.Value));

                    totalCount = await taxLines.CountAsync(token);

                    var taxPage = await taxLines
                        .OrderBy(item => item.InvoiceLine.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceLine.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceLineId,
                            item.ComponentNameEnglishSnapshot,
                            item.TaxRatePercentage,
                            item.TaxableAmount,
                            item.TaxAmount,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.InvoiceLine.Invoice.InvoiceNumber,
                            item.InvoiceLine.Invoice.LocalBusinessDate
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            taxPage.Select(item => item.InvoiceLineId).Distinct().ToArray(),
                            token);

                    rows = taxPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByLine.TryGetValue(
                                    item.InvoiceLineId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.ComponentNameEnglishSnapshot,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber} · {item.ItemNameEnglishSnapshot}{employeeText} · Tax {item.TaxRatePercentage:0.###}%",
                                1,
                                item.TaxAmount,
                                item.TaxableAmount);
                        })
                        .ToArray();

                    break;
                }

            case "payment-reconciliation":
                {
                    var paymentQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await paymentQuery.CountAsync(token);

                    var paymentPage = await paymentQuery
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Direction,
                            item.Amount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CashierNameSnapshot
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            paymentPage.Select(item => item.InvoiceId).Distinct().ToArray(),
                            token);

                    rows = paymentPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.InvoiceId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;
                            var signedAmount =
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount;

                            return new TabularReportRowResult(
                                item.PaymentNumber,
                                item.MethodNameSnapshot,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber ?? item.InvoiceId.ToString()} · {item.Direction} · Cashier: {item.CashierNameSnapshot ?? "Unknown"}{employeeText}",
                                1,
                                signedAmount,
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? item.Amount
                                    : 0m);
                        })
                        .ToArray();

                    break;
                }

            case "cash-collection":
            case "knet-collection":
            case "card-collection":
            case "online-payment-collection":
            case "wamd-payment-collection":
                {
                    var methodCodes = GetCollectionMethodCodes(reportKey);

                    var paymentQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            methodCodes.Contains(item.MethodCodeSnapshot) &&
                            item.Direction == InvoicePaymentDirections.Payment &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await paymentQuery.CountAsync(token);

                    var paymentPage = await paymentQuery
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Amount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CashierNameSnapshot
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            paymentPage.Select(item => item.InvoiceId).Distinct().ToArray(),
                            token);

                    rows = paymentPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.InvoiceId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.PaymentNumber,
                                item.MethodNameSnapshot,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber ?? item.InvoiceId.ToString()} · Cashier: {item.CashierNameSnapshot ?? "Unknown"}{employeeText}",
                                1,
                                item.Amount,
                                0m);
                        })
                        .ToArray();

                    break;
                }

            case "cashier-wise-collection":
                {
                    var cashierPayments = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Direction == InvoicePaymentDirections.Payment &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await cashierPayments.CountAsync(token);

                    var paymentPage = await cashierPayments
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.CashierNameSnapshot)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Amount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CashierNameSnapshot
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            paymentPage.Select(item => item.InvoiceId).Distinct().ToArray(),
                            token);

                    rows = paymentPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.InvoiceId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;
                            var cashier =
                                item.CashierNameSnapshot ??
                                "Unknown Cashier";

                            return new TabularReportRowResult(
                                item.PaymentNumber,
                                cashier,
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber ?? item.InvoiceId.ToString()} · {item.MethodNameSnapshot}{employeeText}",
                                1,
                                item.Amount,
                                0m);
                        })
                        .ToArray();

                    break;
                }

            case "branch-collection-report":
            case "branch-wise-payment-method":
                {
                    var reportBranches =
                        await GetFilteredAuthorizedReportBranchesAsync(branchFilterId, token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    var branchPayments = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await branchPayments.CountAsync(token);

                    var paymentPage = await branchPayments
                        .OrderBy(item => item.BranchId)
                        .ThenBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Direction,
                            item.Amount,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            paymentPage.Select(item => item.InvoiceId).Distinct().ToArray(),
                            token);

                    rows = paymentPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.InvoiceId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;
                            var signedAmount =
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount;

                            return new TabularReportRowResult(
                                item.PaymentNumber,
                                $"{item.BranchCode} - {item.BranchName}",
                                $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber ?? item.InvoiceId.ToString()} · {item.MethodNameSnapshot} · {item.Direction}{employeeText}",
                                1,
                                signedAmount,
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? item.Amount
                                    : 0m);
                        })
                        .ToArray();

                    break;
                }

            case "staff-wise-collection":
                {
                    var payments = await _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Direction,
                            item.Amount,
                            InvoiceNumber =
                                item.Invoice.InvoiceNumber ??
                                item.InvoiceId.ToString(),
                            item.Invoice.LocalBusinessDate,
                            InvoiceTotal = item.Invoice.GrandTotalAmount
                        })
                        .ToArrayAsync(token);

                    var invoiceIds = payments
                        .Select(item => item.InvoiceId)
                        .Distinct()
                        .ToArray();

                    var staffShares = await _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            invoiceIds.Contains(item.InvoiceId) &&
                            item.IsPrimary &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.CreatedAtUtc <= asOfUtc)
                        .GroupBy(item => new
                        {
                            item.InvoiceId,
                            item.EmployeeId,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        })
                        .Select(group => new
                        {
                            group.Key.InvoiceId,
                            group.Key.EmployeeId,
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            ServiceValue = group.Sum(item =>
                                item.InvoiceLine.LineTotalAmount)
                        })
                        .ToArrayAsync(token);

                    var allocations =
                        (from payment in payments
                         join staff in staffShares
                             on payment.InvoiceId equals staff.InvoiceId
                         where payment.InvoiceTotal > 0m &&
                               staff.ServiceValue > 0m
                         let allocated =
                             payment.Amount *
                             (staff.ServiceValue /
                              payment.InvoiceTotal)
                         select new
                         {
                             payment.Id,
                             payment.PaymentNumber,
                             payment.MethodNameSnapshot,
                             payment.Direction,
                             payment.InvoiceNumber,
                             payment.LocalBusinessDate,
                             staff.EmployeeCodeSnapshot,
                             staff.EmployeeNameEnglishSnapshot,
                             Allocated = allocated
                         })
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ThenBy(item => item.PaymentNumber)
                        .ToArray();

                    totalCount = allocations.Length;

                    rows = allocations
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            $"{item.PaymentNumber}:{item.EmployeeCodeSnapshot}",
                            item.EmployeeNameEnglishSnapshot,
                            $"{item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber} · {item.MethodNameSnapshot} · {item.Direction} · Allocated by primary service share",
                            1,
                            item.Direction == InvoicePaymentDirections.Refund
                                ? -item.Allocated
                                : item.Allocated,
                            item.Direction == InvoicePaymentDirections.Refund
                                ? item.Allocated
                                : 0m))
                        .ToArray();

                    break;
                }

            case "commission-performance":
                {
                    var commissionQuery = _dbContext.EmployeeCommissions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to);

                    totalCount = await commissionQuery.CountAsync(token);

                    rows = await commissionQuery
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.Employee.NameEnglish)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Employee.NameEnglish,
                            item.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · Invoice " +
                                (item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString()) +
                                " · " + item.Status,
                            1,
                            item.CommissionAmount,
                            item.BasisAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "staff-target-vs-achievement":
                {
                    var staffLines = _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsPrimary &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to);

                    totalCount = await staffLines.CountAsync(token);

                    rows = await staffLines
                        .OrderBy(item => item.InvoiceLine.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ThenBy(item => item.InvoiceLine.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.EmployeeNameEnglishSnapshot,
                            item.InvoiceLine.Invoice.LocalBusinessDate.ToString("dd-MM-yyyy") +
                                " · " + item.InvoiceLine.ItemNameEnglishSnapshot +
                                " · Invoice " +
                                (item.InvoiceLine.Invoice.InvoiceNumber ??
                                 item.InvoiceId.ToString()) +
                                " · Target " + item.Employee.Target,
                            1,
                            item.InvoiceLine.LineTotalAmount,
                            item.Employee.Target))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-birthday-report":
                {
                    var customers = await _dbContext.Customers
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

                    var matches = customers
                        .Select(item =>
                        {
                            DateOnly? birthday = null;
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

                                if (candidate >= from &&
                                    candidate <= to)
                                {
                                    birthday = candidate;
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
                                Birthday = birthday
                            };
                        })
                        .Where(item => item.Birthday.HasValue)
                        .OrderBy(item => item.Birthday)
                        .ThenBy(item => item.FullName)
                        .ToArray();

                    totalCount = matches.Length;

                    rows = matches
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Code,
                            item.FullName,
                            $"{item.Birthday!.Value:dd-MM-yyyy} · Mobile {item.MobileNormalized} · DOB {item.DateOfBirth:dd-MM-yyyy}",
                            1,
                            0m,
                            0m))
                        .ToArray();

                    break;
                }

            case "branch-service-performance":
                {
                    var reportBranches =
                        await GetFilteredAuthorizedReportBranchesAsync(branchFilterId, token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    var serviceLines = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.Invoice.BranchId) &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await serviceLines.CountAsync(token);

                    var servicePage = await serviceLines
                        .OrderBy(item => item.Invoice.BranchId)
                        .ThenBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.ItemNameEnglishSnapshot,
                            item.Quantity,
                            item.LineTotalAmount,
                            item.TaxAmount,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            servicePage.Select(item => item.Id).ToArray(),
                            token);

                    rows = servicePage
                        .Select(item =>
                        {
                            var employeeName =
                                employeeNamesByLine.TryGetValue(
                                    item.Id,
                                    out var names)
                                    ? names
                                    : "Not assigned";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.ItemNameEnglishSnapshot,
                                $"{item.BranchCode} - {item.BranchName} · {item.LocalBusinessDate:dd-MM-yyyy} · Invoice {item.InvoiceNumber} · Employee: {employeeName} · Qty {item.Quantity:0.###}",
                                1,
                                item.LineTotalAmount,
                                item.TaxAmount);
                        })
                        .ToArray();

                    break;
                }

            case "branch-performance":
                {
                    var reportBranches =
                        await GetFilteredAuthorizedReportBranchesAsync(
                            branchFilterId,
                            token);
                    var authorizedBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    var invoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            authorizedBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    totalCount = await invoices.CountAsync(token);

                    var invoicePage = await invoices
                        .OrderBy(item => item.BranchId)
                        .ThenBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.BranchId,
                            BranchCode = item.Branch.Code,
                            BranchName = item.Branch.Name,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.GuestName,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            invoicePage.Select(item => item.Id).ToArray(),
                            token);

                    rows = invoicePage
                        .Select(item =>
                        {
                            var customerName = item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer";
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                $"{item.BranchId}:{item.Id}",
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.BranchCode} - {item.BranchName} · {item.LocalBusinessDate:dd-MM-yyyy} · {customerName}{employeeText}",
                                1,
                                item.GrandTotalAmount - item.RefundedAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }

            default:
                throw new KeyNotFoundException($"Detailed sales report '{reportKey}' was not found.");
        }

        return new TabularReportResult(
            requestedReportKey,
            "details",
            ((reportKey == "branch-performance" ||
              reportKey == "branch-collection-report" ||
              reportKey == "branch-wise-payment-method" ||
              reportKey == "branch-service-performance") &&
             branchFilterId is null)
                ? 0
                : branch.BranchId,
            from,
            to,
            asOfUtc,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            page,
            pageSize,
            totalCount,
            rows,
            ((reportKey == "branch-performance" ||
              reportKey == "branch-collection-report" ||
              reportKey == "branch-wise-payment-method" ||
              reportKey == "branch-service-performance") &&
             branchFilterId is null)
                ? "All Branches"
                : $"{branch.Code} - {branch.Name}");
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

    public Task<BranchPerformanceResult> GetBranchPerformanceAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken token = default) =>
        GetBranchPerformanceCoreAsync(from, to, null, token);

    private async Task<BranchPerformanceResult> GetBranchPerformanceCoreAsync(
        DateOnly from,
        DateOnly to,
        DateTime? asOfUtc,
        CancellationToken token)
    {
        ValidateRange(from, to);

        var branches = await GetAuthorizedReportBranchesAsync(token);
        var authorizedIds = branches
            .Select(item => item.BranchId)
            .ToArray();

        var invoiceQuery = _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(invoice =>
                authorizedIds.Contains(invoice.BranchId) &&
                invoice.Status == InvoiceStatuses.Posted &&
                invoice.LocalBusinessDate >= from &&
                invoice.LocalBusinessDate <= to);

        if (asOfUtc.HasValue)
        {
            invoiceQuery = invoiceQuery.Where(invoice =>
                invoice.CreatedAtUtc <= asOfUtc.Value);
        }

        var totals = await invoiceQuery
            .GroupBy(invoice => invoice.BranchId)
            .Select(group => new
            {
                BranchId = group.Key,
                Count = group.Count(),
                Gross = group.Sum(item => item.GrossAmount),
                Discounts = group.Sum(item =>
                    item.LineAdjustmentAmount +
                    item.InvoiceAdjustmentAmount),
                Tax = group.Sum(item => item.TaxAmount),
                Refunds = group.Sum(item => item.RefundedAmount),
                Net = group.Sum(item =>
                    item.GrandTotalAmount -
                    item.RefundedAmount)
            })
            .ToDictionaryAsync(item => item.BranchId, token);

        var rows = branches
            .Where(item => totals.ContainsKey(item.BranchId))
            .Select(item =>
            {
                var total = totals[item.BranchId];

                return new BranchPerformanceRowResult(
                    item.BranchId,
                    item.Code,
                    item.Name,
                    item.CurrencyCode,
                    item.CurrencyDigits,
                    total.Count,
                    total.Gross,
                    total.Discounts,
                    total.Tax,
                    total.Refunds,
                    total.Net);
            })
            .OrderBy(item => item.BranchId)
            .ToArray();

        return new BranchPerformanceResult(from, to, rows);
    }

    public async Task<OperationalReportResult> GetOperationalAsync(DateOnly from, DateOnly to, CancellationToken token = default, long? requestedBranchId = null)
    {
        ValidateRange(from, to);
        if (!_currentUserContext.IsAuthenticated || _currentUserContext.SalonId is not long salonId ||
            _currentUserContext.BranchId is not long branchId)
            throw new UnauthorizedAccessException("An authenticated branch context is required.");

        var reportBranchId = requestedBranchId ?? branchId;
        var branch = ApplyBranchFilter(await GetAuthorizedReportBranchesAsync(token), reportBranchId).Single();

        var invoices = _dbContext.SalonInvoices.AsNoTracking().Where(item =>
            item.SalonId == salonId && item.BranchId == reportBranchId && item.Status == InvoiceStatuses.Posted &&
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
            .Where(item => item.SalonId == salonId && item.BranchId == reportBranchId && item.DeletedAtUtc == null &&
                item.LocalAppointmentDate >= from && item.LocalAppointmentDate <= to)
            .GroupBy(item => item.Status)
            .Select(group => new { Code = group.Key, Count = group.Count() })
            .OrderBy(item => item.Code).ToArrayAsync(token);
        var appointmentStatuses = appointmentStatusRows
            .Select(item => new ReportValueResult(item.Code, 0, item.Count)).ToArray();
        var paymentRows = await _dbContext.InvoicePayments.AsNoTracking()
            .Where(item => item.SalonId == salonId && item.BranchId == reportBranchId && item.Status == InvoicePaymentStatuses.Succeeded &&
                item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => item.MethodNameSnapshot)
            .Select(group => new {
                Code = group.Key,
                Value = group.Sum(item => item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount),
                Count = group.Count()
            })
            .OrderByDescending(item => item.Value).ToArrayAsync(token);
        var payments = paymentRows.Select(item => new ReportValueResult(item.Code, item.Value, item.Count)).ToArray();

        var dailySalesRows = await invoices.GroupBy(item => item.LocalBusinessDate)
            .Select(group => new {
                Date = group.Key,
                Count = group.Count(),
                Gross = group.Sum(item => item.GrossAmount),
                Discounts = group.Sum(item => item.LineAdjustmentAmount + item.InvoiceAdjustmentAmount),
                Tax = group.Sum(item => item.TaxAmount),
                Refunds = group.Sum(item => item.RefundedAmount),
                Net = group.Sum(item => item.GrandTotalAmount - item.RefundedAmount)
            })
            .OrderBy(item => item.Date).ToArrayAsync(token);
        var dailySales = dailySalesRows.Select(item => new ReportPeriodResult(item.Date, item.Count, item.Gross,
            item.Discounts, item.Tax, item.Refunds, item.Net)).ToArray();
        var lines = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == salonId &&
            item.Invoice.BranchId == reportBranchId && item.Invoice.Status == InvoiceStatuses.Posted &&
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
            .Where(item => item.SalonId == salonId && item.IsPrimary && item.InvoiceLine.Invoice.BranchId == reportBranchId &&
                item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                item.InvoiceLine.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => item.EmployeeNameEnglishSnapshot)
            .Select(group => new { Code = group.Key, Value = group.Sum(item => item.InvoiceLine.LineTotalAmount), Count = group.Count() })
            .OrderByDescending(item => item.Value).Take(10).ToArrayAsync(token);
        var topEmployees = topEmployeeRows.Select(item => new ReportValueResult(item.Code, item.Value, item.Count)).ToArray();
        var lowStockCount = await _dbContext.BranchStockBalances.AsNoTracking().CountAsync(balance =>
            balance.SalonId == salonId && balance.BranchId == reportBranchId && balance.Product.IsActive && balance.Product.DeletedAtUtc == null &&
            _dbContext.BranchProductSettings.Any(setting => setting.BranchId == reportBranchId && setting.ProductId == balance.ProductId &&
                setting.ReorderLevel > 0 && balance.QuantityOnHand - balance.QuantityReserved <= setting.ReorderLevel), token);

        return new OperationalReportResult(branch.BranchId, branch.Code, branch.Name, from, to, branch.CurrencyCode,
            branch.CurrencyDigits, totals?.Gross ?? 0, totals?.Discounts ?? 0, totals?.Tax ?? 0,
            totals?.Refunds ?? 0, totals?.Net ?? 0, totals?.Count ?? 0,
            appointmentStatuses.Sum(item => item.Count), appointmentStatuses, payments, dailySales,
            topServices, topProducts, topEmployees, lowStockCount);
    }

    private static void ValidateRange(DateOnly from, DateOnly to)
    {
        if (from > to || to.DayNumber - from.DayNumber > 366)
            throw new ArgumentException("Report date range must be valid and no longer than 367 days.");
    }

    private async Task<Dictionary<string, string>> GetPrimaryEmployeeNamesByServiceAsync(
        ReportBranch branch,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        ReportFilterSelection? salesFilters = null)
    {
        var selectedInvoiceId = salesFilters?.InvoiceId;
        var selectedEmployeeId = salesFilters?.EmployeeId;
        var selectedServiceId = salesFilters?.ServiceId;
        var employeeRows = await _dbContext.InvoiceLineEmployees
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.IsPrimary &&
                item.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                item.InvoiceLine.Invoice.LocalBusinessDate <= to)
            .Where(item =>
                (!selectedInvoiceId.HasValue || item.InvoiceId == selectedInvoiceId.Value) &&
                (!selectedEmployeeId.HasValue || item.EmployeeId == selectedEmployeeId.Value) &&
                (!selectedServiceId.HasValue || item.InvoiceLine.ServiceId == selectedServiceId.Value))
            .Select(item => new
            {
                item.InvoiceLine.ItemCodeSnapshot,
                item.EmployeeNameEnglishSnapshot
            })
            .Distinct()
            .ToArrayAsync(token);

        return employeeRows
            .Where(item => !string.IsNullOrWhiteSpace(item.EmployeeNameEnglishSnapshot))
            .GroupBy(item => item.ItemCodeSnapshot)
            .ToDictionary(
                group => group.Key,
                group => string.Join(
                    ", ",
                    group.Select(item => item.EmployeeNameEnglishSnapshot)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(name => name)));
    }

    private async Task<Dictionary<long, string>> GetPrimaryEmployeeNamesByLineAsync(
        IReadOnlyCollection<long> lineIds,
        CancellationToken token)
    {
        if (lineIds.Count == 0)
        {
            return new Dictionary<long, string>();
        }

        var employeeRows = await _dbContext.InvoiceLineEmployees
            .AsNoTracking()
            .Where(item =>
                lineIds.Contains(item.InvoiceLineId) &&
                item.IsPrimary)
            .Select(item => new
            {
                item.InvoiceLineId,
                item.EmployeeNameEnglishSnapshot
            })
            .ToArrayAsync(token);

        return employeeRows
            .Where(item => !string.IsNullOrWhiteSpace(item.EmployeeNameEnglishSnapshot))
            .GroupBy(item => item.InvoiceLineId)
            .ToDictionary(
                group => group.Key,
                group => string.Join(
                    ", ",
                    group.Select(item => item.EmployeeNameEnglishSnapshot)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(name => name)));
    }


    // Daily Sales uses all actual line assignments, not just the primary.
    private async Task<Dictionary<long, string>> GetAssignedEmployeeNamesByLineAsync(
        IReadOnlyCollection<long> lineIds,
        CancellationToken token)
    {
        if (lineIds.Count == 0)
            return new Dictionary<long, string>();

        var assignments = await _dbContext.InvoiceLineEmployees
            .AsNoTracking()
            .Where(item => lineIds.Contains(item.InvoiceLineId))
            .Select(item => new
            {
                item.InvoiceLineId,
                item.EmployeeId,
                item.IsPrimary,
                item.EmployeeNameEnglishSnapshot,
                item.EmployeeNameArabicSnapshot,
                MasterEnglish = item.Employee.NameEnglish,
                MasterArabic = item.Employee.NameArabic
            })
            .ToArrayAsync(token);

        return assignments
            .GroupBy(item => item.InvoiceLineId)
            .ToDictionary(group => group.Key, group => string.Join(
                Environment.NewLine,
                group.GroupBy(item => item.EmployeeId)
                    .Select(employeeGroup => employeeGroup
                        .OrderByDescending(item => item.IsPrimary).First())
                    .OrderByDescending(item => item.IsPrimary)
                    .ThenBy(item => item.EmployeeId)
                    .Select(item =>
                    {
                        var english = string.IsNullOrWhiteSpace(item.EmployeeNameEnglishSnapshot)
                            ? item.MasterEnglish : item.EmployeeNameEnglishSnapshot;
                        var arabic = string.IsNullOrWhiteSpace(item.EmployeeNameArabicSnapshot)
                            ? item.MasterArabic : item.EmployeeNameArabicSnapshot;
                        return string.IsNullOrWhiteSpace(arabic) ||
                               string.Equals(english, arabic, StringComparison.Ordinal)
                            ? english
                            : english + " / " + arabic;
                    })
                    .Where(name => !string.IsNullOrWhiteSpace(name))));
    }

    // Only read/report filtering; original invoices, services and payments are never modified.
    private IQueryable<long> MatchingSalesInvoiceIds(ReportFilterSelection filters)
    {
        var invoices = _dbContext.SalonInvoices.AsNoTracking();
        if (filters.InvoiceId is long invoiceId)
            invoices = invoices.Where(item => item.Id == invoiceId);
        if (filters.CustomerId is long customerId)
            invoices = invoices.Where(item => item.CustomerId == customerId);
        if (filters.ServiceId is long serviceId)
            invoices = invoices.Where(item => _dbContext.InvoiceLines.Any(line =>
                line.InvoiceId == item.Id && line.ServiceId == serviceId));
        if (filters.ProductId is long productId)
            invoices = invoices.Where(item => _dbContext.InvoiceLines.Any(line =>
                line.InvoiceId == item.Id && line.ProductId == productId));
        if (filters.EmployeeId is long employeeId)
            invoices = invoices.Where(item => _dbContext.InvoiceLineEmployees.Any(employee =>
                employee.InvoiceId == item.Id && employee.EmployeeId == employeeId));
        if (!string.IsNullOrWhiteSpace(filters.PaymentMethodCode))
        {
            var methodCode = filters.PaymentMethodCode;
            invoices = invoices.Where(item => _dbContext.InvoicePayments.Any(payment =>
                payment.InvoiceId == item.Id && payment.MethodCodeSnapshot == methodCode &&
                payment.Status == InvoicePaymentStatuses.Succeeded));
        }
        return invoices.Select(item => item.Id);
    }

    private async Task<Dictionary<long, string>> GetPrimaryEmployeeNamesByInvoiceAsync(
        IReadOnlyCollection<long> invoiceIds,
        CancellationToken token)
    {
        if (invoiceIds.Count == 0)
        {
            return new Dictionary<long, string>();
        }

        var employeeRows = await _dbContext.InvoiceLineEmployees
            .AsNoTracking()
            .Where(item =>
                invoiceIds.Contains(item.InvoiceId) &&
                item.IsPrimary)
            .Select(item => new
            {
                item.InvoiceId,
                item.EmployeeNameEnglishSnapshot
            })
            .ToArrayAsync(token);

        return employeeRows
            .Where(item => !string.IsNullOrWhiteSpace(item.EmployeeNameEnglishSnapshot))
            .GroupBy(item => item.InvoiceId)
            .ToDictionary(
                group => group.Key,
                group => string.Join(
                    ", ",
                    group.Select(item => item.EmployeeNameEnglishSnapshot)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(name => name)));
    }

    private static string[] GetCollectionMethodCodes(
        string reportKey) =>
        reportKey switch
        {
            "cash-collection" => ["CASH"],
            "knet-collection" => ["KNET"],
            "card-collection" => ["CARD", "VISA", "MASTERCARD"],
            "wamd-payment-collection" => ["WAMD"],
            "online-payment-collection" =>
                ["APPLE_PAY", "UPI", "WALLET", "NET_BANKING"],
            _ => throw new KeyNotFoundException(
                $"Payment collection report '{reportKey}' was not found.")
        };

    private async Task<AuthorizedReportBranch[]> GetAuthorizedReportBranchesAsync(
        CancellationToken token)
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new UnauthorizedAccessException(
                "An authenticated salon context is required.");
        }

        var accessIds = await _dbContext.UserBranchAccess
            .AsNoTracking()
            .Where(item =>
                item.UserId == userId &&
                item.IsActive &&
                item.Branch.SalonId == salonId &&
                item.Branch.IsActive &&
                item.Branch.DeletedAtUtc == null)
            .Select(item => item.BranchId)
            .ToArrayAsync(token);

        var permissionScopes = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on assignment.RoleId equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == userId &&
                  assignment.SalonId == salonId &&
                  assignment.IsActive &&
                  assignment.Role.SalonId == salonId &&
                  assignment.Role.IsActive &&
                  assignment.Role.DeletedAtUtc == null &&
                  permission.Code == ReportPermissionCodes.View &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select new
            {
                assignment.ScopeType,
                assignment.ScopeId
            })
            .ToArrayAsync(token);

        var salonAllowed = permissionScopes.Any(item =>
            item.ScopeType == "SALON" &&
            item.ScopeId == salonId);

        var branchScopes = permissionScopes
            .Where(item => item.ScopeType == "BRANCH")
            .Select(item => item.ScopeId)
            .ToHashSet();

        var authorizedIds = accessIds
            .Where(id =>
                salonAllowed ||
                branchScopes.Contains(id))
            .ToArray();

        return await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                authorizedIds.Contains(item.Id) &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .OrderBy(item => item.Id)
            .Select(item => new AuthorizedReportBranch(
                item.Id,
                item.Code,
                item.Name,
                item.Settings.CurrencyCode ??
                    item.Salon.Settings.CurrencyCode,
                item.Settings.CurrencyDecimalDigits ??
                    item.Salon.Settings.CurrencyDecimalDigits))
            .ToArrayAsync(token);
    }

    private static AuthorizedReportBranch[] ApplyBranchFilter(
        IReadOnlyCollection<AuthorizedReportBranch> branches,
        long? branchFilterId)
    {
        if (branchFilterId is null)
        {
            return branches.ToArray();
        }

        var filtered = branches
            .Where(item =>
                item.BranchId == branchFilterId.Value)
            .ToArray();

        if (filtered.Length == 0)
        {
            throw new KeyNotFoundException(
                "The selected report branch was not found or is not authorized.");
        }

        return filtered;
    }

    private async Task<AuthorizedReportBranch[]> GetFilteredAuthorizedReportBranchesAsync(
        long? branchFilterId,
        CancellationToken token)
    {
        var branches = ApplyBranchFilter(
            await GetAuthorizedReportBranchesAsync(token),
            branchFilterId);

        if (branches.Length == 0)
        {
            throw new KeyNotFoundException(
                "No authorized branches are available for this report.");
        }

        EnsureCompatibleBranchCurrencies(branches);
        return branches;
    }

    private static void SetBranchReportMetadata(
        IReadOnlyList<AuthorizedReportBranch> branches,
        long? branchFilterId,
        ref long resultBranchId,
        ref string resultCurrencyCode,
        ref int resultCurrencyDigits)
    {
        var firstBranch = branches[0];

        resultBranchId = branchFilterId ?? 0;
        resultCurrencyCode = firstBranch.CurrencyCode;
        resultCurrencyDigits = firstBranch.CurrencyDigits;
    }

    private static void EnsureCompatibleBranchCurrencies(
        IReadOnlyCollection<AuthorizedReportBranch> branches)
    {
        if (branches
            .Select(item => new
            {
                item.CurrencyCode,
                item.CurrencyDigits
            })
            .Distinct()
            .Skip(1)
            .Any())
        {
            throw new ArgumentException(
                "All-branch consolidated reporting requires the selected branches to use the same currency settings.");
        }
    }

    private async Task<ReportBranch> GetReportBranchAsync(
        long? branchFilterId,
        CancellationToken token)
    {
        var currentBranch = await GetCurrentReportBranchAsync(token);

        if (branchFilterId is not long selectedBranchId ||
            selectedBranchId == currentBranch.BranchId)
        {
            return currentBranch;
        }

        var selectedBranch = (await GetFilteredAuthorizedReportBranchesAsync(
            selectedBranchId,
            token)).Single();

        return new ReportBranch(
            selectedBranch.BranchId,
            currentBranch.SalonId,
            selectedBranch.CurrencyCode,
            selectedBranch.CurrencyDigits,
            selectedBranch.Code,
            selectedBranch.Name);
    }

    private async Task<ReportBranch> GetCurrentReportBranchAsync(CancellationToken token)
    {
        if (!_currentUserContext.IsAuthenticated || _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId || _currentUserContext.BranchId is not long branchId)
            throw new UnauthorizedAccessException("An authenticated branch context is required.");

        return await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.Id == branchId &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                _dbContext.UserBranchAccess.Any(access =>
                    access.UserId == userId &&
                    access.BranchId == item.Id &&
                    access.IsActive))
            .Select(item => new ReportBranch(
                item.Id,
                item.SalonId,
                item.Settings.CurrencyCode ?? item.Salon.Settings.CurrencyCode,
                item.Settings.CurrencyDecimalDigits ?? item.Salon.Settings.CurrencyDecimalDigits,
                item.Code,
                item.Name))
            .SingleOrDefaultAsync(token)
            ?? throw new KeyNotFoundException("Report branch was not found.");
    }



    //public async Task<SalesPrintReportResult> GetSalesPrintReportAsync(
    //string reportKey,
    //DateOnly from,
    //DateOnly to,
    //CancellationToken token = default)
    //{
    //    ValidateRange(from, to);

    //    return reportKey switch
    //    {
    //        "daily-sales" => await GetDailySalesPrintAsync(from, token),

    //        _ => throw new KeyNotFoundException(
    //            $"Sales report '{reportKey}' was not found.")
    //    };
    //}

    public async Task<SalesPrintReportResult> GetSalesPrintReportAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token = default,
        long? branchFilterId = null,
        ReportFilterSelection? filters = null)
    {
        filters ??= new ReportFilterSelection();
        ValidateRange(from, to);

        asOfUtc = asOfUtc.Kind switch
        {
            DateTimeKind.Utc => asOfUtc,
            DateTimeKind.Local => asOfUtc.ToUniversalTime(),
            _ => DateTime.SpecifyKind(asOfUtc, DateTimeKind.Utc)
        };

        if (asOfUtc > DateTime.UtcNow.AddMinutes(1))
        {
            throw new ArgumentException("Report snapshot time cannot be in the future.");
        }

        return reportKey switch
        {
            "daily-sales" =>
                await GetDailySalesPrintAsync(
                    from,
                    asOfUtc,
                    token,
                    branchFilterId,
                    filters),

            "sales-summary" =>
                await GetDateWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            "invoice-wise-sales" =>
                await GetInvoiceWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId,
                    filters),

            "branch-performance" =>
                await GetBranchWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            "service-performance" =>
                await GetServiceWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            "staff-wise-sales" =>
                await GetStaffWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            "customer-wise-sales" =>
                await GetCustomerWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            _ => throw new KeyNotFoundException(
                $"Sales report '{reportKey}' was not found.")
        };
    }

    private async Task<SalesPrintReportResult> GetDailySalesPrintAsync(
        DateOnly date,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId,
        ReportFilterSelection filters)
    {
        var branch = await GetReportBranchAsync(branchFilterId, token);

        var branchInfo = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.Id == branch.BranchId &&
                item.SalonId == branch.SalonId)
            .Select(item => new
            {
                item.Code,
                item.Name
            })
            .SingleAsync(token);

        var matchingSalesInvoiceIds = MatchingSalesInvoiceIds(filters);
        var hasLineSelection = filters.ServiceId.HasValue ||
            filters.EmployeeId.HasValue || filters.ProductId.HasValue;
        var selectedLines = _dbContext.InvoiceLines.AsNoTracking()
            .Where(line =>
                (!filters.ServiceId.HasValue || line.ServiceId == filters.ServiceId.Value) &&
                (!filters.ProductId.HasValue || line.ProductId == filters.ProductId.Value) &&
                (!filters.EmployeeId.HasValue || _dbContext.InvoiceLineEmployees.Any(employee =>
                    employee.InvoiceLineId == line.Id &&
                    employee.EmployeeId == filters.EmployeeId.Value)));

        var total = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate == date &&
                matchingSalesInvoiceIds.Contains(item.Id) &&
                (!hasLineSelection || selectedLines.Any(line => line.InvoiceId == item.Id)))
            .GroupBy(_ => 1)
            .Select(group => new
            {
                InvoiceCount = group.Count(),

                GrossSales = group.Sum(item =>
                    item.GrossAmount),

                Discounts = group.Sum(item =>
                    item.LineAdjustmentAmount +
                    item.InvoiceAdjustmentAmount),

                Tax = group.Sum(item =>
                    item.TaxAmount),

                Refunds = group.Sum(item =>
                    item.RefundedAmount),

                NetSales = group.Sum(item =>
                    item.GrandTotalAmount -
                    item.RefundedAmount)
            })
            .SingleOrDefaultAsync(token);

        //SalesPrintRowResult[] rows = total is null
        //    ? []
        //    :
        //    [
        //        new SalesPrintRowResult(
        //        date.ToString("yyyy-MM-dd"),
        //        string.Empty,
        //        branchInfo.Code,
        //        branchInfo.Name,
        //        string.Empty,
        //        string.Empty,
        //        string.Empty,
        //        string.Empty,
        //        0,
        //        total.InvoiceCount,
        //        total.GrossSales,
        //        total.Discounts,
        //        total.Tax,
        //        total.Refunds,
        //        total.NetSales,
        //        branch.CurrencyCode)
        //    ];

        SalesPrintRowResult[] rows = total is null
      ? []
      :
      [
          new SalesPrintRowResult(
            date.ToString("yyyy-MM-dd"),
            string.Empty,

            branchInfo.Code,
            branchInfo.Name,

            string.Empty,
            string.Empty,

            string.Empty,
            string.Empty,

            0m,

            total.InvoiceCount,

            total.GrossSales,
            total.Discounts,
            total.Tax,
            total.Refunds,
            total.NetSales,

            branch.CurrencyCode)
      ];

        return new SalesPrintReportResult(
     "daily-sales",
     "Daily Sales Report",
     date,
     date,
     branch.CurrencyCode,
     branch.CurrencyDigits,
     rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }

    // ============================================================
    // 2. DATE-WISE SALES REPORT
    // Key: sales-summary
    // ============================================================

    private async Task<SalesPrintReportResult> GetDateWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var branch = await GetReportBranchAsync(branchFilterId, token);
        var branchInfo = await GetPrintBranchInfoAsync(branch, token);

        var data = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate >= from &&
                item.LocalBusinessDate <= to)
            .GroupBy(item => item.LocalBusinessDate)
            .Select(group => new
            {
                Date = group.Key,
                InvoiceCount = group.Count(),

                GrossSales = group.Sum(item =>
                    item.GrossAmount),

                Discounts = group.Sum(item =>
                    item.LineAdjustmentAmount +
                    item.InvoiceAdjustmentAmount),

                Tax = group.Sum(item =>
                    item.TaxAmount),

                Refunds = group.Sum(item =>
                    item.RefundedAmount),

                NetSales = group.Sum(item =>
                    item.GrandTotalAmount -
                    item.RefundedAmount)
            })
            .OrderBy(item => item.Date)
            .ToArrayAsync(token);

        var rows = data
            .Select(item =>
                new SalesPrintRowResult(
                    item.Date.ToString("dd-MM-yyyy"),
                    string.Empty,

                    branchInfo.Code,
                    branchInfo.Name,

                    string.Empty,
                    string.Empty,

                    string.Empty,
                    string.Empty,

                    0m,
                    item.InvoiceCount,

                    item.GrossSales,
                    item.Discounts,
                    item.Tax,
                    item.Refunds,
                    item.NetSales,

                    branch.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "sales-summary",
            "Date-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    // ============================================================
    // 3. INVOICE-WISE SALES REPORT
    // Key: invoice-wise-sales
    // ============================================================

    private async Task<SalesPrintReportResult> GetInvoiceWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId,
        ReportFilterSelection filters)
    {
        var branch = await GetReportBranchAsync(branchFilterId, token);
        var branchInfo = await GetPrintBranchInfoAsync(branch, token);

        var data = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate >= from &&
                item.LocalBusinessDate <= to &&
                (filters.InvoiceId == null ||
                    item.Id == filters.InvoiceId.Value))
            .OrderBy(item => item.LocalBusinessDate)
            .ThenBy(item => item.InvoiceNumber)
            .Select(item => new
            {
                item.Id,
                item.InvoiceNumber,
                item.LocalBusinessDate,

                item.CustomerNameSnapshot,
                item.CustomerMobileSnapshot,

                item.GuestName,
                item.GuestMobileNormalized,

                item.GrossAmount,
                item.LineAdjustmentAmount,
                item.InvoiceAdjustmentAmount,
                item.TaxAmount,
                item.RefundedAmount,
                item.GrandTotalAmount
            })
            .ToArrayAsync(token);

        var employeeNamesByInvoice =
            await GetPrimaryEmployeeNamesByInvoiceAsync(
                data.Select(item => item.Id).ToArray(),
                token);

        var rows = data
            .Select(item =>
            {
                var customerName =
                    item.CustomerNameSnapshot
                    ?? item.GuestName
                    ?? "Walk-in Customer";

                var customerMobile =
                    item.CustomerMobileSnapshot
                    ?? item.GuestMobileNormalized
                    ?? string.Empty;

                return new SalesPrintRowResult(
                    item.LocalBusinessDate.ToString("yyyy-MM-dd"),

                    item.InvoiceNumber
                        ?? item.Id.ToString(),

                    branchInfo.Code,
                    branchInfo.Name,

                    customerName + " · " +
                    (employeeNamesByInvoice.TryGetValue(item.Id, out var staffNames)
                        ? staffNames
                        : "—"),
                    customerMobile,

                    string.Empty,
                    string.Empty,

                    0m,
                    1,

                    item.GrossAmount,

                    item.LineAdjustmentAmount +
                    item.InvoiceAdjustmentAmount,

                    item.TaxAmount,
                    item.RefundedAmount,

                    item.GrandTotalAmount -
                    item.RefundedAmount,

                    branch.CurrencyCode);
            })
            .ToArray();

        return new SalesPrintReportResult(
            "invoice-wise-sales",
            "Invoice-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    // ============================================================
    // 4. BRANCH-WISE SALES REPORT
    // Key: branch-performance
    // ============================================================

    private async Task<SalesPrintReportResult> GetBranchWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var currentBranch =
            await GetReportBranchAsync(branchFilterId, token);

        // Existing authorization + branch calculation ko reuse kar rahe hain.
        var report =
            await GetBranchPerformanceCoreAsync(
                from,
                to,
                asOfUtc,
                token);

        var rows = report.Rows
            .Where(item =>
                branchFilterId is null ||
                item.BranchId == branchFilterId.Value)
            .Select(item =>
                new SalesPrintRowResult(
                    string.Empty,
                    string.Empty,

                    item.BranchCode,
                    item.BranchName,

                    string.Empty,
                    string.Empty,

                    string.Empty,
                    string.Empty,

                    0m,
                    item.InvoiceCount,

                    item.GrossSales,
                    item.Discounts,
                    item.Tax,
                    item.Refunds,
                    item.NetSales,

                    item.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "branch-performance",
            "Branch-wise Sales Report",
            from,
            to,
            currentBranch.CurrencyCode,
            currentBranch.CurrencyDigits,
            rows,
            branchFilterId is null
                ? "All Branches"
                : BuildBranchValue(currentBranch.Code, currentBranch.Name));
    }


    // ============================================================
    // 5. SERVICE-WISE SALES REPORT
    // Key: service-performance
    // ============================================================

    private async Task<SalesPrintReportResult> GetServiceWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var branch =
            await GetReportBranchAsync(branchFilterId, token);

        var branchInfo =
            await GetPrintBranchInfoAsync(
                branch,
                token);

        var employeeNames =
            await GetPrimaryEmployeeNamesByServiceAsync(
                branch,
                from,
                to,
                asOfUtc,
                token);

        var data = await _dbContext.InvoiceLines
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.CreatedAtUtc <= asOfUtc &&
                item.Invoice.CreatedAtUtc <= asOfUtc &&

                item.Invoice.BranchId ==
                    branch.BranchId &&

                item.Invoice.Status ==
                    InvoiceStatuses.Posted &&

                item.LineType ==
                    InvoiceLineTypes.Service &&

                item.Invoice.LocalBusinessDate >=
                    from &&

                item.Invoice.LocalBusinessDate <=
                    to)
            .GroupBy(item => new
            {
                item.ItemCodeSnapshot,
                item.ItemNameEnglishSnapshot
            })
            .Select(group => new
            {
                ItemCode =
                    group.Key.ItemCodeSnapshot,

                ItemName =
                    group.Key.ItemNameEnglishSnapshot,

                ItemNameArabic =
                    group.Max(item => item.ItemNameArabicSnapshot),

                Quantity =
                    group.Sum(item =>
                        item.Quantity),

                GrossSales =
                    group.Sum(item =>
                        item.GrossAmount),

                Discounts =
                    group.Sum(item =>
                        item.LineAdjustmentAmount +
                        item.AllocatedInvoiceAdjustmentAmount),

                Tax =
                    group.Sum(item =>
                        item.TaxAmount),

                NetSales =
                    group.Sum(item =>
                        item.LineTotalAmount)
            })
            .OrderByDescending(item =>
                item.NetSales)
            .ToArrayAsync(token);

        var rows = data
            .Select(item =>
                new SalesPrintRowResult(
                    string.Empty,
                    string.Empty,

                    branchInfo.Code,
                    branchInfo.Name,

                    string.Empty,
                    string.Empty,

                    item.ItemCode,
                    (string.IsNullOrWhiteSpace(item.ItemNameArabic)
                        ? item.ItemName
                        : item.ItemName + Environment.NewLine + item.ItemNameArabic) +
                    (employeeNames.TryGetValue(item.ItemCode, out var names)
                        ? Environment.NewLine + "Employee / الموظف: " + names
                        : string.Empty),

                    item.Quantity,

                    0,

                    item.GrossSales,
                    item.Discounts,
                    item.Tax,

                    0m,

                    item.NetSales,

                    branch.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "service-performance",
            "Service-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    // ============================================================
    // 6. CUSTOMER-WISE SALES REPORT
    // Key: customer-wise-sales
    // ============================================================

    private async Task<SalesPrintReportResult> GetStaffWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var branch = await GetReportBranchAsync(branchFilterId, token);
        var branchInfo = await GetPrintBranchInfoAsync(branch, token);

        var data = await _dbContext.InvoiceLineEmployees
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.IsPrimary &&
                item.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                item.InvoiceLine.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => new
            {
                item.EmployeeCodeSnapshot,
                item.EmployeeNameEnglishSnapshot
            })
            .Select(group => new
            {
                StaffCode = group.Key.EmployeeCodeSnapshot,
                StaffName = group.Key.EmployeeNameEnglishSnapshot,
                StaffNameArabic = group.Max(item => item.EmployeeNameArabicSnapshot),
                ServiceQuantity = group.Sum(item => item.InvoiceLine.Quantity),
                GrossSales = group.Sum(item => item.InvoiceLine.GrossAmount),
                Discounts = group.Sum(item =>
                    item.InvoiceLine.LineAdjustmentAmount +
                    item.InvoiceLine.AllocatedInvoiceAdjustmentAmount),
                Tax = group.Sum(item => item.InvoiceLine.TaxAmount),
                NetSales = group.Sum(item => item.InvoiceLine.LineTotalAmount)
            })
            .OrderByDescending(item => item.NetSales)
            .ThenBy(item => item.StaffName)
            .ToArrayAsync(token);

        var rows = data
            .Select(item => new SalesPrintRowResult(
                string.Empty,
                string.Empty,
                branchInfo.Code,
                branchInfo.Name,
                string.Empty,
                string.Empty,
                item.StaffCode,
                string.IsNullOrWhiteSpace(item.StaffNameArabic)
                    ? item.StaffName
                    : item.StaffName + Environment.NewLine + item.StaffNameArabic,
                item.ServiceQuantity,
                0,
                item.GrossSales,
                item.Discounts,
                item.Tax,
                0m,
                item.NetSales,
                branch.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "staff-wise-sales",
            "Staff-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    private async Task<SalesPrintReportResult> GetCustomerWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var branch =
            await GetReportBranchAsync(branchFilterId, token);

        var branchInfo =
            await GetPrintBranchInfoAsync(
                branch,
                token);

        var data = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate >= from &&
                item.LocalBusinessDate <= to)
            .GroupBy(item => new
            {
                item.CustomerId,

                Name =
                    item.CustomerNameSnapshot
                    ?? item.GuestName
                    ?? "Walk-in Customer",

                Mobile =
                    item.CustomerMobileSnapshot
                    ?? item.GuestMobileNormalized
                    ?? string.Empty
            })
            .Select(group => new
            {
                group.Key.CustomerId,
                group.Key.Name,
                group.Key.Mobile,

                InvoiceCount =
                    group.Count(),

                GrossSales =
                    group.Sum(item =>
                        item.GrossAmount),

                Discounts =
                    group.Sum(item =>
                        item.LineAdjustmentAmount +
                        item.InvoiceAdjustmentAmount),

                Tax =
                    group.Sum(item =>
                        item.TaxAmount),

                Refunds =
                    group.Sum(item =>
                        item.RefundedAmount),

                NetSales =
                    group.Sum(item =>
                        item.GrandTotalAmount -
                        item.RefundedAmount)
            })
            .OrderByDescending(item =>
                item.NetSales)
            .ToArrayAsync(token);

        var rows = data
            .Select(item =>
                new SalesPrintRowResult(
                    string.Empty,
                    string.Empty,

                    branchInfo.Code,
                    branchInfo.Name,

                    item.Name,
                    item.Mobile,

                    string.Empty,
                    string.Empty,

                    0m,
                    item.InvoiceCount,

                    item.GrossSales,
                    item.Discounts,
                    item.Tax,
                    item.Refunds,
                    item.NetSales,

                    branch.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "customer-wise-sales",
            "Customer-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    // ============================================================
    // COMMON PRINT HELPER
    // ============================================================

    private static string BuildBranchValue(
        string? branchCode,
        string? branchName)
    {
        var code = branchCode?.Trim() ?? string.Empty;
        var name = branchName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(code))
        {
            return name;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return code;
        }

        return $"{code} - {name}";
    }

    private async Task<PrintBranchInfo> GetPrintBranchInfoAsync(
        ReportBranch branch,
        CancellationToken token)
    {
        var branchInfo = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.Id == branch.BranchId &&
                item.SalonId == branch.SalonId)
            .Select(item => new
            {
                item.Code,
                item.Name
            })
            .SingleAsync(token);

        return new PrintBranchInfo(
            branchInfo.Code,
            branchInfo.Name);
    }

    private sealed record PrintBranchInfo(
        string Code,
        string Name);

    private sealed record AuthorizedReportBranch(
        long BranchId,
        string Code,
        string Name,
        string CurrencyCode,
        int CurrencyDigits);

    private sealed record ReportBranch(
        long BranchId,
        long SalonId,
        string CurrencyCode,
        int CurrencyDigits,
        string Code,
        string Name);
}
