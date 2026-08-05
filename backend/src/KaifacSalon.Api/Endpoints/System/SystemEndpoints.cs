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

        endpoints.MapGet("/api/public/branding", GetPublicBrandingAsync)
            .WithName("GetPublicBranding")
            .WithTags("System")
            .RequireRateLimiting("public-catalog");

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

    private static async Task<IResult> GetPublicBrandingAsync(
        string? salonCode,
        KaifacSalonDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var normalizedCode = string.IsNullOrWhiteSpace(salonCode)
            ? "KEIFAC"
            : salonCode.Trim().ToUpperInvariant();

        var branding = await dbContext.Salons
            .AsNoTracking()
            .Where(salon =>
                salon.IsActive &&
                salon.DeletedAtUtc == null &&
                salon.Code == normalizedCode)
            .Select(salon => new
            {
                salonId = salon.Id,
                salonCode = salon.Code,
                salonName = salon.Name,
                logoUrl = salon.LogoUrl,
                businessPhone = salon.BusinessPhone,
                businessEmail = salon.BusinessEmail
            })
            .SingleOrDefaultAsync(cancellationToken);

        return branding is null
            ? Results.NotFound(new
            {
                title = "Branding not found",
                detail = $"No active salon branding exists for code {normalizedCode}."
            })
            : Results.Ok(branding);
    }

    private static IResult GetCurrentContext(ICurrentUserContext context) =>
        Results.Ok(new
        {
            context.UserId,
            context.BranchId,
            context.IsAuthenticated
        });
}
