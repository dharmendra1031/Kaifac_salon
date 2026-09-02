using Salon.Application.Features.Appointments;

namespace Salon.Api.Endpoints.Appointments;

public sealed record AppointmentServiceEmployeeRequest(
    long EmployeeId,
    bool IsPrimary,
    string? RoleCode,
    string ContributionMethod,
    decimal? ContributionValue)
{
    public AppointmentServiceEmployeeInput ToInput() => new(
        EmployeeId,
        IsPrimary,
        RoleCode,
        ContributionMethod,
        ContributionValue);
}

public sealed record AppointmentServiceRequest(
    long ServiceId,
    string? Notes,
    IReadOnlyCollection<AppointmentServiceEmployeeRequest>? Employees)
{
    public AppointmentServiceInput ToInput() => new(
        ServiceId,
        Notes,
        Employees?
            .OfType<AppointmentServiceEmployeeRequest>()
            .Select(item => item.ToInput())
            .ToArray() ?? []);
}

public sealed record SaveAppointmentRequest(
    long BranchId,
    long? CustomerId,
    string? GuestName,
    string? GuestMobile,
    string Source,
    DateOnly LocalAppointmentDate,
    TimeOnly LocalStartTime,
    string? Notes,
    string? CustomerNotes,
    IReadOnlyCollection<AppointmentServiceRequest>? Services,
    string? IdempotencyKey,
    long? VersionNumber)
{
    public CreateAppointmentCommand ToCreateCommand() => new(
        BranchId,
        CustomerId,
        GuestName,
        GuestMobile,
        Source,
        LocalAppointmentDate,
        LocalStartTime,
        Notes,
        CustomerNotes,
        Services?
            .OfType<AppointmentServiceRequest>()
            .Select(item => item.ToInput())
            .ToArray() ?? [],
        IdempotencyKey);

    public UpdateAppointmentCommand ToUpdateCommand(long id) => new(
        id,
        BranchId,
        CustomerId,
        GuestName,
        GuestMobile,
        Source,
        LocalAppointmentDate,
        LocalStartTime,
        Notes,
        CustomerNotes,
        Services?
            .OfType<AppointmentServiceRequest>()
            .Select(item => item.ToInput())
            .ToArray() ?? [],
        VersionNumber ?? 0);
}

public sealed record AppointmentLifecycleRequest(
    long VersionNumber,
    string? Reason)
{
    public AppointmentLifecycleCommand ToCommand(long id) =>
        new(id, VersionNumber, Reason);
}

public sealed record AppointmentSlotServiceRequest(
    long ServiceId,
    long? PreferredEmployeeId)
{
    public AppointmentSlotServiceInput ToInput() =>
        new(ServiceId, PreferredEmployeeId);
}

public sealed record AppointmentSlotSearchRequest(
    long BranchId,
    DateOnly From,
    DateOnly To,
    IReadOnlyCollection<AppointmentSlotServiceRequest>? Services)
{
    public AppointmentSlotSearchCommand ToCommand() => new(
        BranchId,
        From,
        To,
        Services?
            .OfType<AppointmentSlotServiceRequest>()
            .Select(item => item.ToInput())
            .ToArray() ?? []);
}
