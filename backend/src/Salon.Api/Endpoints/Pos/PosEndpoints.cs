using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Pos;
using Salon.Infrastructure.Features.Configuration;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Salon.Api.Reports;

namespace Salon.Api.Endpoints.Pos;

public static class PosEndpoints
{
    private const string TempDraftContextLineKey = "__POS_DRAFT_CONTEXT__";
    public static IEndpointRouteBuilder MapPosEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var pos = endpoints.MapGroup("/api/pos")
            .WithTags("POS")
            .RequireAuthorization();

        pos.MapGet("/workspace", GetWorkspaceAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/catalog", GetCatalogAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/temp-invoice-lines", GetTempInvoiceLinesAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapPut("/temp-invoice-lines", SaveTempInvoiceLinesAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.CreateSale));
        pos.MapDelete("/temp-invoice-lines", DeleteTempInvoiceLinesAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.CreateSale));
        pos.MapGet("/customers", SearchCustomersAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/employees", GetEmployeesAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/appointments", GetAppointmentsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/appointments/{id:long}", GetAppointmentAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/customer-benefits", GetCustomerBenefitsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapPost("/quote", QuoteAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.CreateSale);
            });
        pos.MapPost("/invoice-number/reserve", ReserveInvoiceNumberAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.CreateSale);
            });
        pos.MapPost("/sales", CompleteAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.CreateSale);
            });
        pos.MapGet("/invoices", GetInvoicesAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/invoices/{id:long}", GetInvoiceAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapPost("/returns", ReturnAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.Refund);
            });
        pos.MapPost("/invoices/{id:long}/void", VoidAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.Void);
            });
            pos.MapGet("/invoices/{id:long}/report", GetInvoiceReportAsync)
    .RequireAuthorization(policy =>
        policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/register/current", GetCurrentRegisterAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapPost("/register/open", OpenRegisterAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.CreateSale));
        pos.MapPost("/register/close", CloseRegisterAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.CreateSale));
        pos.MapPost("/register/variance/approve", ApproveRegisterVarianceAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.Void));

        return endpoints;
    }

    private static Task<IResult> GetInvoiceReportAsync(
    long id,
    IPosManagementService service,
    HttpContext httpContext,
    PosAccessService accessService,
    SalonDbContext dbContext,
    IWebHostEnvironment environment,
    CancellationToken token)
{
    if (id <= 0)
        return ValidationProblemAsync("id", "A valid invoice ID is required.");

    return ExecuteAsync(async () =>
    {
        // Existing service validates salon and invoice branch access.
        var invoice = await service.GetInvoiceAsync(id, token);

        token.ThrowIfCancellationRequested();

        var salonId = accessService.GetScope().SalonId;
        var logoUrl = await dbContext.Salons.AsNoTracking()
            .Where(salon => salon.Id == salonId)
            .Select(salon => salon.LogoUrl)
            .SingleOrDefaultAsync(token);
        var logo = await ReportLogoLoader.LoadAsync(
            logoUrl,
            salonId,
            environment,
            token);

        var branding = ReportBrandingData.Create(
            invoice.Invoice.SalonName ?? "Salon",
            logo.Bytes,
            logo.Mime);

        // Use PosReceipt.rdlc here for the 80 mm receipt layout.
        // const string reportName = "PosInvoice.rdlc";
        const string reportName = "PosReceipt.rdlc";

        var pdf = PosInvoiceReport.Render(
            invoice,
            branding,
            reportName);

        httpContext.Response.Headers.CacheControl = "no-store";

        // Reuse the existing authenticated JSON client in POS.
        return Results.Ok(new
        {
            contentType = "application/pdf",
            base64 = Convert.ToBase64String(pdf)
        });
    });
}

    private static Task<IResult> GetWorkspaceAsync(
        long? branchId,
        IPosManagementService service,
        CancellationToken token)
    {
        if (branchId is null || branchId == 0)
            return ValidationProblemAsync("branchId", "A valid branch ID is required.");
        return ExecuteAsync(async () =>
            Results.Ok(await service.GetWorkspaceAsync(branchId.Value, token)));
    }

    private static Task<IResult> GetCatalogAsync(
        long? branchId,
        string? search,
        int? limit,
        IPosManagementService service,
        CancellationToken token)
    {
        if (branchId is null || branchId == 0)
            return ValidationProblemAsync("branchId", "A valid branch ID is required.");
        return ExecuteAsync(async () => Results.Ok(await service.GetCatalogAsync(
            new PosCatalogQuery(branchId.Value, search, limit ?? 100), token)));
    }

    private static Task<IResult> SearchCustomersAsync(
        long? branchId,
        string? search,
        int? limit,
        SalonDbContext dbContext,
        PosAccessService accessService,
        CancellationToken token)
    {
        if (branchId == 0)
            return ValidationProblemAsync("branchId", "A valid branch ID is required.");
        if (string.IsNullOrWhiteSpace(search) || search.Trim().Length < 2)
            return ValidationProblemAsync("search", "Enter at least two search characters.");

        return ExecuteAsync(async () =>
        {
            var scope = accessService.GetScope();
            var access = await accessService.GetAccessAsync(scope, token);
            // Checkout legacy search branchId nahi bhejta; authenticated current branch ko authoritative fallback rakhte hain.
            var effectiveBranchId = branchId ?? PosAccessService.RequireCurrentBranch(scope, access);
            PosAccessService.EnsureReadable(access, effectiveBranchId);

            var normalized = search.Trim();
            var take = Math.Clamp(limit ?? 10, 1, 30);
            var customers = await dbContext.Customers
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    (item.Code.Contains(normalized) ||
                     item.FullName.Contains(normalized) ||
                     item.MobileNormalized.Contains(normalized)))
                .OrderBy(item => item.FullName)
                .ThenBy(item => item.Code)
                .Take(take)
                .Select(item => new
                {
                    item.Id,
                    item.Code,
                    item.FullName,
                    Mobile = item.MobileNormalized,
                    Email = item.EmailNormalized,
                    item.DateOfBirth,
                    item.LastVisitAtUtc,
                    item.IsActive,
                    item.VersionNumber
                })
                .ToArrayAsync(token);

            return Results.Ok(customers);
        });
    }

    private static async Task<IResult> GetTempInvoiceLinesAsync(
        long branchId,
        int posNo,
        PosAccessService accessService,
        SalonDbContext dbContext,
        CancellationToken token)
    {
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        PosAccessService.EnsureReadable(access, branchId);
        if (posNo < 1) return await ValidationProblemAsync("posNo", "A valid POS number is required.");
        var validPos = await dbContext.Branches.AsNoTracking().AnyAsync(item =>
            item.Id == branchId && item.SalonId == scope.SalonId && item.PosNo == posNo && item.IsActive && item.DeletedAtUtc == null, token);
        if (!validPos) return Results.Problem(statusCode: 409, title: "Conflict", detail: "Branch POS number does not match.");
        var rows = await dbContext.InvoiceLinesTemp.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.BranchId == branchId && item.PosNo == posNo && item.UserId == scope.UserId)
            .OrderBy(item => item.DisplayOrder)
            .ToListAsync(token);
        var contextRow = rows.FirstOrDefault(item => item.LineKey == TempDraftContextLineKey);
        var lineRows = rows.Where(item => item.LineKey != TempDraftContextLineKey).ToArray();
        return Results.Ok(new InvoiceLinesTempResponse(
            branchId,
            posNo,
            contextRow?.DraftContextJson ?? lineRows.FirstOrDefault()?.DraftContextJson ?? "{}",
            lineRows.Select(item => new InvoiceLineTempRequest(item.LineKey, item.LineJson)).ToArray()));
    }

    private static async Task<IResult> SaveTempInvoiceLinesAsync(
        SaveInvoiceLinesTempRequest request,
        PosAccessService accessService,
        SalonDbContext dbContext,
        CancellationToken token)
    {
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        PosAccessService.EnsureSaleCreatable(access, request.BranchId);
        if (request.PosNo < 1) return await ValidationProblemAsync("posNo", "A valid POS number is required.");
        var validPos = await dbContext.Branches.AsNoTracking().AnyAsync(item =>
            item.Id == request.BranchId && item.SalonId == scope.SalonId && item.PosNo == request.PosNo && item.IsActive && item.DeletedAtUtc == null, token);
        if (!validPos) return Results.Problem(statusCode: 409, title: "Conflict", detail: "Branch POS number does not match.");
        var lines = request.Lines?.ToArray() ?? [];
        if (lines.Length > 200 ||
            lines.Any(item =>
                string.IsNullOrWhiteSpace(item.LineKey) ||
                item.LineKey.Length > 160 ||
                item.LineKey == TempDraftContextLineKey ||
                string.IsNullOrWhiteSpace(item.LineJson)) ||
            lines.Select(item => item.LineKey).Distinct(StringComparer.Ordinal).Count() != lines.Length)
        {
            return await ValidationProblemAsync("lines", "Temporary invoice lines are invalid.");
        }
        if (string.IsNullOrWhiteSpace(request.DraftContextJson))
            return await ValidationProblemAsync("draftContextJson", "Temporary invoice context is required.");

        var existing = await dbContext.InvoiceLinesTemp.Where(item =>
            item.SalonId == scope.SalonId && item.BranchId == request.BranchId && item.PosNo == request.PosNo && item.UserId == scope.UserId).ToListAsync(token);
        dbContext.InvoiceLinesTemp.RemoveRange(existing);

        // Keep checkout context even when the cart has no lines. The reserved row
        // is filtered out on reads and avoids a schema migration for this temp-only table.
        dbContext.InvoiceLinesTemp.Add(new InvoiceLineTemp
        {
            SalonId = scope.SalonId,
            BranchId = request.BranchId,
            PosNo = request.PosNo,
            UserId = scope.UserId,
            LineKey = TempDraftContextLineKey,
            DisplayOrder = 0,
            LineJson = "{}",
            DraftContextJson = request.DraftContextJson,
            CreatedByUserId = scope.UserId
        });

        for (var index = 0; index < lines.Length; index++)
        {
            dbContext.InvoiceLinesTemp.Add(new InvoiceLineTemp
            {
                SalonId = scope.SalonId,
                BranchId = request.BranchId,
                PosNo = request.PosNo,
                UserId = scope.UserId,
                LineKey = lines[index].LineKey,
                DisplayOrder = index + 1,
                LineJson = lines[index].LineJson,
                DraftContextJson = request.DraftContextJson,
                CreatedByUserId = scope.UserId
            });
        }
        await dbContext.SaveChangesAsync(token);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteTempInvoiceLinesAsync(
        long branchId,
        int posNo,
        PosAccessService accessService,
        SalonDbContext dbContext,
        CancellationToken token)
    {
        var scope = accessService.GetScope();
        var access = await accessService.GetAccessAsync(scope, token);
        PosAccessService.EnsureSaleCreatable(access, branchId);
        await dbContext.InvoiceLinesTemp.Where(item =>
            item.SalonId == scope.SalonId && item.BranchId == branchId && item.PosNo == posNo && item.UserId == scope.UserId).ExecuteDeleteAsync(token);
        return Results.NoContent();
    }

    private static Task<IResult> GetEmployeesAsync(
        long? branchId,
        SalonDbContext dbContext,
        PosAccessService accessService,
        CancellationToken token)
    {
        if (branchId is null || branchId == 0)
            return ValidationProblemAsync("branchId", "A valid branch ID is required.");

        return ExecuteAsync(async () =>
        {
            var scope = accessService.GetScope();
            var access = await accessService.GetAccessAsync(scope, token);
            PosAccessService.EnsureReadable(access, branchId.Value);

            var rows = await dbContext.Employees
                .AsNoTracking()
                .AsSplitQuery()
                .Include(item => item.Skills.Where(skill =>
                    skill.IsActive &&
                    skill.DeletedAtUtc == null &&
                    skill.Service.IsActive &&
                    skill.Service.DeletedAtUtc == null &&
                    skill.Service.Category.IsActive &&
                    skill.Service.Category.DeletedAtUtc == null))
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    item.BranchAssignments.Any(assignment =>
                        assignment.BranchId == branchId.Value &&
                        assignment.IsActive &&
                        assignment.DeletedAtUtc == null))
                .OrderBy(item => item.NameEnglish)
                .ThenBy(item => item.Code)
                .ToListAsync(token);

            // POS ko sirf sale attribution ke liye zaroori, branch-scoped staff data dete hain.
            return Results.Ok(rows.Select(item => new
            {
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.JobTitleEnglish,
                item.JobTitleArabic,
                item.IsBookable,
                item.IsActive,
                Skills = item.Skills.Select(skill => new
                {
                    skill.ServiceId,
                    skill.IsBookable,
                    skill.IsActive
                }).ToArray()
            }).ToArray());
        });
    }

    private static Task<IResult> GetAppointmentsAsync(
        long? branchId,
        DateOnly? date,
        SalonDbContext dbContext,
        PosAccessService accessService,
        CancellationToken token)
    {
        if (branchId is null || branchId == 0)
            return ValidationProblemAsync("branchId", "A valid branch ID is required.");
        if (date is null)
            return ValidationProblemAsync("date", "A business date is required.");

        return ExecuteAsync(async () =>
        {
            var scope = accessService.GetScope();
            var access = await accessService.GetAccessAsync(scope, token);
            PosAccessService.EnsureReadable(access, branchId.Value);
            var features = await BranchFeaturePolicyReader.ReadAsync(
                dbContext, scope.SalonId, branchId.Value, token);
            if (!features.AppointmentsEnabled)
                throw new PosConflictException("Appointments are disabled for this branch.");

            var rows = await dbContext.Appointments
                .AsNoTracking()
                .AsSplitQuery()
                .Include(item => item.Branch)
                .Include(item => item.Customer)
                .Include(item => item.Services.Where(service =>
                    service.DeletedAtUtc == null &&
                    service.Status != AppointmentServiceStatuses.Cancelled))
                    .ThenInclude(service => service.Employees.Where(employee => employee.DeletedAtUtc == null))
                        .ThenInclude(employee => employee.Employee)
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.BranchId == branchId.Value &&
                    item.LocalAppointmentDate == date.Value &&
                    item.DeletedAtUtc == null &&
                    (item.Status == AppointmentStatuses.CheckedIn ||
                     item.Status == AppointmentStatuses.InService))
                .OrderBy(item => item.LocalStartTimeSnapshot)
                .ThenBy(item => item.AppointmentNumber)
                .Take(100)
                .ToListAsync(token);

            var items = rows.Select(item => new
            {
                item.Id,
                item.AppointmentNumber,
                item.BranchId,
                BranchCode = item.Branch.Code,
                BranchName = item.Branch.Name,
                item.CustomerId,
                CustomerDisplayName = item.Customer?.FullName ?? item.GuestName ?? "Walk-in customer",
                CustomerMobile = item.Customer?.MobileNormalized ?? item.GuestMobileNormalized,
                item.Source,
                item.Status,
                item.LocalAppointmentDate,
                LocalStartTime = item.LocalStartTimeSnapshot,
                LocalEndTime = item.LocalEndTimeSnapshot,
                item.StartAtUtc,
                item.EndAtUtc,
                ServiceCount = item.Services.Count,
                EmployeeNames = item.Services
                    .SelectMany(service => service.Employees)
                    .Select(employee => employee.Employee.NameEnglish)
                    .Distinct()
                    .OrderBy(name => name)
                    .ToArray(),
                item.VersionNumber
            }).ToArray();

            return Results.Ok(new
            {
                Items = items,
                Page = 1,
                PageSize = 100,
                TotalCount = items.Length,
                TotalPages = items.Length == 0 ? 0 : 1
            });
        });
    }

    private static Task<IResult> GetAppointmentAsync(
        long id,
        SalonDbContext dbContext,
        PosAccessService accessService,
        CancellationToken token)
    {
        if (id == 0)
            return ValidationProblemAsync("id", "A valid appointment ID is required.");

        return ExecuteAsync(async () =>
        {
            var scope = accessService.GetScope();
            var access = await accessService.GetAccessAsync(scope, token);

            var item = await dbContext.Appointments
                .AsNoTracking()
                .AsSplitQuery()
                .Include(appointment => appointment.Customer)
                .Include(appointment => appointment.Services.Where(service =>
                    service.DeletedAtUtc == null &&
                    service.Status != AppointmentServiceStatuses.Cancelled))
                    .ThenInclude(service => service.Employees.Where(employee => employee.DeletedAtUtc == null))
                        .ThenInclude(employee => employee.Employee)
                .SingleOrDefaultAsync(appointment =>
                    appointment.Id == id &&
                    appointment.SalonId == scope.SalonId &&
                    appointment.DeletedAtUtc == null,
                    token)
                ?? throw new PosNotFoundException("POS appointment was not found.");

            PosAccessService.EnsureReadable(access, item.BranchId);
            var features = await BranchFeaturePolicyReader.ReadAsync(
                dbContext, scope.SalonId, item.BranchId, token);
            if (!features.AppointmentsEnabled)
                throw new PosConflictException("Appointments are disabled for this branch.");
            if (item.Status is not AppointmentStatuses.CheckedIn and not AppointmentStatuses.InService)
                throw new PosConflictException("Only checked-in or in-service appointments can be billed.");

            return Results.Ok(new
            {
                item.Id,
                item.AppointmentNumber,
                item.BranchId,
                item.CustomerId,
                CustomerCode = item.Customer?.Code,
                CustomerDisplayName = item.Customer?.FullName ?? item.GuestName ?? "Walk-in customer",
                CustomerMobile = item.Customer?.MobileNormalized ?? item.GuestMobileNormalized,
                item.GuestName,
                item.GuestMobileNormalized,
                item.Status,
                item.LocalAppointmentDate,
                LocalStartTime = item.LocalStartTimeSnapshot,
                LocalEndTime = item.LocalEndTimeSnapshot,
                Services = item.Services
                    .OrderBy(service => service.DisplayOrder)
                    .Select(service => new
                    {
                        service.ServiceId,
                        ServiceCode = service.ServiceCodeSnapshot,
                        ServiceNameEnglish = service.ServiceNameEnglishSnapshot,
                        ServiceNameArabic = service.ServiceNameArabicSnapshot,
                        service.Quantity,
                        Employees = service.Employees
                            .OrderByDescending(employee => employee.IsPrimary)
                            .ThenBy(employee => employee.Employee.Code)
                            .Select(employee => new
                            {
                                employee.EmployeeId,
                                EmployeeCode = employee.Employee.Code,
                                EmployeeNameEnglish = employee.Employee.NameEnglish,
                                EmployeeNameArabic = employee.Employee.NameArabic,
                                employee.IsPrimary
                            })
                            .ToArray()
                    })
                    .ToArray()
            });
        });
    }

    private static Task<IResult> GetCustomerBenefitsAsync(
        long? branchId,
        long? customerId,
        SalonDbContext dbContext,
        PosAccessService accessService,
        PosBranchRuntimeResolver runtimeResolver,
        CancellationToken token)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (branchId is null || branchId == 0)
            errors["branchId"] = ["A valid branch ID is required."];
        if (customerId is null || customerId == 0)
            errors["customerId"] = ["A valid customer ID is required."];
        if (errors.Count > 0)
            return Task.FromResult<IResult>(Results.ValidationProblem(errors));

        return ExecuteAsync(async () =>
        {
            var scope = accessService.GetScope();
            var access = await accessService.GetAccessAsync(scope, token);
            PosAccessService.EnsureReadable(access, branchId!.Value);
            var runtime = await runtimeResolver.ResolveAsync(
                scope.SalonId,
                branchId.Value,
                token);

            var customer = await dbContext.Customers
                .AsNoTracking()
                .Where(item =>
                    item.Id == customerId!.Value &&
                    item.SalonId == scope.SalonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null)
                .Select(item => new
                {
                    item.Id,
                    item.Code,
                    item.FullName,
                    Mobile = item.MobileNormalized
                })
                .SingleOrDefaultAsync(token)
                ?? throw new PosNotFoundException("POS customer was not found.");

            var loyalty = await dbContext.LoyaltyAccounts
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.CustomerId == customer.Id)
                .Select(item => new
                {
                    item.CurrentPoints,
                    item.LastTransactionAtUtc
                })
                .SingleOrDefaultAsync(token);

            var membershipRows = await dbContext.MembershipSubscriptions
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.CustomerId == customer.Id)
                .OrderByDescending(item => item.ExpiryDate)
                .ThenByDescending(item => item.CreatedAtUtc)
                .Take(20)
                .ToListAsync(token);

            var packageRows = await dbContext.CustomerPackages
                .AsNoTracking()
                .AsSplitQuery()
                .Include(item => item.Balances)
                    .ThenInclude(item => item.Service)
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.CustomerId == customer.Id)
                .OrderByDescending(item => item.ExpiryDate)
                .ThenByDescending(item => item.CreatedAtUtc)
                .Take(20)
                .ToListAsync(token);

            return Results.Ok(new
            {
                Customer = customer,
                Loyalty = new
                {
                    CurrentPoints = loyalty?.CurrentPoints ?? 0,
                    LastTransactionAtUtc = loyalty?.LastTransactionAtUtc
                },
                Memberships = membershipRows.Select(item => new
                {
                    item.Id,
                    item.MembershipPlanId,
                    Code = item.PlanCodeSnapshot,
                    NameEnglish = item.PlanNameEnglishSnapshot,
                    NameArabic = item.PlanNameArabicSnapshot,
                    item.DiscountPercentageSnapshot,
                    item.StartDate,
                    item.ExpiryDate,
                    Status = MembershipStatus(item, runtime.TodayLocalDate)
                }).ToArray(),
                Packages = packageRows.Select(item => new
                {
                    item.Id,
                    item.ServicePackageId,
                    Code = item.PackageCodeSnapshot,
                    NameEnglish = item.PackageNameEnglishSnapshot,
                    NameArabic = item.PackageNameArabicSnapshot,
                    item.StartDate,
                    item.ExpiryDate,
                    item.Status,
                    Balances = item.Balances
                        .OrderBy(balance => balance.Service.NameEnglish)
                        .Select(balance => new
                        {
                            balance.ServiceId,
                            ServiceNameEnglish = balance.Service.NameEnglish,
                            ServiceNameArabic = balance.Service.NameArabic,
                            balance.AllowedQuantitySnapshot,
                            balance.ConsumedQuantity,
                            balance.RemainingQuantity
                        })
                        .ToArray()
                }).ToArray()
            });
        });
    }

    private static Task<IResult> GetCurrentRegisterAsync(long branchId, IPosCashRegisterService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetCurrentAsync(branchId, token)));

    private static Task<IResult> OpenRegisterAsync(OpenCashRegisterCommand command, IPosCashRegisterService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.OpenAsync(command, token)));

    private static Task<IResult> CloseRegisterAsync(CloseCashRegisterCommand command, IPosCashRegisterService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.CloseAsync(command, token)));

    private static Task<IResult> ApproveRegisterVarianceAsync(ApproveCashRegisterVarianceCommand command, IPosCashRegisterService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ApproveVarianceAsync(command, token)));

    private static string MembershipStatus(
        MembershipSubscription subscription,
        DateOnly today)
    {
        if (subscription.CancelledAtUtc.HasValue) return "CANCELLED";
        if (subscription.StartDate > today) return "PENDING";
        if (subscription.ExpiryDate < today) return "EXPIRED";
        return "ACTIVE";
    }

    private static Task<IResult> QuoteAsync(
        QuotePosSaleRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.QuoteAsync(request.ToCommand(), token)));

    private static Task<IResult> ReserveInvoiceNumberAsync(
        ReservePosInvoiceNumberRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ReserveInvoiceNumberAsync(request.ToCommand(), token)));

    private static Task<IResult> CompleteAsync(
        CompletePosSaleRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.CompleteAsync(request.ToCommand(), token)));

    private static Task<IResult> GetInvoicesAsync(
        long? branchId,
        DateOnly? from,
        DateOnly? to,
        string? search,
        int? page,
        int? pageSize,
        IPosManagementService service,
        CancellationToken token)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (from is null) errors["from"] = ["A start date is required."];
        if (to is null) errors["to"] = ["An end date is required."];
        if (errors.Count > 0)
            return Task.FromResult<IResult>(Results.ValidationProblem(errors));
        return ExecuteAsync(async () => Results.Ok(await service.GetInvoicesAsync(
            new PosInvoiceListQuery(branchId, from!.Value, to!.Value, search, page ?? 1, pageSize ?? 50), token)));
    }

    private static Task<IResult> GetInvoiceAsync(
        long id,
        IPosManagementService service,
        CancellationToken token)
    {
        if (id == 0)
            return ValidationProblemAsync("id", "A valid invoice ID is required.");
        return ExecuteAsync(async () => Results.Ok(await service.GetInvoiceAsync(id, token)));
    }

    private static Task<IResult> ReturnAsync(
        CreatePosReturnRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ReturnAsync(request.ToCommand(), token)));

    private static Task<IResult> VoidAsync(
        long id,
        VoidPosInvoiceRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.VoidAsync(request.ToCommand(id), token)));

    private static Task<IResult> ValidationProblemAsync(string field, string message) =>
        Task.FromResult<IResult>(Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [field] = [message]
        }));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (PosAuthenticationException)
        {
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication required");
        }
        catch (PosAuthorizationException)
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Permission denied");
        }
        catch (PosNotFoundException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found", detail: exception.Message);
        }
        catch (PosValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (PosConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: exception.Message);
        }
    }
}
