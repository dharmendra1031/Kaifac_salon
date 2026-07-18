using KaifacSalon.Application.Features.Inventory;

namespace KaifacSalon.Api.Endpoints.Inventory;

public static class InventoryWorkspaceOptionsEndpoints
{
    public static IEndpointRouteBuilder MapInventoryWorkspaceOptionsEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/inventory/options", GetOptionsAsync)
            .WithTags("Inventory Management")
            .RequireAuthorization();
        return endpoints;
    }

    private static async Task<IResult> GetOptionsAsync(
        Guid? branchId,
        IInventoryWorkspaceOptionsService service,
        CancellationToken token)
    {
        try
        {
            return Results.Ok(await service.GetOptionsAsync(branchId, token));
        }
        catch (InventoryPurchaseValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value,
                StringComparer.OrdinalIgnoreCase));
        }
        catch (InventoryPurchaseNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Record not found",
                detail: exception.Message);
        }
        catch (InventoryPurchaseConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Inventory workspace conflict",
                detail: exception.Message);
        }
        catch (InventoryPurchaseAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
