using Salon.Application.Features.ServicePackages;
using Salon.Application.Features.Services;

namespace Salon.Api.Endpoints.ServicePackages;

public static class ServicePackageEndpoints
{
    public static IEndpointRouteBuilder MapServicePackageEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var packages = endpoints
            .MapGroup("/api/service-packages")
            .WithTags("Service Packages")
            .RequireAuthorization();

        packages.MapGet("/options", GetOptionsAsync)
            .WithName("GetServicePackageOptions")
            .RequireAuthorization(policy =>
                policy.RequireAssertion(context =>
                    context.User.HasClaim("permission", "packages.view") ||
                    context.User.HasClaim("permission", ServicePermissionCodes.View)));

        packages.MapGet("/", GetPackagesAsync)
            .WithName("GetServicePackages")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", "packages.view"));

        packages.MapGet("/{id:long}", GetPackageAsync)
            .WithName("GetServicePackage")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", "packages.view"));

        packages.MapPost("/", CreatePackageAsync)
            .WithName("CreateServicePackage")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", "packages.view");
                policy.RequireClaim("permission", "packages.manage");
            });

        packages.MapPut("/{id:long}", UpdatePackageAsync)
            .WithName("UpdateServicePackage")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", "packages.view");
                policy.RequireClaim("permission", "packages.manage");
            });

        packages.MapPatch("/{id:long}/status", ChangePackageStatusAsync)
            .WithName("ChangeServicePackageStatus")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", "packages.view");
                policy.RequireClaim("permission", "packages.manage");
            });

        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(
        IServicePackageManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetOptionsAsync(cancellationToken);
            return Results.Ok(ServicePackageOptionsResponse.FromResult(result));
        });

    private static Task<IResult> GetPackagesAsync(
        long? branchId,
        bool? includeInactive,
        string? search,
        IServicePackageManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetPackagesAsync(
                branchId,
                includeInactive ?? false,
                search,
                cancellationToken);
            return Results.Ok(ServicePackageListResponse.FromResult(result));
        });

    private static Task<IResult> GetPackageAsync(
        long id,
        IServicePackageManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.GetPackageAsync(id, cancellationToken);
            return Results.Ok(ServicePackageResponse.FromResult(result));
        });

    private static Task<IResult> CreatePackageAsync(
        CreateServicePackageRequest request,
        IServicePackageManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreatePackageAsync(
                request.ToCommand(),
                cancellationToken);
            return Results.Created(
                $"/api/service-packages/{result.Id}",
                ServicePackageResponse.FromResult(result));
        });

    private static Task<IResult> UpdatePackageAsync(
        long id,
        UpdateServicePackageRequest request,
        IServicePackageManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.UpdatePackageAsync(
                request.ToCommand(id),
                cancellationToken);
            return Results.Ok(ServicePackageResponse.FromResult(result));
        });

    private static Task<IResult> ChangePackageStatusAsync(
        long id,
        ChangeServicePackageStatusRequest request,
        IServicePackageManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.ChangePackageStatusAsync(
                new ChangeServicePackageStatusCommand(
                    id,
                    request.IsActive,
                    request.VersionNumber),
                cancellationToken);
            return Results.Ok(ServicePackageResponse.FromResult(result));
        });

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (ServicePackageValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (ServicePackageNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Record not found",
                detail: exception.Message);
        }
        catch (ServicePackageConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Record changed",
                detail: exception.Message);
        }
        catch (ServicePackageConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Service package conflict",
                detail: exception.Message);
        }
        catch (ServicePackageAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
