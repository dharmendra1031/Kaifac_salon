using System.Security.Cryptography;
using System.Text;
using Salon.Api.Configuration;
using Salon.Application.Features.InitialSetup;
using Microsoft.Extensions.Options;

namespace Salon.Api.Endpoints.Setup;

public static class InitialSetupEndpoints
{
    private const string SetupKeyHeaderName = "X-Setup-Key";

    public static IEndpointRouteBuilder MapInitialSetupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/setup")
            .WithTags("Initial Setup");

        group.MapGet("/status", GetStatusAsync)
            .WithName("GetInitialSetupStatus")
            .AllowAnonymous()
            .RequireRateLimiting("public-catalog")
            .Produces<InitialSetupStatusResult>(StatusCodes.Status200OK);

        group.MapPost("/initialize", InitializeAsync)
            .WithName("InitializeSalon")
            .AllowAnonymous()
            .RequireRateLimiting("authentication")
            .Accepts<InitializeSalonRequest>("application/json")
            .Produces<InitializeSalonResult>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return endpoints;
    }

    private static async Task<IResult> GetStatusAsync(
        IInitialSetupService initialSetupService,
        CancellationToken cancellationToken)
    {
        var result = await initialSetupService.GetStatusAsync(cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> InitializeAsync(
        HttpRequest httpRequest,
        InitializeSalonRequest request,
        IInitialSetupService initialSetupService,
        IOptions<InitialSetupOptions> setupOptions,
        CancellationToken cancellationToken)
    {
        var status = await initialSetupService.GetStatusAsync(cancellationToken);
        if (status.IsSetupCompleted)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Initial setup already completed",
                detail: "A second salon cannot be created in this deployment.");
        }

        if (!SecretValueValidator.IsConfigured(setupOptions.Value.Key))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Initial setup key is not configured",
                detail: "Configure InitialSetup__Key with a non-placeholder secret of at least 32 characters before running the one-time setup.");
        }

        if (!HasValidSetupKey(httpRequest, setupOptions.Value.Key))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid initial setup key",
                detail: $"Provide the deployment setup key in the '{SetupKeyHeaderName}' header.");
        }

        try
        {
            var result = await initialSetupService.InitializeAsync(
                request.ToCommand(),
                cancellationToken);

            return Results.Created("/api/setup/status", result);
        }
        catch (InitialSetupValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (InitialSetupAlreadyCompletedException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Initial setup already completed",
                detail: exception.Message);
        }
        catch (InitialSetupConfigurationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Initial setup configuration is incomplete",
                detail: exception.Message);
        }
    }

    private static bool HasValidSetupKey(HttpRequest request, string expectedKey)
    {
        if (!request.Headers.TryGetValue(SetupKeyHeaderName, out var headerValues))
        {
            return false;
        }

        var providedKey = headerValues.ToString();
        if (string.IsNullOrWhiteSpace(providedKey))
        {
            return false;
        }

        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey));
        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedKey));
        return CryptographicOperations.FixedTimeEquals(expectedHash, providedHash);
    }
}
