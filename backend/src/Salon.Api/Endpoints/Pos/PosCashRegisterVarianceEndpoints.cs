using Salon.Application.Features.Pos;

namespace Salon.Api.Endpoints.Pos;

public static class PosCashRegisterVarianceEndpoints
{
    public static IEndpointRouteBuilder MapPosCashRegisterVarianceEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
                "/api/pos/register/variance/pending",
                GetPendingVariancesAsync)
            .WithTags("POS")
            .WithName("GetPendingPosRegisterVariances")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", PosPermissionCodes.View);
                policy.RequireClaim("permission", PosPermissionCodes.Void);
            });

        return endpoints;
    }

    private static async Task<IResult> GetPendingVariancesAsync(
        long? branchId,
        IPosCashRegisterService service,
        CancellationToken cancellationToken)
    {
        if (branchId is null || branchId <= 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["branchId"] = ["A valid branch ID is required."]
            });
        }

        return Results.Ok(await service.GetPendingVariancesAsync(
            branchId.Value,
            cancellationToken));
    }
}
