using KaifacSalon.Application.Features.CustomerBenefits;

namespace KaifacSalon.Api.Endpoints.CustomerBenefits;

public static class MembershipSubscriptionEndpoints
{
    public static IEndpointRouteBuilder MapMembershipSubscriptionEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var subscriptions = endpoints
            .MapGroup("/api/membership-subscriptions")
            .WithTags("Membership Subscriptions")
            .RequireAuthorization();

        subscriptions.MapGet("/options", GetOptionsAsync)
            .WithName("GetMembershipSubscriptionOptions")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", MembershipPermissionCodes.View));

        subscriptions.MapGet("/customers", SearchCustomersAsync)
            .WithName("SearchMembershipSubscriptionCustomers")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", MembershipPermissionCodes.View));

        subscriptions.MapGet("/", GetSubscriptionsAsync)
            .WithName("GetMembershipSubscriptions")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", MembershipPermissionCodes.View));

        subscriptions.MapGet("/{id:guid}", GetSubscriptionAsync)
            .WithName("GetMembershipSubscription")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", MembershipPermissionCodes.View));

        subscriptions.MapPost("/", CreateSubscriptionAsync)
            .WithName("CreateMembershipSubscription")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", MembershipPermissionCodes.View);
                policy.RequireClaim("permission", MembershipPermissionCodes.Manage);
            });

        subscriptions.MapPost("/{id:guid}/renew", RenewSubscriptionAsync)
            .WithName("RenewMembershipSubscription")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", MembershipPermissionCodes.View);
                policy.RequireClaim("permission", MembershipPermissionCodes.Manage);
            });

        subscriptions.MapPatch("/{id:guid}/cancel", CancelSubscriptionAsync)
            .WithName("CancelMembershipSubscription")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", MembershipPermissionCodes.View);
                policy.RequireClaim("permission", MembershipPermissionCodes.Manage);
            });

        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(
        IMembershipSubscriptionManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetOptionsAsync(cancellationToken);
            return Results.Ok(MembershipSubscriptionOptionsResponse.FromResult(result));
        });

    private static Task<IResult> SearchCustomersAsync(
        string search,
        int? limit,
        IMembershipSubscriptionManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.SearchCustomersAsync(
                search,
                limit ?? 20,
                cancellationToken);
            return Results.Ok(
                result.Select(MembershipSubscriptionCustomerOptionResponse.FromResult));
        });

    private static Task<IResult> GetSubscriptionsAsync(
        int? page,
        int? pageSize,
        Guid? branchId,
        Guid? customerId,
        Guid? membershipPlanId,
        string? status,
        string? search,
        IMembershipSubscriptionManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetSubscriptionsAsync(
                page ?? 1,
                pageSize ?? 25,
                branchId,
                customerId,
                membershipPlanId,
                status,
                search,
                cancellationToken);
            return Results.Ok(MembershipSubscriptionListResponse.FromResult(result));
        });

    private static Task<IResult> GetSubscriptionAsync(
        Guid id,
        IMembershipSubscriptionManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetSubscriptionAsync(id, cancellationToken);
            return Results.Ok(MembershipSubscriptionResponse.FromResult(result));
        });

    private static Task<IResult> CreateSubscriptionAsync(
        CreateMembershipSubscriptionRequest request,
        IMembershipSubscriptionManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreateSubscriptionAsync(
                request.ToCommand(),
                cancellationToken);
            return Results.Created(
                $"/api/membership-subscriptions/{result.Id}",
                MembershipSubscriptionResponse.FromResult(result));
        });

    private static Task<IResult> RenewSubscriptionAsync(
        Guid id,
        RenewMembershipSubscriptionRequest request,
        IMembershipSubscriptionManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.RenewSubscriptionAsync(
                request.ToCommand(id),
                cancellationToken);
            return Results.Created(
                $"/api/membership-subscriptions/{result.Id}",
                MembershipSubscriptionResponse.FromResult(result));
        });

    private static Task<IResult> CancelSubscriptionAsync(
        Guid id,
        CancelMembershipSubscriptionRequest request,
        IMembershipSubscriptionManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CancelSubscriptionAsync(
                request.ToCommand(id),
                cancellationToken);
            return Results.Ok(MembershipSubscriptionResponse.FromResult(result));
        });

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (MembershipSubscriptionValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (MembershipSubscriptionNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Record not found",
                detail: exception.Message);
        }
        catch (MembershipSubscriptionConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Record changed",
                detail: exception.Message);
        }
        catch (MembershipSubscriptionConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Membership subscription conflict",
                detail: exception.Message);
        }
        catch (MembershipSubscriptionAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
