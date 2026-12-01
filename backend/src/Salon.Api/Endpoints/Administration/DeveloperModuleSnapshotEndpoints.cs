using Microsoft.EntityFrameworkCore;
using Salon.Api.Authentication;
using Salon.Application.Features.Administration;
using Salon.Infrastructure.Features.Administration;
using Salon.Infrastructure.Features.Configuration;
using Salon.Infrastructure.Persistence;

namespace Salon.Api.Endpoints.Administration;

public static class DeveloperModuleSnapshotEndpoints
{
    public static void MapDeveloperModuleSnapshot(this IEndpointRouteBuilder endpoints, string? salonCode)
    {
        // No client-provided salon or branch selector; scope is provisioned by the deployment operator.
        var configuredCode = salonCode?.Trim();
        endpoints.MapGet("/api/developer/modules", async (HttpContext context,
            SalonDbContext dbContext, CancellationToken cancellationToken) =>
        {
            context.Response.Headers["Cache-Control"] = "no-store";
            if (string.IsNullOrWhiteSpace(configuredCode) || configuredCode.Length > 100)
                return (IResult)Results.StatusCode(StatusCodes.Status403Forbidden);

            var salons = await dbContext.Set<global::Salon.Domain.Entities.Salon>()
                .AsNoTracking()
                .Where(salon => salon.Code == configuredCode && salon.IsActive && salon.DeletedAtUtc == null)
                .Select(salon => new { salon.Id, salon.Code, salon.Name })
                .Take(2)
                .ToListAsync(cancellationToken);

            if (salons.Count != 1 || !string.Equals(salons[0].Code, configuredCode, StringComparison.Ordinal))
                return (IResult)Results.StatusCode(StatusCodes.Status403Forbidden);

            var scopedSalon = salons[0];
            try
            {
                var modules = await AdministrationModuleManagementService.ReadModuleSnapshotAsync(
                    dbContext, scopedSalon.Id, DateTime.UtcNow, cancellationToken);
                var branches = await dbContext.Branches.AsNoTracking()
                    .Where(branch => branch.SalonId == scopedSalon.Id && branch.IsActive && branch.DeletedAtUtc == null)
                    .OrderBy(branch => branch.Name)
                    .Select(branch => new { branch.Id, branch.Code, branch.Name })
                    .ToListAsync(cancellationToken);

                var resolver = new ModuleAccessResolver(dbContext);
                var branchAccess = new List<DeveloperBranchModuleSnapshot>();
                foreach (var branch in branches)
                {
                    var effectiveCodes = await resolver.GetEnabledModuleCodesAsync(
                        scopedSalon.Id, branch.Id, cancellationToken);
                    branchAccess.Add(new DeveloperBranchModuleSnapshot(
                        branch.Code, branch.Name, effectiveCodes.Order(StringComparer.OrdinalIgnoreCase).ToArray()));
                }

                return Results.Ok(new { salonCode = scopedSalon.Code, salonName = scopedSalon.Name, modules, branchAccess });
            }
            catch (AdministrationConflictException)
            {
                return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                    title: "Module configuration incomplete",
                    detail: "Complete the existing foundation repair before managing modules.");
            }
        }).RequireAuthorization(DeveloperAuthentication.Policy);
    }
}

public sealed record DeveloperBranchModuleSnapshot(string BranchCode, string BranchName, IReadOnlyCollection<string> EnabledModuleCodes);
