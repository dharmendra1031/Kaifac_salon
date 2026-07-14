using KaifacSalon.Application.Features.Loyalty;

namespace KaifacSalon.Api.Endpoints.Loyalty;

public static class LoyaltyEndpoints
{
    public static IEndpointRouteBuilder MapLoyaltyEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var loyalty = endpoints
            .MapGroup("/api/loyalty")
            .WithTags("Loyalty")
            .RequireAuthorization();

        loyalty.MapGet("/options", GetOptionsAsync)
            .WithName("GetLoyaltyOptions")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", LoyaltyPermissionCodes.View));

        loyalty.MapGet("/customers", SearchCustomersAsync)
            .WithName("SearchLoyaltyCustomers")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", LoyaltyPermissionCodes.View));

        loyalty.MapGet("/accounts/{customerId:guid}", GetAccountAsync)
            .WithName("GetLoyaltyAccount")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", LoyaltyPermissionCodes.View));

        loyalty.MapGet("/transactions", GetTransactionsAsync)
            .WithName("GetLoyaltyTransactions")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", LoyaltyPermissionCodes.View));

        loyalty.MapPost("/transactions/earn", EarnAsync)
            .WithName("EarnLoyaltyPoints")
            .RequireAuthorization(RequireAdjustmentPermission);

        loyalty.MapPost("/transactions/redeem", RedeemAsync)
            .WithName("RedeemLoyaltyPoints")
            .RequireAuthorization(RequireAdjustmentPermission);

        loyalty.MapPost("/transactions/expire", ExpireAsync)
            .WithName("ExpireLoyaltyPoints")
            .RequireAuthorization(RequireAdjustmentPermission);

        loyalty.MapPost("/transactions/adjust", AdjustAsync)
            .WithName("AdjustLoyaltyPoints")
            .RequireAuthorization(RequireAdjustmentPermission);

        loyalty.MapPost("/transactions/{transactionId:guid}/reverse", ReverseAsync)
            .WithName("ReverseLoyaltyTransaction")
            .RequireAuthorization(RequireAdjustmentPermission);

        return endpoints;
    }

    private static void RequireAdjustmentPermission(
        Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder policy)
    {
        policy.RequireClaim("permission", LoyaltyPermissionCodes.View);
        policy.RequireClaim("permission", LoyaltyPermissionCodes.Adjust);
    }

    private static Task<IResult> GetOptionsAsync(
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetOptionsAsync(cancellationToken);
            return Results.Ok(LoyaltyOptionsResponse.FromResult(result));
        });

    private static Task<IResult> SearchCustomersAsync(
        string search,
        int? limit,
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.SearchCustomersAsync(
                search,
                limit ?? 20,
                cancellationToken);
            return Results.Ok(result.Select(LoyaltyCustomerOptionResponse.FromResult));
        });

    private static Task<IResult> GetAccountAsync(
        Guid customerId,
        int? page,
        int? pageSize,
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetAccountAsync(
                customerId,
                page ?? 1,
                pageSize ?? 25,
                cancellationToken);
            return Results.Ok(LoyaltyAccountDetailResponse.FromResult(result));
        });

    private static Task<IResult> GetTransactionsAsync(
        int? page,
        int? pageSize,
        Guid? customerId,
        Guid? branchId,
        string? transactionType,
        string? search,
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetTransactionsAsync(
                page ?? 1,
                pageSize ?? 25,
                customerId,
                branchId,
                transactionType,
                search,
                cancellationToken);
            return Results.Ok(LoyaltyTransactionListResponse.FromResult(result));
        });

    private static Task<IResult> EarnAsync(
        EarnLoyaltyPointsRequest request,
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.EarnAsync(request.ToCommand(), cancellationToken);
            return Results.Created(
                $"/api/loyalty/transactions/{result.Id}",
                LoyaltyTransactionResponse.FromResult(result));
        });

    private static Task<IResult> RedeemAsync(
        RedeemLoyaltyPointsRequest request,
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.RedeemAsync(request.ToCommand(), cancellationToken);
            return Results.Created(
                $"/api/loyalty/transactions/{result.Id}",
                LoyaltyTransactionResponse.FromResult(result));
        });

    private static Task<IResult> ExpireAsync(
        ExpireLoyaltyPointsRequest request,
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.ExpireAsync(request.ToCommand(), cancellationToken);
            return Results.Created(
                $"/api/loyalty/transactions/{result.Id}",
                LoyaltyTransactionResponse.FromResult(result));
        });

    private static Task<IResult> AdjustAsync(
        AdjustLoyaltyPointsRequest request,
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.AdjustAsync(request.ToCommand(), cancellationToken);
            return Results.Created(
                $"/api/loyalty/transactions/{result.Id}",
                LoyaltyTransactionResponse.FromResult(result));
        });

    private static Task<IResult> ReverseAsync(
        Guid transactionId,
        ReverseLoyaltyTransactionRequest request,
        ILoyaltyManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.ReverseAsync(
                request.ToCommand(transactionId),
                cancellationToken);
            return Results.Created(
                $"/api/loyalty/transactions/{result.Id}",
                LoyaltyTransactionResponse.FromResult(result));
        });

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (LoyaltyValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (LoyaltyNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Record not found",
                detail: exception.Message);
        }
        catch (LoyaltyConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Record changed",
                detail: exception.Message);
        }
        catch (LoyaltyConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Loyalty conflict",
                detail: exception.Message);
        }
        catch (LoyaltyAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
