using KaifacSalon.Application.Features.CustomerApp;

namespace KaifacSalon.Api.Endpoints.CustomerApp;

public static class CustomerBenefitEndpoints
{
    public static IEndpointRouteBuilder MapCustomerBenefitEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customer-app")
            .WithTags("Customer App")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));
        group.MapGet("/benefits", async (ICustomerBenefitService service, CancellationToken token) =>
            Results.Ok(await service.GetBenefitsAsync(token)));
        group.MapGet("/memberships", async (ICustomerBenefitService service, CancellationToken token) =>
            Results.Ok(await service.GetMembershipsAsync(token)));
        return endpoints;
    }
}
