using KaifacSalon.Application.Features.CustomerBenefits;

namespace KaifacSalon.Api.Endpoints.CustomerBenefits;

public static class MembershipPlanEndpoints
{
    public static IEndpointRouteBuilder MapMembershipPlanEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var plans = endpoints
            .MapGroup("/api/membership-plans")
            .WithTags("Membership Plans")
            .RequireAuthorization();

        plans.MapGet("/options", GetOptionsAsync)
            .WithName("GetMembershipPlanOptions")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", MembershipPermissionCodes.View));

        plans.MapGet("/", GetPlansAsync)
            .WithName("GetMembershipPlans")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", MembershipPermissionCodes.View));

        plans.MapGet("/{id:guid}", GetPlanAsync)
            .WithName("GetMembershipPlan")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", MembershipPermissionCodes.View));

        plans.MapPost("/", CreatePlanAsync)
            .WithName("CreateMembershipPlan")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", MembershipPermissionCodes.View);
                policy.RequireClaim("permission", MembershipPermissionCodes.Manage);
            });

        plans.MapPut("/{id:guid}", UpdatePlanAsync)
            .WithName("UpdateMembershipPlan")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", MembershipPermissionCodes.View);
                policy.RequireClaim("permission", MembershipPermissionCodes.Manage);
            });

        plans.MapPatch("/{id:guid}/status", ChangePlanStatusAsync)
            .WithName("ChangeMembershipPlanStatus")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", MembershipPermissionCodes.View);
                policy.RequireClaim("permission", MembershipPermissionCodes.Manage);
            });

        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(
        IMembershipPlanManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetOptionsAsync(cancellationToken);
            return Results.Ok(MembershipPlanOptionsResponse.FromResult(result));
        });

    private static Task<IResult> GetPlansAsync(
        Guid? branchId,
        bool? includeInactive,
        string? search,
        IMembershipPlanManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetPlansAsync(
                branchId,
                includeInactive ?? false,
                search,
                cancellationToken);
            return Results.Ok(MembershipPlanListResponse.FromResult(result));
        });

    private static Task<IResult> GetPlanAsync(
        Guid id,
        IMembershipPlanManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetPlanAsync(id, cancellationToken);
            return Results.Ok(MembershipPlanResponse.FromResult(result));
        });

    private static Task<IResult> CreatePlanAsync(
        CreateMembershipPlanRequest request,
        IMembershipPlanManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreatePlanAsync(
                request.ToCommand(),
                cancellationToken);
            return Results.Created(
                $"/api/membership-plans/{result.Id}",
                MembershipPlanResponse.FromResult(result));
        });

    private static Task<IResult> UpdatePlanAsync(
        Guid id,
        UpdateMembershipPlanRequest request,
        IMembershipPlanManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.UpdatePlanAsync(
                request.ToCommand(id),
                cancellationToken);
            return Results.Ok(MembershipPlanResponse.FromResult(result));
        });

    private static Task<IResult> ChangePlanStatusAsync(
        Guid id,
        ChangeMembershipPlanStatusRequest request,
        IMembershipPlanManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.ChangePlanStatusAsync(
                new ChangeMembershipPlanStatusCommand(
                    id,
                    request.IsActive,
                    request.VersionNumber),
                cancellationToken);
            return Results.Ok(MembershipPlanResponse.FromResult(result));
        });

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (MembershipPlanValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (MembershipPlanNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Record not found",
                detail: exception.Message);
        }
        catch (MembershipPlanConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Record changed",
                detail: exception.Message);
        }
        catch (MembershipPlanConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Membership plan conflict",
                detail: exception.Message);
        }
        catch (MembershipPlanAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
