using Salon.Application.Features.Appointments;
using Salon.Infrastructure.Features.Appointments;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Api.Endpoints.Appointments;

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
        appointments.MapGet("/editor-options", GetEditorOptionsAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AppointmentPermissionCodes.View));
        appointments.MapPost("/available-slots", SearchAvailableSlotsAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AppointmentPermissionCodes.View));
        appointments.MapGet("/", GetAppointmentsAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AppointmentPermissionCodes.View));
        appointments.MapGet("/{id:long}", GetAppointmentAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AppointmentPermissionCodes.View));
        appointments.MapPost("/", CreateAppointmentAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
                policy.RequireClaim("permission", AppointmentPermissionCodes.AssignEmployee);
            });
        appointments.MapPut("/{id:long}", UpdateAppointmentAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
                policy.RequireClaim("permission", AppointmentPermissionCodes.AssignEmployee);
            });

        appointments.MapPost("/{id:long}/confirm", ConfirmAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
            });
        appointments.MapPost("/{id:long}/check-in", CheckInAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
            });
        appointments.MapPost("/{id:long}/start", StartAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Manage);
            });
        appointments.MapPost("/{id:long}/complete", CompleteAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Complete);
            });
        appointments.MapPost("/{id:long}/cancel", CancelAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Cancel);
            });
        appointments.MapPost("/{id:long}/no-show", MarkNoShowAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AppointmentPermissionCodes.View);
                policy.RequireClaim("permission", AppointmentPermissionCodes.Cancel);
            });

        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(
        long branchId,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.GetOptionsAsync(branchId, token)));

    private static Task<IResult> GetEditorOptionsAsync(
        long branchId,
        DateOnly date,
        SalonDbContext dbContext,
        AppointmentAccessService accessService,
        AppointmentRuntimeResolver runtimeResolver,
        AppointmentSchedulingService schedulingService,
        CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            var scope = accessService.GetScope();
            var access = await accessService.GetAccessAsync(scope, token);
            AppointmentAccessService.EnsureReadable(access, branchId);
            var runtime = await runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                branchId,
                token);

            var branches = await dbContext.Branches
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    access.ReadableBranchIds.Contains(item.Id))
                .OrderBy(item => item.Name)
                .Select(item => new AppointmentBranchOptionResult(
                    item.Id,
                    item.Code,
                    item.Name,
                    access.ManageableBranchIds.Contains(item.Id) &&
                    access.AssignableBranchIds.Contains(item.Id)))
                .ToListAsync(token);

            var serviceRows = await dbContext.Services
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    item.Category.IsActive &&
                    item.Category.DeletedAtUtc == null &&
                    item.BranchAvailability.Any(availability =>
                        availability.BranchId == branchId &&
                        availability.IsActive &&
                        availability.DeletedAtUtc == null))
                .OrderBy(item => item.NameEnglish)
                .Select(item => new
                {
                    item.Id,
                    item.Code,
                    item.NameEnglish,
                    item.NameArabic,
                    item.DurationMinutes,
                    CategoryId = item.ServiceCategoryId,
                    CategoryNameEnglish = item.Category.NameEnglish,
                    CategoryNameArabic = item.Category.NameArabic,
                    BasePrice = item.Price,
                    OverridePrice = item.BranchPriceOverrides
                        .Where(overrideItem =>
                            overrideItem.BranchId == branchId &&
                            overrideItem.IsActive &&
                            overrideItem.DeletedAtUtc == null &&
                            overrideItem.EffectiveFrom <= date &&
                            (!overrideItem.EffectiveTo.HasValue || overrideItem.EffectiveTo.Value >= date))
                        .OrderByDescending(overrideItem => overrideItem.EffectiveFrom)
                        .ThenByDescending(overrideItem => overrideItem.CreatedAtUtc)
                        .Select(overrideItem => (decimal?)overrideItem.Price)
                        .FirstOrDefault()
                })
                .ToListAsync(token);

            var services = serviceRows
                .Select(item => new AppointmentServiceOptionResult(
                    item.Id,
                    item.Code,
                    item.NameEnglish,
                    item.NameArabic,
                    item.DurationMinutes,
                    item.OverridePrice ?? item.BasePrice,
                    item.CategoryId,
                    item.CategoryNameEnglish,
                    item.CategoryNameArabic))
                .ToArray();
            var employees = await schedulingService.GetEmployeeOptionsAsync(
                scope.SalonId,
                branchId,
                token);
            var phoneRules = await dbContext.Salons.AsNoTracking()
                .Where(item => item.Id == scope.SalonId)
                .Select(item => new { item.CountryProfile.PhoneCountryCode, item.CountryProfile.PhoneMinLength, item.CountryProfile.PhoneMaxLength })
                .SingleAsync(token);

            return Results.Ok(new AppointmentOptionsResult(
                runtime.TodayLocalDate,
                runtime.TimeZoneId,
                runtime.SlotIntervalMinutes,
                runtime.AllowWalkIn,
                runtime.MaximumEmployeesPerService,
                runtime.DefaultContributionMethod,
                phoneRules.PhoneCountryCode,
                phoneRules.PhoneMinLength,
                phoneRules.PhoneMaxLength,
                branches,
                services,
                employees));
        });

    private static Task<IResult> SearchAvailableSlotsAsync(
        AppointmentSlotSearchRequest request,
        IAppointmentAvailabilityService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.SearchAsync(request.ToCommand(), token)));

    private static Task<IResult> GetAppointmentsAsync(
        long? branchId,
        DateOnly from,
        DateOnly to,
        string? status,
        long? employeeId,
        long? customerId,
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
        long id,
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
        long id,
        SaveAppointmentRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateAppointmentAsync(request.ToUpdateCommand(id), token)));

    private static Task<IResult> ConfirmAsync(
        long id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.ConfirmAsync(request.ToCommand(id), token)));

    private static Task<IResult> CheckInAsync(
        long id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.CheckInAsync(request.ToCommand(id), token)));

    private static Task<IResult> StartAsync(
        long id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.StartAsync(request.ToCommand(id), token)));

    private static Task<IResult> CompleteAsync(
        long id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.CompleteAsync(request.ToCommand(id), token)));

    private static Task<IResult> CancelAsync(
        long id,
        AppointmentLifecycleRequest request,
        IAppointmentManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(
            await service.CancelAsync(request.ToCommand(id), token)));

    private static Task<IResult> MarkNoShowAsync(
        long id,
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
