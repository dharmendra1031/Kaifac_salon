using Salon.Application.Features.CustomerApp;

namespace Salon.Api.Endpoints.CustomerApp;

public static class CustomerPreferenceEndpoints
{
    public static IEndpointRouteBuilder MapCustomerPreferenceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customer-app")
            .WithTags("Customer App")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));
        group.MapPut("/bookings/{appointmentId:long}/review", async (
            long appointmentId, UpsertCustomerReviewRequest request,
            ICustomerPreferenceService service, CancellationToken token) =>
            await ExecuteAsync(async () => Results.Ok(await service.UpsertReviewAsync(
                new UpsertCustomerReviewCommand(appointmentId, request.Rating, request.Comment), token))));
        group.MapGet("/favourites", async (
            string? targetType, ICustomerPreferenceService service, CancellationToken token) =>
            await ExecuteAsync(async () => Results.Ok(new
            {
                Items = await service.GetFavouritesAsync(targetType, token)
            })));
        group.MapPut("/favourites/{targetType}/{targetId:long}", async (
            string targetType, long targetId, ICustomerPreferenceService service, CancellationToken token) =>
            await ExecuteAsync(async () => Results.Ok(
                await service.AddFavouriteAsync(targetType, targetId, token))));
        group.MapDelete("/favourites/{targetType}/{targetId:long}", async (
            string targetType, long targetId, ICustomerPreferenceService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                await service.RemoveFavouriteAsync(targetType, targetId, token);
                return Results.NoContent();
            }));
        group.MapPut("/favourites/{employeeId:long}", async (
            long employeeId, ICustomerPreferenceService service, CancellationToken token) =>
            await ExecuteAsync(async () => Results.Ok(await service.AddFavouriteAsync(
                CustomerFavouriteTargetTypes.Employee, employeeId, token))));
        group.MapDelete("/favourites/{employeeId:long}", async (
            long employeeId, ICustomerPreferenceService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                await service.RemoveFavouriteAsync(CustomerFavouriteTargetTypes.Employee, employeeId, token);
                return Results.NoContent();
            }));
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
            return Results.Problem(statusCode: 404, title: "Customer preference not found", detail: exception.Message);
        }
    }
}

public sealed record UpsertCustomerReviewRequest(int Rating, string? Comment);
