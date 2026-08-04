using KaifacSalon.Application.Features.CustomerApp;

namespace KaifacSalon.Api.Endpoints.CustomerApp;

public static class CustomerBookingEndpoints
{
    public static IEndpointRouteBuilder MapCustomerBookingEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var bookings = endpoints.MapGroup("/api/customer-app/bookings")
            .WithTags("Customer App")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));

        bookings.MapGet("/options", GetOptionsAsync);
        bookings.MapPost("/available-slots", SearchAvailableSlotsAsync);
        bookings.MapGet("/", GetBookingsAsync);
        bookings.MapGet("/{id:guid}", GetBookingAsync);
        bookings.MapPost("/", CreateBookingAsync);
        bookings.MapPut("/{id:guid}/schedule", RescheduleBookingAsync);
        bookings.MapPost("/{id:guid}/cancel", CancelBookingAsync);

        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(
        Guid branchId,
        ICustomerBookingService service,
        CancellationToken token) => ExecuteAsync(async () =>
            Results.Ok(await service.GetOptionsAsync(branchId, token)));

    private static Task<IResult> SearchAvailableSlotsAsync(
        CustomerBookingSlotSearchRequest request,
        ICustomerBookingService service,
        CancellationToken token) => ExecuteAsync(async () =>
            Results.Ok(await service.SearchAvailableSlotsAsync(
                request.ToCommand(), token)));

    private static Task<IResult> GetBookingsAsync(
        string? scope,
        int? page,
        int? pageSize,
        ICustomerBookingService service,
        CancellationToken token) => ExecuteAsync(async () =>
            Results.Ok(await service.GetBookingsAsync(
                new CustomerBookingListQuery(
                    string.IsNullOrWhiteSpace(scope)
                        ? CustomerBookingScopes.Upcoming
                        : scope,
                    page ?? 1,
                    pageSize ?? 20),
                token)));

    private static Task<IResult> GetBookingAsync(
        Guid id,
        ICustomerBookingService service,
        CancellationToken token) => ExecuteAsync(async () =>
            Results.Ok(await service.GetBookingAsync(id, token)));

    private static Task<IResult> CreateBookingAsync(
        CreateCustomerBookingRequest request,
        ICustomerBookingService service,
        CancellationToken token) => ExecuteAsync(async () =>
        {
            var result = await service.CreateBookingAsync(request.ToCommand(), token);
            return Results.Created($"/api/customer-app/bookings/{result.Id}", result);
        });

    private static Task<IResult> RescheduleBookingAsync(
        Guid id,
        RescheduleCustomerBookingRequest request,
        ICustomerBookingService service,
        CancellationToken token) => ExecuteAsync(async () =>
            Results.Ok(await service.RescheduleBookingAsync(
                request.ToCommand(id), token)));

    private static Task<IResult> CancelBookingAsync(
        Guid id,
        CancelCustomerBookingRequest request,
        ICustomerBookingService service,
        CancellationToken token) => ExecuteAsync(async () =>
            Results.Ok(await service.CancelBookingAsync(
                new CancelCustomerBookingCommand(
                    id,
                    request.VersionNumber,
                    request.Reason),
                token)));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (CustomerBookingValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value,
                StringComparer.OrdinalIgnoreCase));
        }
        catch (CustomerBookingUnavailableException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Customer booking unavailable",
                detail: exception.Message);
        }
        catch (CustomerBookingNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Booking not found",
                detail: exception.Message);
        }
        catch (CustomerBookingConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Booking changed",
                detail: exception.Message);
        }
        catch (CustomerBookingConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Booking conflict",
                detail: exception.Message);
        }
    }
}

public sealed record CustomerBookingServiceSelectionRequest(
    Guid ServiceId,
    Guid? PreferredEmployeeId)
{
    public CustomerBookingServiceSelection ToSelection() =>
        new(ServiceId, PreferredEmployeeId);
}

public sealed record CustomerBookingSlotSearchRequest(
    Guid BranchId,
    DateOnly From,
    DateOnly To,
    IReadOnlyCollection<CustomerBookingServiceSelectionRequest>? Services)
{
    public CustomerBookingSlotSearchCommand ToCommand() => new(
        BranchId,
        From,
        To,
        Services?.Select(item => item.ToSelection()).ToArray() ?? []);
}

public sealed record CreateCustomerBookingRequest(
    Guid BranchId,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    IReadOnlyCollection<CustomerBookingServiceSelectionRequest>? Services,
    string? CustomerNotes,
    string IdempotencyKey)
{
    public CreateCustomerBookingCommand ToCommand() => new(
        BranchId,
        LocalAppointmentDate,
        LocalStartTime,
        Services?.Select(item => item.ToSelection()).ToArray() ?? [],
        CustomerNotes,
        IdempotencyKey);
}

public sealed record RescheduleCustomerBookingRequest(
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    IReadOnlyCollection<CustomerBookingServiceSelectionRequest>? Services,
    string? CustomerNotes,
    long VersionNumber)
{
    public RescheduleCustomerBookingCommand ToCommand(Guid appointmentId) => new(
        appointmentId,
        LocalAppointmentDate,
        LocalStartTime,
        Services?.Select(item => item.ToSelection()).ToArray() ?? [],
        CustomerNotes,
        VersionNumber);
}

public sealed record CancelCustomerBookingRequest(long VersionNumber, string Reason);
