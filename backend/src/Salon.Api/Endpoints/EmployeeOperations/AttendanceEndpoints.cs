using Salon.Application.Features.EmployeeOperations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Api.Endpoints.EmployeeOperations;

public static class AttendanceEndpoints
{
    public static IEndpointRouteBuilder MapAttendanceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/attendance")
            .WithTags("Attendance")
            .RequireAuthorization();
        group
            .MapGet("/options", GetOptionsAsync)
            .RequireAuthorization(p =>
                p.RequireClaim("permission", AttendancePermissionCodes.View)
            );
        group
            .MapGet("/", GetAttendanceAsync)
            .RequireAuthorization(p =>
                p.RequireClaim("permission", AttendancePermissionCodes.View)
            );
        group
            .MapPut("/", SaveAttendanceAsync)
            .RequireAuthorization(p =>
            {
                p.RequireClaim("permission", AttendancePermissionCodes.View);
                p.RequireClaim("permission", AttendancePermissionCodes.Manage);
            });
        group
            .MapGet("/time-off", GetTimeOffAsync)
            .RequireAuthorization(p =>
                p.RequireClaim("permission", AttendancePermissionCodes.View)
            );
        group
            .MapPost("/time-off", CreateTimeOffAsync)
            .RequireAuthorization(p =>
            {
                p.RequireClaim("permission", AttendancePermissionCodes.View);
                p.RequireClaim("permission", AttendancePermissionCodes.Manage);
            });
        group
            .MapPatch("/time-off/{id:long}/decision", DecideTimeOffAsync)
            .RequireAuthorization(p =>
            {
                p.RequireClaim("permission", AttendancePermissionCodes.View);
                p.RequireClaim("permission", AttendancePermissionCodes.Manage);
            });
        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(
        IAttendanceManagementService service,
        CancellationToken token
    ) => Execute(async () => Results.Ok(await service.GetOptionsAsync(token)));

    private static Task<IResult> GetAttendanceAsync(
        long? branchId,
        long? employeeId,
        DateOnly? from,
        DateOnly? to,
        IAttendanceManagementService service,
        CancellationToken token
    ) =>
        Execute(async () =>
            Results.Ok(
                await service.GetAttendanceAsync(
                    branchId,
                    employeeId,
                    from ?? DateOnly.FromDateTime(DateTime.UtcNow),
                    to ?? DateOnly.FromDateTime(DateTime.UtcNow),
                    token
                )
            )
        );

    private static Task<IResult> SaveAttendanceAsync(
        SaveAttendanceRequest r,
        IAttendanceManagementService service,
        CancellationToken token
    ) =>
        Execute(async () =>
            Results.Ok(
                await service.SaveAttendanceAsync(
                    new(
                        r.BranchId,
                        r.EmployeeId,
                        r.Date,
                        r.Status,
                        r.CheckInAtUtc,
                        r.CheckOutAtUtc,
                        r.ScheduledMinutes,
                        r.WorkedMinutes,
                        r.BreakMinutes,
                        r.LateMinutes,
                        r.OvertimeMinutes,
                        r.Notes,
                        r.VersionNumber
                    ),
                    token
                )
            )
        );

    private static Task<IResult> GetTimeOffAsync(
        long? branchId,
        long? employeeId,
        DateOnly? from,
        DateOnly? to,
        IAttendanceManagementService service,
        CancellationToken token
    ) =>
        Execute(async () =>
            Results.Ok(
                await service.GetTimeOffAsync(
                    branchId,
                    employeeId,
                    from ?? DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(-1),
                    to ?? DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(3),
                    token
                )
            )
        );

    private static Task<IResult> CreateTimeOffAsync(
        CreateTimeOffRequest r,
        IAttendanceManagementService service,
        CancellationToken token
    ) =>
        Execute(async () =>
            Results.Json(
                await service.CreateTimeOffAsync(
                    new(
                        r.EmployeeId,
                        r.BranchId,
                        r.StartDate,
                        r.EndDate,
                        r.StartTime,
                        r.EndTime,
                        r.Type,
                        r.Reason
                    ),
                    token
                ),
                statusCode: StatusCodes.Status201Created
            )
        );

    private static Task<IResult> DecideTimeOffAsync(
        long id,
        DecideTimeOffRequest r,
        IAttendanceManagementService service,
        CancellationToken token
    ) =>
        Execute(async () =>
            Results.Ok(await service.DecideTimeOffAsync(id, new(r.Status, r.VersionNumber), token))
        );

    private static async Task<IResult> Execute(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (AttendanceValidationException e)
        {
            return Results.Problem(
                statusCode: 400,
                title: "Attendance validation failed",
                detail: e.Message
            );
        }
        catch (AttendanceNotFoundException e)
        {
            return Results.Problem(statusCode: 404, title: "Record not found", detail: e.Message);
        }
        catch (AttendanceConflictException e)
        {
            return Results.Problem(
                statusCode: 409,
                title: "Attendance conflict",
                detail: e.Message
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            // Request version query ke baad bhi doosra terminal row update kar sakta hai.
            // EF concurrency token ka race operator ko retryable 409 ke roop me dikhna chahiye.
            return Results.Problem(
                statusCode: 409,
                title: "Attendance changed",
                detail: "Attendance data changed while this request was being saved. Refresh and retry."
            );
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Same employee/branch/date ko do terminals ek saath create karein to unique
            // constraint data bachata hai; HTTP response 500 nahi, conflict hona chahiye.
            return Results.Problem(
                statusCode: 409,
                title: "Attendance conflict",
                detail: "A conflicting attendance or time-off record was saved by another request. Refresh and retry."
            );
        }
        catch (AttendanceAuthenticationException e)
        {
            return Results.Problem(
                statusCode: 401,
                title: "Authentication required",
                detail: e.Message
            );
        }
    }
}

public sealed record SaveAttendanceRequest(
    long BranchId,
    long EmployeeId,
    DateOnly Date,
    string Status,
    DateTime? CheckInAtUtc,
    DateTime? CheckOutAtUtc,
    int ScheduledMinutes,
    int WorkedMinutes,
    int BreakMinutes,
    int LateMinutes,
    int OvertimeMinutes,
    string? Notes,
    long? VersionNumber
);

public sealed record CreateTimeOffRequest(
    long EmployeeId,
    long? BranchId,
    DateOnly StartDate,
    DateOnly EndDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string Type,
    string Reason
);

public sealed record DecideTimeOffRequest(string Status, long VersionNumber);
