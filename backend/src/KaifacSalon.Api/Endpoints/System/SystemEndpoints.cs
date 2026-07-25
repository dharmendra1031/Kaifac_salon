using KaifacSalon.Application.Abstractions;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Api.Endpoints.System;

public static class SystemEndpoints
{
    public static IEndpointRouteBuilder MapSystemEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", GetHealthAsync)
            .WithName("GetHealth")
            .WithTags("System");

        endpoints.MapGet("/health/live", () => Results.Ok(new
            {
                status = "healthy",
                timestampUtc = DateTime.UtcNow
            }))
            .WithName("GetLiveness")
            .WithTags("System");

        endpoints.MapGet("/health/ready", GetHealthAsync)
            .WithName("GetReadiness")
            .WithTags("System");

        endpoints.MapGet("/api/context", GetCurrentContext)
            .WithName("GetCurrentContext")
            .WithTags("System")
            .RequireAuthorization();

        return endpoints;
    }

    private static async Task<IResult> GetHealthAsync(
        KaifacSalonDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var databaseAvailable = await dbContext.Database.CanConnectAsync(cancellationToken);
        var response = new
        {
            status = databaseAvailable ? "healthy" : "degraded",
            database = databaseAvailable ? "sqlserver-connected" : "sqlserver-unavailable",
            timestampUtc = DateTime.UtcNow
        };
        return databaseAvailable
            ? Results.Ok(response)
            : Results.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    private static IResult GetCurrentContext(ICurrentUserContext context) =>
        Results.Ok(new
        {
            context.UserId,
            context.BranchId,
            context.IsAuthenticated
        });
}
