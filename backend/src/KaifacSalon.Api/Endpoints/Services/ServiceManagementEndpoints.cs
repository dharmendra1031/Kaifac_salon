using KaifacSalon.Application.Features.Services;

namespace KaifacSalon.Api.Endpoints.Services;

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

        categories.MapPut("/{id:guid}", UpdateCategoryAsync)
            .WithName("UpdateServiceCategory")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        categories.MapPatch("/{id:guid}/status", ChangeCategoryStatusAsync)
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

        services.MapGet("/{id:guid}", GetServiceAsync)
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

        services.MapPut("/{id:guid}", UpdateServiceAsync)
            .WithName("UpdateService")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ServicePermissionCodes.View);
                policy.RequireClaim("permission", ServicePermissionCodes.Manage);
            });

        services.MapPatch("/{id:guid}/status", ChangeServiceStatusAsync)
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
        Guid id,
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
        Guid id,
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
        Guid? categoryId,
        bool? includeInactive,
        string? search,
        IServiceManagementService serviceManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await serviceManagementService.GetServicesAsync(
                categoryId,
                includeInactive ?? false,
                search,
                cancellationToken);

            return Results.Ok(ServiceListResponse.FromResult(result));
        });

    private static Task<IResult> GetServiceAsync(
        Guid id,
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
        Guid id,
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

    private static Task<IResult> ChangeServiceStatusAsync(
        Guid id,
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
