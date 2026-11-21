using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Salon.Infrastructure.Features.Pos;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService(SalonDbContext dbContext, ICurrentUserContext currentUserContext,
    PosAccessService posAccessService) : IReportService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly PosAccessService _posAccessService = posAccessService;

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

        // All reports use only branches explicitly authorized to the current user.
        // Null is an All Branches selection, not an implicit current branch.
        var optionBranchIds = (await GetFilteredAuthorizedReportBranchesAsync(
                branchFilterId, token)).Select(item => item.BranchId).ToArray();

        var invoiceRows = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                optionBranchIds.Contains(item.BranchId) &&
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
                " · " + item.LocalBusinessDate.ToString("dd/MM/yyyy") +
                " · " + (item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer")))
            .ToArray();

        var historicalServiceLines = _dbContext.InvoiceLines
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                optionBranchIds.Contains(item.Invoice.BranchId) &&
                item.Invoice.Status == InvoiceStatuses.Posted &&
                item.LineType == InvoiceLineTypes.Service &&
                item.ServiceId != null &&
                item.CreatedAtUtc <= asOfUtc &&
                item.Invoice.CreatedAtUtc <= asOfUtc &&
                item.Invoice.LocalBusinessDate >= from &&
                item.Invoice.LocalBusinessDate <= to);
        var serviceRows = await (
            from item in historicalServiceLines
            join alias in ServiceReportAliases()
                on new { item.SalonId, item.Invoice.BranchId, ServiceId = item.ServiceId!.Value }
                equals new { alias.SalonId, alias.BranchId, ServiceId = alias.HistoricalServiceId }
                into matchingAliases
            from alias in matchingAliases.DefaultIfEmpty()
            join target in _dbContext.Services.AsNoTracking()
                on new { item.SalonId, ServiceId = (long?)alias.CurrentServiceId }
                equals new { target.SalonId, ServiceId = (long?)target.Id }
                into matchingTargets
            from target in matchingTargets.DefaultIfEmpty()
            select new
            {
                Id = target == null ? item.ServiceId!.Value : target.Id,
                ItemCodeSnapshot = target == null ? item.ItemCodeSnapshot : target.Code,
                ItemNameEnglishSnapshot = target == null ? item.ItemNameEnglishSnapshot : target.NameEnglish,
                ItemNameArabicSnapshot = target == null ? item.ItemNameArabicSnapshot : target.NameArabic
            })
            .Distinct()
            .OrderBy(item => item.ItemNameEnglishSnapshot)
            .ToArrayAsync(token);

        var services = serviceRows
            .Select(item => new ReportFilterOption(
                item.Id.ToString(),
                item.ItemCodeSnapshot + " · " +
                item.ItemNameEnglishSnapshot +
                (string.IsNullOrWhiteSpace(item.ItemNameArabicSnapshot) ||
                 string.Equals(item.ItemNameEnglishSnapshot?.Trim(), item.ItemNameArabicSnapshot?.Trim(),
                     StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : " · " + item.ItemNameArabicSnapshot)))
            .ToArray();

        var employeeRows = await _dbContext.InvoiceLineEmployees
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                (canonicalKey == "daily-sales" || canonicalKey == "top-performing-staff" || item.IsPrimary) &&
                optionBranchIds.Contains(item.InvoiceLine.Invoice.BranchId) &&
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

        // Staff reports also include employees with no invoice activity (for targets/commissions).
        if (ReportCatalog.All.Single(category => category.Key == "staff-reports")
                .Reports.Any(item => item.Key == reportKey && item.IsAvailable))
        {
            var assignedStaff = await _dbContext.EmployeeBranchAssignments
                .AsNoTracking()
                .Where(item => item.SalonId == branch.SalonId &&
                    optionBranchIds.Contains(item.BranchId) &&
                    item.IsActive && item.DeletedAtUtc == null &&
                    item.Employee.IsActive && item.Employee.DeletedAtUtc == null &&
                    item.CreatedAtUtc <= asOfUtc)
                .Select(item => new
                {
                    item.EmployeeId,
                    item.Employee.Code,
                    item.Employee.NameEnglish,
                    item.Employee.NameArabic
                })
                .Distinct()
                .ToArrayAsync(token);
            employees = employees.Concat(assignedStaff.Select(item => new ReportFilterOption(
                    item.EmployeeId.ToString(),
                    item.Code + " · " + item.NameEnglish +
                    (string.IsNullOrWhiteSpace(item.NameArabic) ? "" : " · " + item.NameArabic))))
                .GroupBy(item => item.Value)
                .Select(group => group.Last())
                .OrderBy(item => item.Label)
                .ToArray();
        }

        var customerRows = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                optionBranchIds.Contains(item.BranchId) &&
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
                optionBranchIds.Contains(item.Invoice.BranchId) &&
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
                optionBranchIds.Contains(item.BranchId) &&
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
        // Dashboard-specific contract must be selected by the original key,
        // BEFORE aliases normalize to frozen Sales report queries.
        if (requestedReportKey is "staff-sales-report" or "staff-wise-service-sales" or "staff-performance-ranking")
            return await GetStaffSalesReportAsync(requestedReportKey, from, to, asOfUtc, page,
                pageSize, branchFilterId, filters, false, token);
        if (DashboardSeparatedKeys.Contains(requestedReportKey))
            return await GetDashboardSeparatedReportAsync(requestedReportKey,
                from, to, asOfUtc, page, pageSize, branchFilterId,
                filters, false, token);
        if (IsManagementReport(reportKey))
            return await GetManagementReportAsync(requestedReportKey,
                from, to, asOfUtc, page, pageSize, branchFilterId, false, token);

        if (branchFilterId is null && !NativeAllBranchSummaryKeys.Contains(reportKey))
        {
            return await GetAllBranchPagedReportAsync(
                requestedReportKey, from, to, asOfUtc, page, pageSize, token, filters, false);
        }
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
        var context = new TabularReportContext(reportKey, from, to, asOfUtc, page,
            pageSize, token, branchFilterId, filters, branch, skip,
            hasActiveSalesFilters, matchingSalesInvoiceIds, serviceFilterId,
            employeeFilterId, productFilterId, appointments);
        var segment = await GetTabularCustomerInsightsAsync(context)
            ?? await GetTabularIdentityCustomerAsync(context)
            ?? await GetTabularAppointmentServiceAsync(context)
            ?? await GetTabularPackageMembershipAsync(context)
            ?? await GetTabularProductInventoryAsync(context)
            ?? await GetTabularPurchaseCollectionAsync(context)
            ?? await GetTabularBranchSalesAsync(context)
            ?? throw new KeyNotFoundException($"Report '{reportKey}' was not found.");
        return new TabularReportResult(
            requestedReportKey,
            "summary",
            branchFilterId is null && SalonWideSnapshotKeys.Contains(reportKey)
                ? 0 : segment.BranchId,
            from,
            to,
            asOfUtc,
            segment.CurrencyCode,
            segment.CurrencyDigits,
            page,
            pageSize,
            segment.TotalCount,
            segment.Rows,
            (branchFilterId is null && SalonWideSnapshotKeys.Contains(reportKey))
                || segment.BranchId == 0
                    ? "All Branches"
                    : $"{branch.Code} - {branch.Name}");
    }

    private sealed record TabularReportContext(
        string ReportKey, DateOnly From, DateOnly To, DateTime AsOfUtc, int Page,
        int PageSize, CancellationToken Token, long? BranchFilterId,
        ReportFilterSelection Filters, ReportBranch Branch, int Skip,
        bool HasActiveSalesFilters, IQueryable<long> MatchingSalesInvoiceIds,
        long? ServiceFilterId, long? EmployeeFilterId, long? ProductFilterId,
        IQueryable<SalonAppointment> Appointments);

    private sealed record TabularCaseResult(long BranchId, string CurrencyCode,
        int CurrencyDigits, int TotalCount, TabularReportRowResult[] Rows);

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

        // Dashboard-specific contract must be selected by the original key,
        // BEFORE aliases normalize to frozen Sales report queries.
        if (requestedReportKey is "staff-sales-report" or "staff-wise-service-sales" or "staff-performance-ranking")
            return await GetStaffSalesReportAsync(requestedReportKey, from, to, asOfUtc, page,
                pageSize, branchFilterId, filters, true, token);
        if (DashboardSeparatedKeys.Contains(requestedReportKey))
            return await GetDashboardSeparatedReportAsync(requestedReportKey,
                from, to, asOfUtc, page, pageSize, branchFilterId,
                filters, true, token);
        if (IsManagementReport(reportKey))
            return await GetManagementReportAsync(requestedReportKey,
                from, to, asOfUtc, page, pageSize, branchFilterId, true, token);

        if (branchFilterId is null && !NativeAllBranchDetailKeys.Contains(reportKey))
        {
            return await GetAllBranchPagedReportAsync(
                requestedReportKey, from, to, asOfUtc, page, pageSize, token, filters, true);
        }

        var branch = await GetReportBranchAsync(branchFilterId, token);
        var dailyBranches = (reportKey is "daily-sales" or "sales-summary" or
            "invoice-wise-sales" or "customer-wise-sales") && branchFilterId is null
            ? await GetFilteredAuthorizedReportBranchesAsync(null, token)
            : null;
        var skip = (page - 1) * pageSize;
        var hasActiveSalesFilters = filters.InvoiceId.HasValue ||
            filters.ServiceId.HasValue || filters.EmployeeId.HasValue ||
            filters.CustomerId.HasValue || filters.ProductId.HasValue ||
            !string.IsNullOrWhiteSpace(filters.PaymentMethodCode);
        var matchingSalesInvoiceIds = MatchingSalesInvoiceIds(filters);
        var serviceFilterId = filters.ServiceId;
        var employeeFilterId = filters.EmployeeId;
        var productFilterId = filters.ProductId;

        var context = new SalesDetailContext(reportKey, from, to, asOfUtc,
            page, pageSize, token, branchFilterId, filters, branch, skip,
            hasActiveSalesFilters, matchingSalesInvoiceIds,
            serviceFilterId, employeeFilterId, productFilterId);
        var segment = await GetSalesDetailSalesAsync(context)
            ?? await GetSalesDetailFinanceAsync(context)
            ?? throw new KeyNotFoundException($"Detailed sales report '{reportKey}' was not found.");
        return new TabularReportResult(
            requestedReportKey,
            "details",
            ((reportKey == "daily-sales" ||
              reportKey == "sales-summary" ||
              reportKey == "invoice-wise-sales" ||
              reportKey == "customer-wise-sales" ||
              reportKey == "branch-performance" ||
              reportKey == "net-sales-vs-gross-sales" ||
              reportKey == "new-customer-by-branch" ||
              reportKey == "branch-collection-report" ||
              reportKey == "branch-wise-payment-method" ||
              reportKey == "branch-service-performance") &&
             branchFilterId is null)
                ? 0
                : branch.BranchId,
            from,
            to,
            asOfUtc,
            dailyBranches is null ? branch.CurrencyCode : dailyBranches[0].CurrencyCode,
            dailyBranches is null ? branch.CurrencyDigits : dailyBranches[0].CurrencyDigits,
            page,
            pageSize,
            segment.TotalCount,
            segment.Rows,
            ((reportKey == "daily-sales" ||
              reportKey == "sales-summary" ||
              reportKey == "invoice-wise-sales" ||
              reportKey == "customer-wise-sales" ||
              reportKey == "branch-performance" ||
              reportKey == "net-sales-vs-gross-sales" ||
              reportKey == "new-customer-by-branch" ||
              reportKey == "branch-collection-report" ||
              reportKey == "branch-wise-payment-method" ||
              reportKey == "branch-service-performance") &&
             branchFilterId is null)
                ? "All Branches"
                : $"{branch.Code} - {branch.Name}");
    }

    private sealed record SalesDetailContext(
        string ReportKey, DateOnly From, DateOnly To, DateTime AsOfUtc,
        int Page, int PageSize, CancellationToken Token, long? BranchFilterId,
        ReportFilterSelection Filters, ReportBranch Branch, int Skip,
        bool HasActiveSalesFilters, IQueryable<long> MatchingSalesInvoiceIds,
        long? ServiceFilterId, long? EmployeeFilterId, long? ProductFilterId);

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
        var matchingServiceLineIds = MatchingServiceLineIds(selectedServiceId.GetValueOrDefault());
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
                (!selectedServiceId.HasValue || matchingServiceLineIds.Contains(item.InvoiceLineId)))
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
                        return FormatLocalizedReportName(english, arabic);
                    })
                    .Where(name => !string.IsNullOrWhiteSpace(name))));
    }

    private sealed record ServiceReportAlias(
        long SalonId, long BranchId, long HistoricalServiceId, long CurrentServiceId);

    private IQueryable<ServiceReportAlias> ServiceReportAliases() =>
        _dbContext.Database.SqlQueryRaw<ServiceReportAlias>(
            "SELECT SalonId, BranchId, HistoricalServiceId, CurrentServiceId FROM dbo.service_report_aliases");

    private IQueryable<long> MatchingServiceLineIds(long serviceId)
    {
        var aliases = ServiceReportAliases();
        return _dbContext.InvoiceLines.AsNoTracking()
            .Where(line => line.ServiceId == serviceId ||
                aliases.Any(alias => alias.SalonId == line.SalonId &&
                    alias.BranchId == line.Invoice.BranchId &&
                    ((alias.CurrentServiceId == serviceId && alias.HistoricalServiceId == line.ServiceId) ||
                     (alias.HistoricalServiceId == serviceId && alias.CurrentServiceId == line.ServiceId))) ||
                (line.ServiceId.HasValue && _dbContext.Services.Any(service =>
                    service.SalonId == line.SalonId &&
                    ((service.Id == serviceId && service.Code ==
                      "BS" + line.Invoice.BranchId.ToString() + "-S" + line.ServiceId.Value.ToString()) ||
                     (service.Id == line.ServiceId.Value && service.Code ==
                      "BS" + line.Invoice.BranchId.ToString() + "-S" + serviceId.ToString())))))
            .Select(line => line.Id);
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
        {
            var matchingServiceLineIds = MatchingServiceLineIds(serviceId);
            invoices = invoices.Where(item => _dbContext.InvoiceLines.Any(line =>
                line.InvoiceId == item.Id && matchingServiceLineIds.Contains(line.Id)));
        }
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
            "bank-transfer-collection" => ["BANK_TRANSFER", "BANK", "BANKTRANSFER"],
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
}
