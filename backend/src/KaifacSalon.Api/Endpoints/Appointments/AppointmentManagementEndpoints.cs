using KaifacSalon.Application.Features.Appointments;

namespace KaifacSalon.Api.Endpoints.Appointments;

public static class AppointmentManagementEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentManagementEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var appointments = endpoints
            .MapGroup("/api/appointments")
            .WithTags("Appointments")
            .RequireAuthorization();

        appointments.MapGet("/options", GetOptionsAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AppointmentPermissionCodes.View));
        appointments.MapPost("/available-slots", SearchAvailableSlotsAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AppointmentPermissionCodes.View));
        appointments.MapGet("/", GetAppointmentsAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AppointmentPermissionCodes.View));
        appointments.MapGet("/{id:guid}", GetAppointmentAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AppointmentPermissionCodes.View));
        appointments.MapPost("/", CreateAppointmentAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
                policy.RequireClaim("permission", AppointmentPermissionCodes.AssignEmployee);
            });
        appointments.MapPut("/{id:guid}", UpdateAppointmentAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
                policy.RequireClaim("permission", AppointmentPermissionCodes.AssignEmployee);
            });

        appointments.MapPost("/{id:guid}/confirm", ConfirmAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
            });
        appointments.MapPost("/{id:guid}/check-in", CheckInAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
            });
        appointments.MapPost("/{id:guid}/start", StartAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
            });
        appointments.MapPost("/{id:guid}/complete", CompleteAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Complete);
            });
        appointments.MapPost("/{id:guid}/cancel", CancelAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Cancel);
            });
        appointments.MapPost("/{id:guid}/no-show", MarkNoShowAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Cancel);
            });

        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(
        Guid branchId,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.GetOptionsAsync(branchId, token)));

    private static Task<IResult> SearchAvailableSlotsAsync(
        AppointmentSlotSearchRequest request,
        IAppointmentAvailabilityService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.SearchAsync(request.ToCommand(), token)));

    private static Task<IResult> GetAppointmentsAsync(
        Guid? branchId,
        DateOnly from,
        DateOnly to,
        string? status,
        Guid? employeeId,
        Guid? customerId,
        string? source,
        string? search,
        int? page,
        int? pageSize,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.GetAppointmentsAsync(
                new AppointmentListQuery(
                    branchId,
                    from,
                    to,
                    status,
                    employeeId,
                    customerId,
                    source,
                    search,
                    page ?? 1,
                    pageSize ?? 50),
                token)));

    private static Task<IResult> GetAppointmentAsync(
        Guid id,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.GetAppointmentAsync(id, token)));

    private static Task<IResult> CreateAppointmentAsync(
        SaveAppointmentRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(
            await service.CreateAppointmentAsync(request.ToCreateCommand(), token),
            statusCode: StatusCodes.Status201Created));

    private static Task<IResult> UpdateAppointmentAsync(
        Guid id,
        SaveAppointmentRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateAppointmentAsync(request.ToUpdateCommand(id), token)));

    private static Task<IResult> ConfirmAsync(
        Guid id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.ConfirmAsync(request.ToCommand(id), token)));

    private static Task<IResult> CheckInAsync(
        Guid id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.CheckInAsync(request.ToCommand(id), token)));

    private static Task<IResult> StartAsync(
        Guid id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.StartAsync(request.ToCommand(id), token)));

    private static Task<IResult> CompleteAsync(
        Guid id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.CompleteAsync(request.ToCommand(id), token)));

    private static Task<IResult> CancelAsync(
        Guid id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.CancelAsync(request.ToCommand(id), token)));

    private static Task<IResult> MarkNoShowAsync(
        Guid id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.MarkNoShowAsync(request.ToCommand(id), token)));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (AppointmentValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (AppointmentNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Record not found",
                detail: exception.Message);
        }
        catch (AppointmentConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Record changed",
                detail: exception.Message);
        }
        catch (AppointmentConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Appointment conflict",
                detail: exception.Message);
        }
        catch (AppointmentAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
