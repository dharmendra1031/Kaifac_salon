using KaifacSalon.Application.Features.Employees;

namespace KaifacSalon.Api.Endpoints.Employees;

public static class EmployeeManagementEndpoints
{
    public static IEndpointRouteBuilder MapEmployeeManagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var employees = endpoints.MapGroup("/api/employees").WithTags("Employees").RequireAuthorization();
        employees.MapGet("/options", GetOptionsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", EmployeePermissionCodes.View));
        employees.MapGet("/", GetEmployeesAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", EmployeePermissionCodes.View));
        employees.MapGet("/{id:guid}", GetEmployeeAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", EmployeePermissionCodes.View));
        employees.MapPost("/", CreateEmployeeAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });
        employees.MapPut("/{id:guid}", UpdateEmployeeAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });
        employees.MapPatch("/{id:guid}/status", ChangeEmployeeStatusAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });
        employees.MapGet("/{employeeId:guid}/availability", GetAvailabilityAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", EmployeePermissionCodes.View));

        var availability = endpoints.MapGroup("/api/employee-availability").WithTags("Employee Availability").RequireAuthorization();
        availability.MapPost("/", CreateAvailabilityAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });
        availability.MapPut("/{id:guid}", UpdateAvailabilityAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });
        availability.MapPatch("/{id:guid}/status", ChangeAvailabilityStatusAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });

        var shifts = endpoints.MapGroup("/api/employee-shifts").WithTags("Employee Shifts").RequireAuthorization();
        shifts.MapGet("/", GetShiftsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", EmployeePermissionCodes.View));
        shifts.MapPost("/", CreateShiftAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });
        shifts.MapPut("/{id:guid}", UpdateShiftAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });
        shifts.MapPatch("/{id:guid}/status", ChangeShiftStatusAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", EmployeePermissionCodes.View);
                policy.RequireClaim("permission", EmployeePermissionCodes.Manage);
            });
        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(EmployeeApiResponses.Options(await service.GetOptionsAsync(token))));

    private static Task<IResult> GetEmployeesAsync(
        Guid? branchId,
        bool? includeInactive,
        string? search,
        IEmployeeManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok((await service.GetEmployeesAsync(branchId, includeInactive ?? false, search, token))
            .Select(EmployeeApiResponses.Summary)));

    private static Task<IResult> GetEmployeeAsync(Guid id, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(EmployeeApiResponses.Details(await service.GetEmployeeAsync(id, token))));

    private static Task<IResult> CreateEmployeeAsync(CreateEmployeeRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(
            EmployeeApiResponses.Details(await service.CreateEmployeeAsync(request.ToCommand(), token)),
            statusCode: StatusCodes.Status201Created));

    private static Task<IResult> UpdateEmployeeAsync(Guid id, UpdateEmployeeRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(EmployeeApiResponses.Details(await service.UpdateEmployeeAsync(request.ToCommand(id), token))));

    private static Task<IResult> ChangeEmployeeStatusAsync(Guid id, ChangeEmployeeStatusRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(EmployeeApiResponses.Details(await service.ChangeEmployeeStatusAsync(
            new ChangeEmployeeStatusCommand(id, request.IsActive, request.VersionNumber), token))));

    private static Task<IResult> GetAvailabilityAsync(Guid employeeId, bool? includeInactive, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok((await service.GetAvailabilityRulesAsync(employeeId, includeInactive ?? false, token))
            .Select(EmployeeApiResponses.Availability)));

    private static Task<IResult> CreateAvailabilityAsync(SaveEmployeeAvailabilityRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(
            EmployeeApiResponses.Availability(await service.CreateAvailabilityRuleAsync(request.ToCreateCommand(), token)),
            statusCode: StatusCodes.Status201Created));

    private static Task<IResult> UpdateAvailabilityAsync(Guid id, SaveEmployeeAvailabilityRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(EmployeeApiResponses.Availability(
            await service.UpdateAvailabilityRuleAsync(request.ToUpdateCommand(id), token))));

    private static Task<IResult> ChangeAvailabilityStatusAsync(Guid id, ChangeEmployeeScheduleStatusRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(EmployeeApiResponses.Availability(
            await service.ChangeAvailabilityRuleStatusAsync(
                new ChangeEmployeeAvailabilityStatusCommand(id, request.IsActive, request.VersionNumber), token))));

    private static Task<IResult> GetShiftsAsync(
        Guid? employeeId,
        Guid? branchId,
        DateOnly? from,
        DateOnly? to,
        bool? includeInactive,
        IEmployeeManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            var start = from ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
            var end = to ?? start.AddDays(30);
            return Results.Ok((await service.GetShiftsAsync(employeeId, branchId, start, end, includeInactive ?? false, token))
                .Select(EmployeeApiResponses.Shift));
        });

    private static Task<IResult> CreateShiftAsync(SaveEmployeeShiftRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(
            EmployeeApiResponses.Shift(await service.CreateShiftAsync(request.ToCreateCommand(), token)),
            statusCode: StatusCodes.Status201Created));

    private static Task<IResult> UpdateShiftAsync(Guid id, SaveEmployeeShiftRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(EmployeeApiResponses.Shift(await service.UpdateShiftAsync(request.ToUpdateCommand(id), token))));

    private static Task<IResult> ChangeShiftStatusAsync(Guid id, ChangeEmployeeScheduleStatusRequest request, IEmployeeManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(EmployeeApiResponses.Shift(await service.ChangeShiftStatusAsync(
            new ChangeEmployeeShiftStatusCommand(id, request.IsActive, request.VersionNumber), token))));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try { return await operation(); }
        catch (EmployeeManagementValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (EmployeeManagementNotFoundException exception)
        {
            return Results.Problem(statusCode: 404, title: "Record not found", detail: exception.Message);
        }
        catch (EmployeeManagementConcurrencyException exception)
        {
            return Results.Problem(statusCode: 409, title: "Record changed", detail: exception.Message);
        }
        catch (EmployeeManagementConflictException exception)
        {
            return Results.Problem(statusCode: 409, title: "Employee management conflict", detail: exception.Message);
        }
        catch (EmployeeManagementAuthenticationException exception)
        {
            return Results.Problem(statusCode: 401, title: "Authentication required", detail: exception.Message);
        }
    }
}
