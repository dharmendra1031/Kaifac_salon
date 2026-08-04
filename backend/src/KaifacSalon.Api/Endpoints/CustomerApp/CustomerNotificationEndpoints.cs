using KaifacSalon.Application.Features.CustomerApp;

namespace KaifacSalon.Api.Endpoints.CustomerApp;

public static class CustomerNotificationEndpoints
{
    public static IEndpointRouteBuilder MapCustomerNotificationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customer-app")
            .WithTags("Customer App")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));
        group.MapGet("/notifications", async (
            int? page, int? pageSize, ICustomerNotificationService service, CancellationToken token) =>
            await ExecuteAsync(async () => Results.Ok(
                await service.GetNotificationsAsync(page ?? 1, pageSize ?? 20, token))));
        group.MapPost("/notifications/{id:guid}/read", async (
            Guid id, ICustomerNotificationService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                await service.MarkReadAsync(id, token);
                return Results.NoContent();
            }));
        group.MapPost("/notifications/read-all", async (
            ICustomerNotificationService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                await service.MarkAllReadAsync(token);
                return Results.NoContent();
            }));
        group.MapPut("/devices/{installationId}", async (
            string installationId, RegisterCustomerDeviceRequest request,
            ICustomerNotificationService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                await service.RegisterDeviceAsync(new RegisterCustomerDeviceCommand(
                    installationId, request.Platform, request.PushToken, request.AppVersion), token);
                return Results.NoContent();
            }));
        group.MapDelete("/devices/{installationId}", async (
            string installationId, ICustomerNotificationService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                await service.RemoveDeviceAsync(installationId, token);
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
            return Results.Problem(statusCode: 404, title: "Notification not found", detail: exception.Message);
        }
    }
}

public sealed record RegisterCustomerDeviceRequest(
    string Platform,
    string PushToken,
    string? AppVersion);
