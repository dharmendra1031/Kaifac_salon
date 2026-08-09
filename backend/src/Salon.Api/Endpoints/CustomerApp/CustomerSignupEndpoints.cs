using Salon.Api.Endpoints.Authentication;
using Salon.Application.Features.CustomerApp;

namespace Salon.Api.Endpoints.CustomerApp;

public static class CustomerSignupEndpoints
{
    public static IEndpointRouteBuilder MapCustomerSignupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/customer-app/signup")
            .WithTags("Customer App")
            .AllowAnonymous()
            .RequireRateLimiting("authentication");

        group.MapGet("/options", async (
            string? salonCode,
            ICustomerSignupService service,
            CancellationToken token) =>
            Results.Ok(await service.GetOptionsAsync(salonCode, token)));

        group.MapPost("/otp/request", async (
            RequestCustomerSignupOtpCommand request,
            ICustomerSignupService service,
            CancellationToken token) =>
            await ExecuteAsync(async () => Results.Accepted(value: await service.RequestOtpAsync(request, token))));

        group.MapPost("/otp/verify", async (
            VerifyCustomerSignupOtpCommand request,
            ICustomerSignupService service,
            CancellationToken token) =>
            await ExecuteAsync(async () => Results.Ok(await service.VerifyOtpAsync(request, token))));

        group.MapPost("/complete", async (
            CompleteCustomerSignupCommand request,
            ICustomerSignupService service,
            CancellationToken token) =>
            await ExecuteAsync(async () => Results.Ok(LoginResponse.FromResult(await service.CompleteAsync(request, token)))));

        return endpoints;
    }

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (CustomerSignupValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value,
                StringComparer.OrdinalIgnoreCase));
        }
        catch (CustomerSignupCredentialException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid verification credential",
                detail: exception.Message);
        }
        catch (CustomerSignupUnavailableException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Customer signup unavailable",
                detail: exception.Message);
        }
    }
}
