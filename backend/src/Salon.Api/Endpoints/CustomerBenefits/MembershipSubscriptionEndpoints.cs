using Salon.Application.Features.CustomerBenefits;

namespace Salon.Api.Endpoints.CustomerBenefits;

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

        subscriptions.MapGet("/{id:long}", GetSubscriptionAsync)
            .WithName("GetMembershipSubscription")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", MembershipPermissionCodes.View));

        // Membership purchase/renewal is a financial sale. The Admin API must not create
        // a paid entitlement without an invoice/payment trail; stale clients get an explicit
        // conflict and operators complete the sale through the authoritative POS checkout.
        subscriptions.MapPost("/", DirectSaleRequiresPos)
            .WithName("CreateMembershipSubscription")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", MembershipPermissionCodes.View);
                policy.RequireClaim("permission", MembershipPermissionCodes.Manage);
            });

        subscriptions.MapPost("/{id:long}/renew", DirectRenewalRequiresPos)
            .WithName("RenewMembershipSubscription")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", MembershipPermissionCodes.View);
                policy.RequireClaim("permission", MembershipPermissionCodes.Manage);
            });

        subscriptions.MapPatch("/{id:long}/cancel", CancelSubscriptionAsync)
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
        long? branchId,
        long? customerId,
        long? membershipPlanId,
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
        long id,
        IMembershipSubscriptionManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetSubscriptionAsync(id, cancellationToken);
            return Results.Ok(MembershipSubscriptionResponse.FromResult(result));
        });

    private static IResult DirectSaleRequiresPos() =>
        Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "POS checkout required",
            detail: "Membership purchases must be completed through POS checkout so the subscription is linked to an invoice and payment.");

    private static IResult DirectRenewalRequiresPos(long id) =>
        Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "POS checkout required",
            detail: $"Membership subscription {id} must be renewed through POS checkout so the renewal is linked to an invoice and payment.");

    private static Task<IResult> CancelSubscriptionAsync(
        long id,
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
