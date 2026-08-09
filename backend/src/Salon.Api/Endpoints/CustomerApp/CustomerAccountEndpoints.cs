using Salon.Application.Features.CustomerApp;

namespace Salon.Api.Endpoints.CustomerApp;

public static class CustomerAccountEndpoints
{
    public static IEndpointRouteBuilder MapCustomerAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        CustomerSignupOtpOutboxProcessor.Start(endpoints.ServiceProvider);

        var reset = endpoints.MapGroup("/api/customer-app/password-reset").WithTags("Customer App");
        reset.MapPost("/request", async (
            RequestCustomerPasswordResetCommand request, ICustomerAccountService service,
            CancellationToken token) => Results.Accepted(value:
                await service.RequestPasswordResetAsync(request, token)));
        reset.MapPost("/verify", async (
            VerifyCustomerPasswordResetCommand request, ICustomerAccountService service,
            CancellationToken token) => await ExecuteAsync(async () =>
                Results.Ok(await service.VerifyPasswordResetAsync(request, token))));
        reset.MapPost("/complete", async (
            CompleteCustomerPasswordResetCommand request, ICustomerAccountService service,
            CancellationToken token) => await ExecuteAsync(async () =>
            {
                await service.CompletePasswordResetAsync(request, token);
                return Results.NoContent();
            }));

        var account = endpoints.MapGroup("/api/customer-app")
            .WithTags("Customer App")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));
        account.MapPost("/password/change", async (
            ChangeCustomerPasswordCommand request, ICustomerAccountService service,
            CancellationToken token) => await ExecuteAsync(async () =>
            {
                await service.ChangePasswordAsync(request, token);
                return Results.NoContent();
            }));
        account.MapPost("/account/deactivate", async (
            DeactivateCustomerAccountCommand request, ICustomerAccountService service,
            CancellationToken token) => await ExecuteAsync(async () =>
            {
                await service.DeactivateAsync(request, token);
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
        catch (CustomerAccountCredentialException exception)
        {
            return Results.Problem(statusCode: 401, title: "Invalid credential", detail: exception.Message);
        }
        catch (CustomerBookingConflictException exception)
        {
            return Results.Problem(statusCode: 409, title: "Account conflict", detail: exception.Message);
        }
    }
}
