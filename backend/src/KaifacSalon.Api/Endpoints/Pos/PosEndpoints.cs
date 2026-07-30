using KaifacSalon.Application.Features.Pos;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Features.Pos;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Api.Endpoints.Pos;

public static class PosEndpoints
{
    public static IEndpointRouteBuilder MapPosEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var pos = endpoints.MapGroup("/api/pos")
            .WithTags("POS")
            .RequireAuthorization();

        pos.MapGet("/workspace", GetWorkspaceAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/catalog", GetCatalogAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/customers", SearchCustomersAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapGet("/customer-benefits", GetCustomerBenefitsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapPost("/quote", QuoteAsync)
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
        pos.MapGet("/invoices/{id:guid}", GetInvoiceAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        pos.MapPost("/returns", ReturnAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.Refund);
            });
        pos.MapPost("/invoices/{id:guid}/void", VoidAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.Void);
            });

        return endpoints;
    }

    private static Task<IResult> GetWorkspaceAsync(
        Guid? branchId,
        IPosManagementService service,
        CancellationToken token)
    {
        if (branchId is null || branchId == Guid.Empty)
            return ValidationProblemAsync("branchId", "A valid branch ID is required.");
        return ExecuteAsync(async () =>
            Results.Ok(await service.GetWorkspaceAsync(branchId.Value, token)));
    }

    private static Task<IResult> GetCatalogAsync(
        Guid? branchId,
        string? search,
        int? limit,
        IPosManagementService service,
        CancellationToken token)
    {
        if (branchId is null || branchId == Guid.Empty)
            return ValidationProblemAsync("branchId", "A valid branch ID is required.");
        return ExecuteAsync(async () => Results.Ok(await service.GetCatalogAsync(
            new PosCatalogQuery(branchId.Value, search, limit ?? 100), token)));
    }

    private static Task<IResult> SearchCustomersAsync(
        Guid? branchId,
        string? search,
        int? limit,
        KaifacSalonDbContext dbContext,
        PosAccessService accessService,
        CancellationToken token)
    {
        if (branchId is null || branchId == Guid.Empty)
            return ValidationProblemAsync("branchId", "A valid branch ID is required.");
        if (string.IsNullOrWhiteSpace(search) || search.Trim().Length < 2)
            return ValidationProblemAsync("search", "Enter at least two search characters.");

        return ExecuteAsync(async () =>
        {
            var scope = accessService.GetScope();
            var access = await accessService.GetAccessAsync(scope, token);
            PosAccessService.EnsureReadable(access, branchId.Value);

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
                    Mobile = item.MobileNormalized
                })
                .ToArrayAsync(token);

            return Results.Ok(customers);
        });
    }

    private static Task<IResult> GetCustomerBenefitsAsync(
        Guid? branchId,
        Guid? customerId,
        KaifacSalonDbContext dbContext,
        PosAccessService accessService,
        PosBranchRuntimeResolver runtimeResolver,
        CancellationToken token)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (branchId is null || branchId == Guid.Empty)
            errors["branchId"] = ["A valid branch ID is required."];
        if (customerId is null || customerId == Guid.Empty)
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
        CancellationToken token)
    {
        if (request.Sale is null)
            return ValidationProblemAsync("sale", "Sale details are required.");

        return ExecuteAsync(async () => Results.Ok(await service.QuoteAsync(request.ToCommand(), token)));
    }

    private static Task<IResult> CompleteAsync(
        CompletePosSaleRequest request,
        IPosManagementService service,
        CancellationToken token)
    {
        if (request.Sale is null)
            return ValidationProblemAsync("sale", "Sale details are required.");

        return ExecuteAsync(async () =>
        {
            var result = await service.CompleteAsync(request.ToCommand(), token);
            return Results.Created($"/api/pos/invoices/{result.Invoice.Id}", result);
        });
    }

    private static Task<IResult> GetInvoicesAsync(
        Guid? branchId,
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
        Guid id,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetInvoiceAsync(id, token)));

    private static Task<IResult> ReturnAsync(
        CreatePosReturnRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ReturnAsync(request.ToCommand(), token)));

    private static Task<IResult> VoidAsync(
        Guid id,
        VoidPosInvoiceRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.VoidAsync(request.ToCommand(id), token)));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (PosValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (PosNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "POS record not found",
                detail: exception.Message);
        }
        catch (PosConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "POS record changed",
                detail: exception.Message);
        }
        catch (PosAuthorizationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "POS permission required",
                detail: exception.Message);
        }
        catch (PosConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "POS conflict",
                detail: exception.Message);
        }
        catch (PosAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }

    private static Task<IResult> ValidationProblemAsync(string field, string message) =>
        Task.FromResult<IResult>(Results.ValidationProblem(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [field] = [message]
            }));
}
