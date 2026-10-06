using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Pos;
using Salon.Infrastructure.Features.Configuration;
using Salon.Infrastructure.Persistence;

namespace Salon.Api.Endpoints.Pos;

/// <summary>
/// POS checkout ke liye checked-in/in-service appointments ko real pagination ke saath expose karta hai.
/// Legacy endpoint ko break kiye bina frontend ko 100-row truncation se bachata hai.
/// </summary>
public static class PosAppointmentPagingEndpoints
{
    public static IEndpointRouteBuilder MapPosAppointmentPagingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var pos = endpoints.MapGroup("/api/pos")
            .WithTags("POS")
            .RequireAuthorization();

        pos.MapGet("/appointment-pages", GetAppointmentsPageAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", PosPermissionCodes.View));

        return endpoints;
    }

    private static Task<IResult> GetAppointmentsPageAsync(
        long? branchId,
        DateOnly? date,
        int? page,
        int? pageSize,
        SalonDbContext dbContext,
        PosAccessService accessService,
        CancellationToken token)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (branchId is null || branchId == 0)
            errors["branchId"] = ["A valid branch ID is required."];
        if (date is null)
            errors["date"] = ["A business date is required."];
        if (page is <= 0)
            errors["page"] = ["Page must be greater than zero."];
        if (pageSize is <= 0 or > 100)
            errors["pageSize"] = ["Page size must be between 1 and 100."];
        if (errors.Count > 0)
            return Task.FromResult<IResult>(Results.ValidationProblem(errors));

        return ExecuteAsync(async () =>
        {
            var scope = accessService.GetScope();
            var access = await accessService.GetAccessAsync(scope, token);
            PosAccessService.EnsureReadable(access, branchId!.Value);

            var features = await BranchFeaturePolicyReader.ReadAsync(
                dbContext,
                scope.SalonId,
                branchId.Value,
                token);
            if (!features.AppointmentsEnabled)
                throw new PosConflictException("Appointments are disabled for this branch.");

            var pageNumber = page ?? 1;
            var take = pageSize ?? 100;

            var baseQuery = dbContext.Appointments
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.BranchId == branchId.Value &&
                    item.LocalAppointmentDate == date!.Value &&
                    item.DeletedAtUtc == null &&
                    (item.Status == AppointmentStatuses.CheckedIn ||
                     item.Status == AppointmentStatuses.InService));

            var totalCount = await baseQuery.CountAsync(token);
            var rows = await baseQuery
                .AsSplitQuery()
                .Include(item => item.Branch)
                .Include(item => item.Customer)
                .Include(item => item.Services.Where(service =>
                    service.DeletedAtUtc == null &&
                    service.Status != AppointmentServiceStatuses.Cancelled))
                    .ThenInclude(service => service.Employees.Where(employee => employee.DeletedAtUtc == null))
                        .ThenInclude(employee => employee.Employee)
                .OrderBy(item => item.LocalStartTimeSnapshot)
                .ThenBy(item => item.AppointmentNumber)
                .Skip((pageNumber - 1) * take)
                .Take(take)
                .ToListAsync(token);

            var items = rows.Select(item => new
            {
                item.Id,
                item.AppointmentNumber,
                item.BranchId,
                BranchCode = item.Branch.Code,
                BranchName = item.Branch.Name,
                item.CustomerId,
                CustomerDisplayName = item.Customer?.FullName ?? item.GuestName ?? "Walk-in customer",
                CustomerMobile = item.Customer?.MobileNormalized ?? item.GuestMobileNormalized,
                item.Source,
                item.Status,
                item.LocalAppointmentDate,
                LocalStartTime = item.LocalStartTimeSnapshot,
                LocalEndTime = item.LocalEndTimeSnapshot,
                item.StartAtUtc,
                item.EndAtUtc,
                ServiceCount = item.Services.Count,
                EmployeeNames = item.Services
                    .SelectMany(service => service.Employees)
                    .Select(employee => employee.Employee.NameEnglish)
                    .Distinct()
                    .OrderBy(name => name)
                    .ToArray(),
                item.VersionNumber
            }).ToArray();

            var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)take);
            return Results.Ok(new
            {
                Items = items,
                Page = pageNumber,
                PageSize = take,
                TotalCount = totalCount,
                TotalPages = totalPages
            });
        });
    }

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (PosAuthenticationException)
        {
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication required");
        }
        catch (PosAuthorizationException)
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Permission denied");
        }
        catch (PosNotFoundException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found", detail: exception.Message);
        }
        catch (PosValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (PosConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: exception.Message);
        }
    }
}
