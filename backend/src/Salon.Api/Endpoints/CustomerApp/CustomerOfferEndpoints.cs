using Salon.Application.Features.CustomerApp;

namespace Salon.Api.Endpoints.CustomerApp;

public static class CustomerOfferEndpoints
{
    public static IEndpointRouteBuilder MapCustomerOfferEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customer-app")
            .WithTags("Customer App")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));
        group.MapGet("/offers", async (
            long branchId, ICustomerOfferService service, CancellationToken token) =>
            await ExecuteAsync(async () => Results.Ok(new
            {
                Items = await service.GetOffersAsync(branchId, token)
            })));
        group.MapPost("/coupons/validate", async (
            ValidateCustomerCouponCommand request, ICustomerOfferService service,
            CancellationToken token) => await ExecuteAsync(async () =>
                Results.Ok(await service.ValidateCouponAsync(request, token))));
        return endpoints;
    }

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> action)
    {
        try { return await action(); }
        catch (CustomerBookingValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (CustomerBookingNotFoundException exception)
        {
            return Results.Problem(statusCode: 404, title: "Offer context not found", detail: exception.Message);
        }
    }
}
