using KaifacSalon.Application.Features.Pos;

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

    private static Task<IResult> QuoteAsync(
        QuotePosSaleRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.QuoteAsync(request.ToCommand(), token)));

    private static Task<IResult> CompleteAsync(
        CompletePosSaleRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CompleteAsync(request.ToCommand(), token);
            return Results.Created($"/api/pos/invoices/{result.Invoice.Id}", result);
        });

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
