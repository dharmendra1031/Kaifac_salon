using Microsoft.AspNetCore.Diagnostics;
using Salon.Application.Features.Pos;

namespace Salon.Api.ErrorHandling;

public sealed class PosExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        IResult? result = exception switch
        {
            PosAuthenticationException => Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required"),
            PosAuthorizationException => Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Permission denied"),
            PosNotFoundException notFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Not found",
                detail: notFound.Message),
            PosValidationException validation => Results.ValidationProblem(
                validation.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase)),
            PosConcurrencyException concurrency => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "POS record changed",
                detail: concurrency.Message),
            PosConflictException conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflict",
                detail: conflict.Message),
            _ => null
        };

        if (result is null) return false;
        await result.ExecuteAsync(httpContext);
        return true;
    }
}
