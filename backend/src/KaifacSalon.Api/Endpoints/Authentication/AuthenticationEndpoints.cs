using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Authentication;

namespace KaifacSalon.Api.Endpoints.Authentication;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/auth")
            .WithTags("Authentication");

        group.MapPost("/login", LoginAsync)
            .WithName("OwnerLogin")
            .AllowAnonymous()
            .Accepts<LoginRequest>("application/json")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireRateLimiting("authentication");

        group.MapGet("/me", GetCurrentUserAsync)
            .WithName("GetAuthenticatedOwner")
            .RequireAuthorization()
            .Produces<AuthenticatedUserResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/switch-branch", SwitchBranchAsync)
            .WithName("SwitchAuthenticatedBranch")
            .RequireAuthorization()
            .Accepts<SwitchBranchRequest>("application/json")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return endpoints;
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        HttpResponse httpResponse,
        IAuthenticationService authenticationService,
        CancellationToken cancellationToken)
    {
        httpResponse.Headers["Cache-Control"] = "no-store";
        httpResponse.Headers["Pragma"] = "no-cache";

        try
        {
            var result = await authenticationService.LoginAsync(
                request.ToCommand(),
                cancellationToken);

            return Results.Ok(LoginResponse.FromResult(result));
        }
        catch (AuthenticationValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (InvalidCredentialsException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid login details",
                detail: "The email/phone or password is incorrect.");
        }
        catch (AuthenticationAccountUnavailableException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Account access unavailable",
                detail: exception.Message);
        }
        catch (AuthenticationSetupRequiredException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Initial setup required",
                detail: exception.Message);
        }
        catch (AuthenticationConfigurationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Authentication configuration error",
                detail: exception.Message);
        }
    }

    private static async Task<IResult> GetCurrentUserAsync(
        ICurrentUserContext currentUserContext,
        IAuthenticationService authenticationService,
        CancellationToken cancellationToken)
    {
        if (!currentUserContext.IsAuthenticated ||
            currentUserContext.UserId is not Guid userId)
        {
            return Results.Unauthorized();
        }

        try
        {
            var result = await authenticationService.GetCurrentUserAsync(
                userId,
                currentUserContext.BranchId,
                cancellationToken);

            return Results.Ok(AuthenticatedUserResponse.FromResult(result));
        }
        catch (AuthenticationAccountUnavailableException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Account access unavailable",
                detail: exception.Message);
        }
    }

    private static async Task<IResult> SwitchBranchAsync(
        SwitchBranchRequest request,
        HttpResponse httpResponse,
        ICurrentUserContext currentUserContext,
        IAuthenticationService authenticationService,
        CancellationToken cancellationToken)
    {
        httpResponse.Headers["Cache-Control"] = "no-store";
        httpResponse.Headers["Pragma"] = "no-cache";

        if (!currentUserContext.IsAuthenticated ||
            currentUserContext.UserId is not Guid userId)
        {
            return Results.Unauthorized();
        }

        try
        {
            var result = await authenticationService.SwitchBranchAsync(
                userId,
                request.BranchId,
                cancellationToken);

            return Results.Ok(LoginResponse.FromResult(result));
        }
        catch (AuthenticationValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (AuthenticationAccountUnavailableException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Branch access unavailable",
                detail: exception.Message);
        }
        catch (AuthenticationConfigurationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Authentication configuration error",
                detail: exception.Message);
        }
    }
}
