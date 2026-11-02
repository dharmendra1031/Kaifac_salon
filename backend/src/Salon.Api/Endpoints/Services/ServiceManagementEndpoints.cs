using Salon.Application.Features.Services;

namespace Salon.Api.Endpoints.Services;

public static class ServiceManagementEndpoints
{
    public static IEndpointRouteBuilder MapServiceManagementEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var categories = endpoints
            .MapGroup("/api/service-categories")
            .WithTags("Service Categories")
            .RequireAuthorization();

        categories.MapGet("/", GetCategoriesAsync)
            .WithName("GetServiceCategories")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", ServicePermissionCodes.View));

        categories.MapPost("/", CreateCategoryAsync)
            .WithName("CreateServiceCategory")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        categories.MapPut("/{id:long}", UpdateCategoryAsync)
            .WithName("UpdateServiceCategory")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        categories.MapPatch("/{id:long}/status", ChangeCategoryStatusAsync)
            .WithName("ChangeServiceCategoryStatus")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        var services = endpoints
            .MapGroup("/api/services")
            .WithTags("Services")
            .RequireAuthorization();

        services.MapGet("/", GetServicesAsync)
            .WithName("GetServices")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", ServicePermissionCodes.View));

        services.MapGet("/{id:long}", GetServiceAsync)
            .WithName("GetService")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", ServicePermissionCodes.View));

        services.MapPost("/", CreateServiceAsync)
            .WithName("CreateService")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        services.MapPut("/{id:long}", UpdateServiceAsync)
            .WithName("UpdateService")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        services.MapPatch("/{id:long}/branch-price", UpdateCurrentBranchPriceAsync)
            .WithName("UpdateCurrentBranchServicePrice")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        services.MapPatch("/{id:long}/status", ChangeServiceStatusAsync)
            .WithName("ChangeServiceStatus")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        return endpoints;
    }

    private static Task<IResult> GetCategoriesAsync(
        bool? includeInactive,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.GetCategoriesAsync(
                includeInactive ?? false,
                cancellationToken);

            return Results.Ok(result.Select(ServiceCategoryResponse.FromResult));
        });

    private static Task<IResult> CreateCategoryAsync(
        CreateServiceCategoryRequest request,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.CreateCategoryAsync(
                request.ToCommand(),
                cancellationToken);

            return Results.Json(
                ServiceCategoryResponse.FromResult(result),
                statusCode: StatusCodes.Status201Created);
        });

    private static Task<IResult> UpdateCategoryAsync(
        long id,
        UpdateServiceCategoryRequest request,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.UpdateCategoryAsync(
                request.ToCommand(id),
                cancellationToken);

            return Results.Ok(ServiceCategoryResponse.FromResult(result));
        });

    private static Task<IResult> ChangeCategoryStatusAsync(
        long id,
        ChangeServiceStatusRequest request,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.ChangeCategoryStatusAsync(
                new ChangeServiceCategoryStatusCommand(
                    id,
                    request.IsActive,
                    request.VersionNumber),
                cancellationToken);

            return Results.Ok(ServiceCategoryResponse.FromResult(result));
        });

    private static Task<IResult> GetServicesAsync(
        long? branchId,
        long? categoryId,
        bool? includeInactive,
        string? search,
        int? page,
        int? pageSize,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.GetServicesAsync(
                branchId,
                categoryId,
                includeInactive ?? false,
                search,
                page ?? 1,
                pageSize ?? 20,
                cancellationToken);

            return Results.Ok(ServiceListResponse.FromResult(result));
        });

    private static Task<IResult> GetServiceAsync(
        long id,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.GetServiceAsync(
                id,
                cancellationToken);

            return Results.Ok(SalonServiceResponse.FromResult(result));
        });

    private static Task<IResult> CreateServiceAsync(
        CreateSalonServiceRequest request,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.CreateServiceAsync(
                request.ToCommand(),
                cancellationToken);

            return Results.Json(
                SalonServiceResponse.FromResult(result),
                statusCode: StatusCodes.Status201Created);
        });

    private static Task<IResult> UpdateServiceAsync(
        long id,
        UpdateSalonServiceRequest request,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.UpdateServiceAsync(
                request.ToCommand(id),
                cancellationToken);

            return Results.Ok(SalonServiceResponse.FromResult(result));
        });

    private static Task<IResult> UpdateCurrentBranchPriceAsync(
        long id,
        UpdateCurrentBranchServicePriceRequest request,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.UpdateCurrentBranchPriceAsync(
                new UpdateCurrentBranchServicePriceCommand(id, request.Price, request.VersionNumber),
                cancellationToken);

            return Results.Ok(SalonServiceResponse.FromResult(result));
        });

    private static Task<IResult> ChangeServiceStatusAsync(
        long id,
        ChangeServiceStatusRequest request,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.ChangeServiceStatusAsync(
                new ChangeSalonServiceStatusCommand(
                    id,
                    request.IsActive,
                    request.VersionNumber),
                cancellationToken);

            return Results.Ok(SalonServiceResponse.FromResult(result));
        });

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (ServiceManagementValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (ServiceManagementNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Record not found",
                detail: exception.Message);
        }
        catch (ServiceManagementConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Record changed",
                detail: exception.Message);
        }
        catch (ServiceManagementConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Service management conflict",
                detail: exception.Message);
        }
        catch (ServiceManagementAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
