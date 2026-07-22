using Microsoft.AspNetCore.Diagnostics;

namespace KaifacSalon.Api.ErrorHandling;

public sealed class BadRequestExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        await Results
            .Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request parameters",
                detail: FriendlyDetail(badRequest.Message)
            )
            .ExecuteAsync(httpContext);
        return true;
    }

    private static string FriendlyDetail(string message) =>
        message.Contains("was not provided", StringComparison.OrdinalIgnoreCase)
            ? "One or more required request parameters were not provided."
            : "One or more request parameters could not be parsed.";
}
