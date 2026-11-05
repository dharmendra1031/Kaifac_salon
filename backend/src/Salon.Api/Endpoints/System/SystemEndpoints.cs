using Salon.Application.Abstractions;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Api.Endpoints.System;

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

        endpoints.MapGet("/api/context/branding", GetCurrentBrandingAsync)
            .WithName("GetCurrentBranding")
            .WithTags("System")
            .RequireAuthorization();

        return endpoints;
    }

    private static async Task<IResult> GetHealthAsync(
        SalonDbContext dbContext,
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
        SalonDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var normalizedCode = salonCode?.Trim().ToUpperInvariant();

        var query = dbContext.Salons
            .AsNoTracking()
            .Where(salon => salon.IsActive && salon.DeletedAtUtc == null);

        if (!string.IsNullOrWhiteSpace(normalizedCode))
        {
            query = query.Where(salon => salon.Code == normalizedCode);
        }

        var branding = await query
            .OrderBy(salon => salon.Id)
            .Select(salon => new
            {
                salonId = salon.Id,
                salonCode = salon.Code,
                salonName = salon.Name,
                logoUrl = salon.LogoUrl,
                businessPhone = salon.BusinessPhone,
                businessEmail = salon.BusinessEmail
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (branding is null)
        {
            return Results.NotFound(new
            {
                title = "Branding not found",
                detail = string.IsNullOrWhiteSpace(normalizedCode)
                    ? "No active salon branding exists. Complete the one-time salon setup first."
                    : $"No active salon branding exists for code {normalizedCode}."
            });
        }

        return Results.Ok(new
        {
            branding.salonId,
            branding.salonCode,
            branding.salonName,
            branding.logoUrl,
            branding.businessPhone,
            branding.businessEmail
        });
    }

    private static IResult GetCurrentContext(ICurrentUserContext context) =>
        Results.Ok(new
        {
            context.UserId,
            context.BranchId,
            context.IsAuthenticated
        });

    private static async Task<IResult> GetCurrentBrandingAsync(
        ICurrentUserContext context,
        SalonDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (context.SalonId is not long salonId)
            return Results.Unauthorized();

        var branding = await dbContext.Salons.AsNoTracking()
            .Where(salon => salon.Id == salonId && salon.IsActive && salon.DeletedAtUtc == null)
            .Select(salon => new
            {
                salonCode = salon.Code,
                salonName = salon.Name,
                logoUrl = salon.LogoUrl,
                businessPhone = salon.BusinessPhone,
                businessEmail = salon.BusinessEmail
            })
            .FirstOrDefaultAsync(cancellationToken);

        return branding is null ? Results.NotFound() : Results.Ok(branding);
    }
}
