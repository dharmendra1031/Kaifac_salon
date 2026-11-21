using Salon.Application.Features.Reports;
using Salon.Application.Features.Pos;
using Salon.Application.Abstractions;
using Salon.Infrastructure.Features.Configuration;
using System.Globalization;
using System.Text;
using Salon.Api.Reports;



namespace Salon.Api.Endpoints.Reports;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/reports/pos-employee-work", async (
            DateOnly? from, DateOnly? to, long? employeeId, long? serviceId, int? page,
            IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null)
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["dateRange"] = ["Select a start and end date."] });
            try
            {
                return Results.Ok(await service.GetPosEmployeeWorkAsync(
                    from.Value, to.Value, employeeId, serviceId, page ?? 1, token));
            }
            catch (ArgumentException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["request"] = [exception.Message] });
            }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports")
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));

        endpoints.MapGet("/api/reports/pos-employee-work/pdf", async (
            DateOnly? from, DateOnly? to, long? employeeId, long? serviceId, string? view,
            IReportService service, IWebHostEnvironment environment, CancellationToken token) =>
        {
            if (from is null || to is null || view is not ("summary" or "detail"))
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["request"] = ["Select dates and a summary or detail view."] });
            try
            {
                var first = await service.GetPosEmployeeWorkAsync(
                    from.Value, to.Value, employeeId, serviceId, 1, token,
                    view == "detail" ? 5000 : 50);
                if (view == "detail" && first.TotalDetails > 5000)
                    return Results.ValidationProblem(new Dictionary<string, string[]> {
                        ["request"] = ["This report has more than 5,000 details. Narrow the filters and retry."] });
                var brandingInfo = await service.GetReportBrandingAsync(token);
                var logo = await ReportLogoLoader.LoadAsync(
                    brandingInfo.LogoUrl, brandingInfo.SalonId, environment, token);
                var branding = ReportBrandingData.Create(
                    brandingInfo.SalonName, logo.Bytes, logo.Mime);
                var pdf = PosEmployeeWorkPdf.Render(first, first.Details, view == "detail", branding);
                return Results.Ok(new { contentType = "application/pdf", base64 = Convert.ToBase64String(pdf) });
            }
            catch (ArgumentException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["request"] = [exception.Message] });
            }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports")
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));

        endpoints.MapGet("/api/reports/day-closing", async (
            DateOnly? date, long? branchId, long? registerSessionId,
            IReportService service, CancellationToken token) =>
        {
            if (date is null || branchId is null)
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["dateAndBranch"] = ["Select a business date and branch."] });
            try
            {
                return Results.Ok(await service.GetDayClosingReportAsync(
                    date.Value, branchId.Value, registerSessionId, token));
            }
            catch (ArgumentException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["request"] = [exception.Message] });
            }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports")
            .RequireAuthorization(policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    context.User.HasClaim("permission", ReportPermissionCodes.View) ||
                    context.User.HasClaim("permission", PosPermissionCodes.DayClosingReport)))
            .RequireAvailableReportModule("daily-closing-report");

        endpoints.MapGet("/api/reports/day-closing/pdf", async (
            DateOnly? date, long? branchId, long? registerSessionId, string? language, string? format, string? view,
            IReportService service, IWebHostEnvironment environment, CancellationToken token) =>
        {
            if (date is null || branchId is null || format is not (null or "a4" or "80mm") ||
                view is not (null or "summary" or "details"))
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["request"] = ["Select a business date, branch and A4 or 80mm format."] });
            try
            {
                var report = await service.GetDayClosingReportAsync(
                    date.Value, branchId.Value, registerSessionId, token);
                var brandingInfo = await service.GetReportBrandingAsync(token);
                var logoUrl = brandingInfo.LogoUrl;
                if (logoUrl?.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase) == true)
                    logoUrl = "/" + logoUrl;
                var logo = await ReportLogoLoader.LoadAsync(
                    logoUrl, brandingInfo.SalonId, environment, token);
                var branding = ReportBrandingData.Create(
                    brandingInfo.SalonName, logo.Bytes, logo.Mime);
                return Results.File(DayClosingReportPdf.Render(report, branding, language, format ?? "a4", view ?? "all"), "application/pdf",
                    $"day-closing-{date.Value.ToString(view is null ? "yyyy-MM-dd" : "dd-MM-yyyy")}-{branchId}.pdf");
            }
            catch (ArgumentException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["request"] = [exception.Message] });
            }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports")
            .RequireAuthorization(policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    context.User.HasClaim("permission", ReportPermissionCodes.Export) ||
                    context.User.HasClaim("permission", PosPermissionCodes.DayClosingReport)))
            .RequireAvailableReportModule("daily-closing-report");

        endpoints.MapGet("/api/reports/catalog", async (
            ICurrentUserContext currentUser,
            ModuleAccessResolver moduleAccessResolver,
            CancellationToken token) =>
        {
            if (currentUser.SalonId is not long salonId || currentUser.BranchId is not long branchId)
                return Results.Unauthorized();

            var enabledModules = await moduleAccessResolver.GetEnabledModuleCodesAsync(
                salonId, branchId, token);

            var availableCategories = ReportModuleAccessPolicy.GetAvailableCatalog(enabledModules);
            return Results.Ok(availableCategories);
        })
            .WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet(
            "/api/reports/filter-options",
            async (
                string reportKey,
                DateOnly? from,
                DateOnly? to,
                DateTime? asOfUtc,
                long? branchId,
                IReportService service,
                CancellationToken token) =>
            {
                if (from is null || to is null)
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]>
                        {
                            ["dateRange"] = ["From and to dates are required."]
                        });
                }

                try
                {
                    return Results.Ok(
                        await service.GetReportFilterOptionsAsync(
                            reportKey,
                            from.Value,
                            to.Value,
                            asOfUtc ?? DateTime.UtcNow,
                            branchId,
                            token));
                }
                catch (ArgumentException exception)
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]>
                        {
                            ["request"] = [exception.Message]
                        });
                }
                catch (KeyNotFoundException)
                {
                    return Results.NotFound();
                }
            })
            .WithTags("Reports")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", ReportPermissionCodes.View))
            .RequireAvailableReportModule();

        endpoints.MapGet("/api/reports/detail/{reportKey}", async (string reportKey, DateOnly? from, DateOnly? to, DateTime? asOfUtc, int? page, int? pageSize, string? view, long? branchId, long? invoiceId, long? serviceId, long? employeeId, long? customerId, long? productId, string? paymentMethodCode, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try
            {
                var snapshotUtc = asOfUtc ?? DateTime.UtcNow;
                var filters = new ReportFilterSelection(
                    invoiceId,
                    serviceId,
                    employeeId,
                    customerId,
                    productId,
                    paymentMethodCode);
                var result = string.Equals(view, "details", StringComparison.OrdinalIgnoreCase)
                    ? await service.GetSalesDetailReportAsync(reportKey, from.Value, to.Value, snapshotUtc, page ?? 1, pageSize ?? 25, token, branchId, filters)
                    : await service.GetTabularReportAsync(reportKey, from.Value, to.Value, snapshotUtc, page ?? 1, pageSize ?? 25, token, branchId, filters);
                return Results.Ok(result);
            }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View))
            .RequireAvailableReportModule();

        endpoints.MapGet("/api/reports/export/{reportKey}", async (string reportKey, DateOnly? from, DateOnly? to, DateTime? asOfUtc, string? view, long? branchId, long? invoiceId, long? serviceId, long? employeeId, long? customerId, long? productId, string? paymentMethodCode, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try
            {
                var snapshotUtc = asOfUtc ?? DateTime.UtcNow;
                var filters = new ReportFilterSelection(
                    invoiceId,
                    serviceId,
                    employeeId,
                    customerId,
                    productId,
                    paymentMethodCode);
                // Dashboard / Management exports use the exact structured
                // columns on screen and in the dedicated PDF, not Key/Detail.
                if (DashboardStructuredPdf.Supports(reportKey))
                {
                    var dashboardCsv = new StringBuilder();
                    var dataPage = 1;
                    var serial = 0;
                    while (true)
                    {
                        var data = string.Equals(view, "details", StringComparison.OrdinalIgnoreCase)
                            ? await service.GetSalesDetailReportAsync(reportKey, from.Value, to.Value,
                                snapshotUtc, dataPage, 200, token, branchId, filters)
                            : await service.GetTabularReportAsync(reportKey, from.Value, to.Value,
                                snapshotUtc, dataPage, 200, token, branchId, filters);
                        if (dataPage == 1)
                        {
                            var headings = data.Rows.FirstOrDefault()?.Dashboard?.HeadingsEnglish;
                            if (headings is not null)
                                dashboardCsv.AppendLine(string.Join(",",
                                    new[] { "S.No." }.Concat(headings)
                                        .Select(c => "\"" + c.Replace("\"", "\"\"") + "\"")));
                        }
                        foreach (var item in data.Rows)
                        {
                            var cells = item.Dashboard?.Cells ??
                                throw new InvalidOperationException("Dashboard columns missing.");
                            dashboardCsv.AppendLine(string.Join(",",
                                new[] { (++serial).ToString(CultureInfo.InvariantCulture) }
                                    .Concat(cells)
                                    .Select(c => "\"" + c.Replace("\"", "\"\"") + "\"")));
                        }
                        if (dataPage * data.PageSize >= data.TotalCount)
                            break;
                        dataPage++;
                    }
                    return Results.File(Encoding.UTF8.GetBytes(dashboardCsv.ToString()),
                        "text/csv; charset=utf-8",
                        $"{reportKey}-{view}-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
                }
                var csv = new StringBuilder("Key,Label,Detail,Count,Value,Secondary Value\r\n");
                var page = 1;
                while (true)
                {
                    var result = string.Equals(view, "details", StringComparison.OrdinalIgnoreCase)
                        ? await service.GetSalesDetailReportAsync(reportKey, from.Value, to.Value, snapshotUtc, page, 200, token, branchId, filters)
                        : await service.GetTabularReportAsync(reportKey, from.Value, to.Value, snapshotUtc, page, 200, token, branchId, filters);
                    foreach (var row in result.Rows)
                        AppendCsv(csv, row.Key, row.Label, row.Detail, row.Count, row.Value, row.SecondaryValue);
                    if (page * result.PageSize >= result.TotalCount) break;
                    page++;
                }
                return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", $"{reportKey}-{(string.Equals(view, "details", StringComparison.OrdinalIgnoreCase) ? "details" : "summary")}-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
            }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => { policy.RequireClaim("permission", ReportPermissionCodes.View); policy.RequireClaim("permission", ReportPermissionCodes.Export); })
            .RequireAvailableReportModule();

        endpoints.MapGet("/api/reports/payment-reconciliation", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetPaymentReconciliationAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/refund-reconciliation", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetRefundReconciliationAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/sales-performance", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetSalesPerformanceAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/branch-performance", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetBranchPerformanceAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/tax-summary", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetTaxSummaryAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/discount-performance", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetDiscountPerformanceAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/operational", async (DateOnly? from, DateOnly? to, long? branchId, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetOperationalAsync(from.Value, to.Value, token, branchId)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/operational/export", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try
            {
                var report = await service.GetOperationalAsync(from.Value, to.Value, token);
                var csv = new StringBuilder("Date,Invoices,Gross Sales,Discounts,Tax,Refunds,Net Sales\r\n");
                foreach (var row in report.DailySales)
                    csv.Append(row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
                        .Append(row.InvoiceCount).Append(',').Append(row.GrossSales.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(row.Discounts.ToString(CultureInfo.InvariantCulture)).Append(',').Append(row.Tax.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(row.Refunds.ToString(CultureInfo.InvariantCulture)).Append(',').Append(row.NetSales.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
                return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8",
                    $"sales-{report.BranchCode}-{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.csv");
            }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
        }).WithTags("Reports").RequireAuthorization(policy =>
        {
            policy.RequireClaim("permission", ReportPermissionCodes.View);
            policy.RequireClaim("permission", ReportPermissionCodes.Export);
        });

        endpoints.MapGet(
    "/api/reports/print/{reportKey}",
    async (
        string reportKey,
        DateOnly? from,
        DateOnly? to,
        DateTime? asOfUtc,
        string? view,
        string? language,
        long? branchId,
        long? invoiceId,
        long? serviceId,
        long? employeeId,
        long? customerId,
        long? productId,
        string? paymentMethodCode,
        IReportService service,
        IWebHostEnvironment environment,
        HttpContext httpContext,
        CancellationToken token) =>
    {
        if (from is null || to is null)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["dateRange"] =
                    [
                        "From and to dates are required."
                    ]
                });
        }

        try
        {
            var printLanguage =
                string.Equals(
                    language,
                    "ar",
                    StringComparison.OrdinalIgnoreCase)
                    ? "ar"
                    : "en";

            var isDetails = string.Equals(
                view,
                "details",
                StringComparison.OrdinalIgnoreCase);

            var snapshotUtc = asOfUtc ?? DateTime.UtcNow;
            // Read the actual authenticated principal; never trust a client-sent name/role.
            var printedBy = httpContext.User.FindFirst("name")?.Value ?? "Unknown user";
            var principalRoles = httpContext.User.FindAll("role")
                .Select(claim => claim.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var printedRole = principalRoles.Length > 0
                ? string.Join(", ", principalRoles)
                : httpContext.User.FindFirst("user_type")?.Value ?? "User";
            var generatedByText =
                $"Printed By: {printedBy}   |   Role: {printedRole}   |   " +
                $"Generated: {DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)} UTC";
            var filters = new ReportFilterSelection(
                invoiceId,
                serviceId,
                employeeId,
                customerId,
                productId,
                paymentMethodCode);

            var brandingInfo =
                await service.GetReportBrandingAsync(token);

            var logo = await ReportLogoLoader.LoadAsync(
                brandingInfo.LogoUrl,
                brandingInfo.SalonId,
                environment,
                token);

            var branding = ReportBrandingData.Create(
                brandingInfo.SalonName,
                logo.Bytes,
                logo.Mime);

            byte[] pdf;

            var requestedDefinition = ReportCatalog.All
                .SelectMany(category => category.Reports)
                .FirstOrDefault(item =>
                    string.Equals(
                        item.Key,
                        reportKey,
                        StringComparison.OrdinalIgnoreCase));

            // Keep report-specific print keys (for example staff-wise-sales)
            // when they have their own RDLC. Otherwise normalize aliases such
            // as monthly-sales-summary -> sales-summary before choosing the
            // sales PDF renderer.
            var salesPrintKey = SalesReportPdf.Supports(reportKey)
                ? reportKey
                : ReportKeys.Normalize(reportKey);

            // For report-specific selections, print the same filtered result that
            // the screen and CSV use. Dedicated sales PDFs do not accept all
            // service/staff/customer/product filters.
            var hasSalesSelection =
                filters.InvoiceId.HasValue || filters.ServiceId.HasValue ||
                filters.EmployeeId.HasValue || filters.CustomerId.HasValue ||
                filters.ProductId.HasValue ||
                !string.IsNullOrWhiteSpace(filters.PaymentMethodCode);
            var isSalesReport = ReportCatalog.All
                .First(category => category.Key == "sales-reports")
                .Reports.Any(item => string.Equals(
                    item.Key, reportKey, StringComparison.OrdinalIgnoreCase)) ||
                SalesReportPdf.Supports(ReportKeys.Normalize(reportKey));

            // Print filters show database labels from existing report dropdowns.
            var isStaffSalesLayout = reportKey is "staff-sales-report" or
                "staff-wise-service-sales" or "staff-performance-ranking" or
                "staff-target-vs-achievement" or "staff-average-bill-value" or
                "staff-discount-given" or "staff-wise-daily-collection" or "staff-customer-count";
            var isStaffEmployeeReport = ReportCatalog.All
                .First(category => category.Key == "staff-reports")
                .Reports.Any(item => item.Key == reportKey && item.IsAvailable);
            if (isStaffEmployeeReport)
                generatedByText = generatedByText
                    .Replace("Printed By:", "Printed By / طبع بواسطة:", StringComparison.Ordinal)
                    .Replace("Role:", "Role / الدور:", StringComparison.Ordinal)
                    .Replace("Generated:", "Printed Date / تاريخ الطباعة:", StringComparison.Ordinal);
            var selectedFiltersText = isStaffEmployeeReport
                ? "Employee / الموظف: All / الكل"
                : isSalesReport ? "All / الكل" : string.Empty;
            if ((isSalesReport || isStaffEmployeeReport) && hasSalesSelection)
            {
                var choices = await service.GetReportFilterOptionsAsync(
                    isStaffEmployeeReport ? reportKey : salesPrintKey,
                    from.Value, to.Value, snapshotUtc, branchId, token);
                var active = new List<string>();

                if (filters.InvoiceId is long invoiceKey)
                    active.Add("Invoice No. / رقم الفاتورة: " + (choices.Invoices.FirstOrDefault(item =>
                        item.Value == invoiceKey.ToString(CultureInfo.InvariantCulture))?.Label ??
                        invoiceKey.ToString(CultureInfo.InvariantCulture)));
                if (filters.ServiceId is long serviceKey)
                    active.Add("Service / الخدمة: " + (choices.Services.FirstOrDefault(item =>
                        item.Value == serviceKey.ToString(CultureInfo.InvariantCulture))?.Label ??
                        serviceKey.ToString(CultureInfo.InvariantCulture)));
                if (filters.EmployeeId is long employeeKey)
                    active.Add((isStaffEmployeeReport ? "Employee / الموظف: " : "Staff / الموظف: ") +
                        (choices.Employees.FirstOrDefault(item =>
                            item.Value == employeeKey.ToString(CultureInfo.InvariantCulture))?.Label ??
                            employeeKey.ToString(CultureInfo.InvariantCulture)));
                if (filters.CustomerId is long customerKey)
                    active.Add("Customer / العميل: " + (choices.Customers.FirstOrDefault(item =>
                        item.Value == customerKey.ToString(CultureInfo.InvariantCulture))?.Label ??
                        customerKey.ToString(CultureInfo.InvariantCulture)));
                if (filters.ProductId is long productKey)
                    active.Add("Product / المنتج: " + (choices.Products.FirstOrDefault(item =>
                        item.Value == productKey.ToString(CultureInfo.InvariantCulture))?.Label ??
                        productKey.ToString(CultureInfo.InvariantCulture)));
                if (!string.IsNullOrWhiteSpace(filters.PaymentMethodCode))
                    active.Add("Payment / الدفع: " + (choices.PaymentMethods.FirstOrDefault(item =>
                        item.Value == filters.PaymentMethodCode)?.Label ??
                        filters.PaymentMethodCode));

                selectedFiltersText = string.Join("   |   ", active);
            }

            var onlyInvoiceSelection =
                filters.InvoiceId.HasValue &&
                !filters.ServiceId.HasValue && !filters.EmployeeId.HasValue &&
                !filters.CustomerId.HasValue && !filters.ProductId.HasValue &&
                string.IsNullOrWhiteSpace(filters.PaymentMethodCode);
            var useDedicatedSalesLayout =
                SalesReportPdf.Supports(salesPrintKey) &&
                (!hasSalesSelection ||
                    salesPrintKey == "daily-sales" ||
                    salesPrintKey == "sales-summary" ||
                    (salesPrintKey == "invoice-wise-sales" && onlyInvoiceSelection));

            // Separate customer, staff, date and item columns for these Sales Details.
            // All Summary and unrelated report routes remain unchanged.
            if (DashboardStructuredPdf.Supports(reportKey))
            {
                var dashboardRows = new List<TabularReportRowResult>();
                TabularReportResult? firstPage = null;
                var dashboardPage = 1;
                while (true)
                {
                    var result = isDetails
                        ? await service.GetSalesDetailReportAsync(reportKey, from.Value,
                            to.Value, snapshotUtc, dashboardPage, 200, token, branchId, filters)
                        : await service.GetTabularReportAsync(reportKey, from.Value,
                            to.Value, snapshotUtc, dashboardPage, 200, token, branchId, filters);
                    firstPage ??= result;
                    dashboardRows.AddRange(result.Rows);
                    if (dashboardPage * result.PageSize >= result.TotalCount)
                        break;
                    dashboardPage++;
                }
                if (dashboardRows.Count == 0)
                    throw new ArgumentException(isStaffSalesLayout
                        ? "Data not found." : "No Dashboard report data for selected filters.");
                pdf = DashboardStructuredPdf.Render(firstPage!, dashboardRows,
                    requestedDefinition?.Title ?? reportKey, branding,
                    printLanguage, generatedByText,
                    isStaffSalesLayout ? selectedFiltersText : string.Empty);
            }
            else if (isDetails && (SalesStructuredDetailPdf.Supports(reportKey) ||
                reportKey == "monthly-sales-summary"))
            {
                // Dashboard Monthly Sales Details uses the same structured invoice
                // lines as date-wise sales, not a generic composite Date/Detail cell.
                // Preserve the management report's title and selected filters.
                var detailReportKey = reportKey == "monthly-sales-summary"
                    ? salesPrintKey
                    : reportKey;
                TabularReportResult? firstPage = null;
                var detailRows = new List<TabularReportRowResult>();
                var detailPageNumber = 1;
                while (true)
                {
                    var pageResult = await service.GetSalesDetailReportAsync(
                        detailReportKey, from.Value, to.Value, snapshotUtc,
                        detailPageNumber, 200, token, branchId, filters);
                    firstPage ??= pageResult;
                    detailRows.AddRange(pageResult.Rows);
                    if (detailPageNumber * pageResult.PageSize >= pageResult.TotalCount)
                        break;
                    detailPageNumber++;
                }

                // All-branch pages are fetched branch by branch; arrange the complete
                // printed detail set by business date, not by branch.  Keep this
                // limited to dated Sales details so unrelated report ordering
                // and the existing per-branch query/pagination remain unchanged.
                if (branchId is null && detailRows.Count > 1 &&
                    detailRows.All(row =>
                        DateOnly.TryParseExact(
                            row.Sales?.Date,
                            "dd/MM/yyyy",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out _)))
                {
                    detailRows = detailRows
                        .OrderBy(row => DateOnly.ParseExact(
                            row.Sales!.Date,
                            "dd/MM/yyyy",
                            CultureInfo.InvariantCulture))
                        .ThenBy(row => row.Sales!.Invoice, StringComparer.Ordinal)
                        .ToList();
                }

                pdf = SalesStructuredDetailPdf.Render(
                    firstPage!, detailRows,
                    requestedDefinition?.Title ?? reportKey,
                    branding, printLanguage, generatedByText, selectedFiltersText);
            }
            else if (useDedicatedSalesLayout)
            {
                var report =
                    await service.GetSalesPrintReportAsync(
                        salesPrintKey,
                        from.Value,
                        to.Value,
                        snapshotUtc,
                        token,
                        branchId,
                        filters);

                if (isDetails)
                {
                    var detailRows = new List<TabularReportRowResult>();
                    var detailPageNumber = 1;

                    while (true)
                    {
                        var detailPage = await service.GetSalesDetailReportAsync(
                            salesPrintKey,
                            from.Value,
                            to.Value,
                            snapshotUtc,
                            detailPageNumber,
                            200,
                            token,
                            branchId,
                            filters);

                        detailRows.AddRange(detailPage.Rows);

                        if (detailPageNumber * detailPage.PageSize >= detailPage.TotalCount)
                        {
                            break;
                        }

                        detailPageNumber++;
                    }

                    pdf = SalesReportPdf.RenderDetails(
                        report,
                        detailRows,
                        branding,
                        printLanguage,
                        generatedByText,
                        selectedFiltersText);
                }
                else
                {
                    var printableReport =
                        requestedDefinition is not null &&
                        !string.Equals(
                            salesPrintKey,
                            reportKey,
                            StringComparison.OrdinalIgnoreCase)
                            ? report with
                            {
                                Title = requestedDefinition.Title
                            }
                            : report;

                    pdf = SalesReportPdf.Render(
                        printableReport,
                        branding,
                        printLanguage,
                        generatedByText,
                        selectedFiltersText);
                }
            }
            else
            {
                var definition = requestedDefinition;

                if (definition is null || !definition.IsAvailable)
                {
                    throw new KeyNotFoundException(
                        $"Print report '{reportKey}' was not found.");
                }

                var rows = new List<TabularReportRowResult>();
                TabularReportResult? firstPage = null;
                var pageNumber = 1;

                while (true)
                {
                    var pageResult = isDetails
                        ? await service.GetSalesDetailReportAsync(
                            reportKey,
                            from.Value,
                            to.Value,
                            snapshotUtc,
                            pageNumber,
                            200,
                            token,
                            branchId,
                            filters)
                        : await service.GetTabularReportAsync(
                            reportKey,
                            from.Value,
                            to.Value,
                            snapshotUtc,
                            pageNumber,
                            200,
                            token,
                            branchId,
                            filters);

                    firstPage ??= pageResult;
                    rows.AddRange(pageResult.Rows);

                    if (pageNumber * pageResult.PageSize >= pageResult.TotalCount)
                    {
                        break;
                    }

                    pageNumber++;
                }

                if (firstPage is null)
                {
                    throw new InvalidOperationException(
                        "The report did not return metadata for printing.");
                }

                pdf = TabularReportPdf.Render(
                    firstPage,
                    rows,
                    definition.Title,
                    branding,
                    printLanguage,
                    generatedByText,
                    selectedFiltersText);
            }

            var fileName =
                $"{reportKey}-{(isDetails ? "details" : "summary")}-{from.Value:yyyyMMdd}-{to.Value:yyyyMMdd}.pdf";

            return Results.File(
                pdf,
                "application/pdf",
                fileName);
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["request"] =
                    [
                        exception.Message
                    ]
                });
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
    })
    .WithTags("Reports")
    .RequireAuthorization(policy =>
    {
        policy.RequireClaim(
            "permission",
            ReportPermissionCodes.View);

        policy.RequireClaim(
            "permission",
            ReportPermissionCodes.Export);
    })
    .RequireAvailableReportModule();



        return endpoints;
    }

    private static void AppendCsv(StringBuilder csv, params object?[] values)
    {
        csv.AppendJoin(',', values.Select(CsvValue));
        csv.Append("\r\n");
    }

    private static string CsvValue(object? value)
    {
        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        if (text.Length > 0 && text[0] is '=' or '+' or '-' or '@') text = "'" + text;
        return $"\"{text.Replace("\"", "\"\"")}\"";
    }
}

