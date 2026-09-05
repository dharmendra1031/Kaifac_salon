using Salon.Application.Features.Administration;

namespace Salon.Api.Endpoints.Administration;

public static class AdministrationModuleEndpoints
{
    public static IEndpointRouteBuilder MapAdministrationModuleEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/administration/modules")
            .WithTags("Administration")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AdministrationModulePermissionCodes.Manage));

        group.MapGet("/", GetModulesAsync)
            .WithName("GetAdministrationModules");
        group.MapPut("/", UpdateModulesAsync)
            .WithName("UpdateAdministrationModules");

        return endpoints;
    }

    private static Task<IResult> GetModulesAsync(
        IAdministrationModuleManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(await service.GetModulesAsync(cancellationToken)));

    private static Task<IResult> UpdateModulesAsync(
        UpdateAdministrationModulesRequest request,
        IAdministrationModuleManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateModulesAsync(request.ToCommand(), cancellationToken)));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (AdministrationValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value,
                StringComparer.OrdinalIgnoreCase));
        }
        catch (AdministrationConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Administration record changed",
                detail: exception.Message);
        }
        catch (AdministrationConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Administration conflict",
                detail: exception.Message);
        }
        catch (AdministrationAuthorizationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Administration access denied",
                detail: exception.Message);
        }
        catch (AdministrationAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}

public sealed record AdministrationModuleRequest(
    long ModuleId,
    bool IsEnabled,
    long VersionNumber)
{
    public AdministrationModuleInput ToInput() => new(ModuleId, IsEnabled, VersionNumber);
}

public sealed record UpdateAdministrationModulesRequest(
    IReadOnlyCollection<AdministrationModuleRequest?>? Modules)
{
    public UpdateAdministrationModulesCommand ToCommand() => new(
        (Modules ?? Array.Empty<AdministrationModuleRequest?>())
            .Select(item => item?.ToInput() ?? new AdministrationModuleInput(0, false, 0))
            .ToArray());
}
