using Salon.Application.Features.Pos;

namespace Salon.Api.Endpoints.Pos;

public static class PosHeldBillEndpoints
{
    public static IEndpointRouteBuilder MapPosHeldBillEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var heldBills = endpoints.MapGroup("/api/pos/held-bills")
            .WithTags("POS Held Bills")
            .RequireAuthorization();

        heldBills.MapGet("/", GetHeldBillsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));
        heldBills.MapDelete("/active-branch", DiscardActiveBranchHeldBillsAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.Void);
            });
        heldBills.MapPost("/", CreateHeldBillAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.CreateSale);
            });
        heldBills.MapPut("/{id:long}", UpdateHeldBillAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.CreateSale);
            });
        heldBills.MapPost("/{id:long}/restore", RestoreHeldBillAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.CreateSale);
            });
        heldBills.MapDelete("/{id:long}", DiscardHeldBillAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.CreateSale);
            });

        return endpoints;
    }

    private static async Task<IResult> GetHeldBillsAsync(
        long? branchId,
        IPosManagementService service,
        CancellationToken token)
    {
        if (branchId is null || branchId <= 0)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["branchId"] = ["A valid branch ID is required."]
            });

        return Results.Ok(await service.GetHeldBillsAsync(branchId.Value, token));
    }

    private static async Task<IResult> DiscardActiveBranchHeldBillsAsync(
        long? branchId, IPosManagementService service, CancellationToken token)
    {
        if (branchId is null || branchId <= 0)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["branchId"] = ["A valid active branch is required."]
            });
        return Results.Ok(new
        {
            discardedCount = await service.DiscardActiveBranchHeldBillsAsync(branchId.Value, token)
        });
    }

    private static async Task<IResult> CreateHeldBillAsync(
        CreatePosHeldBillRequest request,
        IPosManagementService service,
        CancellationToken token)
    {
        var result = await service.CreateHeldBillAsync(request.ToCommand(), token);
        return Results.Json(result, statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> UpdateHeldBillAsync(
        long id,
        UpdatePosHeldBillRequest request,
        IPosManagementService service,
        CancellationToken token) =>
        Results.Ok(await service.UpdateHeldBillAsync(request.ToCommand(id), token));

    private static async Task<IResult> RestoreHeldBillAsync(
        long id,
        IPosManagementService service,
        CancellationToken token) =>
        Results.Ok(await service.RestoreHeldBillAsync(id, token));

    private static async Task<IResult> DiscardHeldBillAsync(
        long id,
        long? versionNumber,
        IPosManagementService service,
        CancellationToken token)
    {
        if (versionNumber is null || versionNumber < 1)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["versionNumber"] = ["A valid held bill version is required."]
            });
        }

        await service.DiscardHeldBillAsync(new DiscardPosHeldBillCommand(id, versionNumber.Value), token);
        return Results.NoContent();
    }
}
