using KaifacSalon.Application.Features.CustomerApp;

namespace KaifacSalon.Api.Endpoints.CustomerApp;

public static class CustomerLoyaltyEndpoints
{
    public static IEndpointRouteBuilder MapCustomerLoyaltyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customer-app/loyalty")
            .WithTags("Customer App")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));
        group.MapGet("/", async (ICustomerLoyaltyService service, CancellationToken token) =>
            Results.Ok(await service.GetSummaryAsync(token)));
        group.MapGet("/transactions", async (
            int? page, int? pageSize, ICustomerLoyaltyService service, CancellationToken token) =>
        {
            try
            {
                return Results.Ok(await service.GetTransactionsAsync(page ?? 1, pageSize ?? 20, token));
            }
            catch (CustomerBookingValidationException exception)
            {
                return Results.ValidationProblem(exception.Errors.ToDictionary(
                    pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
            }
        });
        return endpoints;
    }
}
