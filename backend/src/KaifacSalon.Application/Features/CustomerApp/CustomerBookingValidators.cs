namespace KaifacSalon.Application.Features.CustomerApp;

public static class CustomerBookingScopes
{
    public const string Upcoming = "UPCOMING";
    public const string Past = "PAST";

    public static bool IsSupported(string? value) =>
        string.Equals(value, Upcoming, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(value, Past, StringComparison.OrdinalIgnoreCase);
}

public static class CustomerBookingValidators
{
    private const int MaximumServices = 10;
    private const int MaximumPageSize = 100;
    private const int MaximumNoteLength = 1000;
    private const int MaximumReasonLength = 500;
    private const int MaximumIdempotencyKeyLength = 160;

    public static void ValidateAndThrow(CustomerBookingSlotSearchCommand command)
    {
        var errors = Common(command.BranchId, command.Services);
        if (command.From == default) Add(errors, "from", "From date is required.");
        if (command.To == default) Add(errors, "to", "To date is required.");
        if (command.To < command.From)
            Add(errors, "to", "To date cannot be earlier than from date.");
        else if (command.From != default &&
                 command.To.DayNumber - command.From.DayNumber + 1 > 31)
            Add(errors, "to", "Available-slot search cannot exceed 31 days.");
        ThrowIfAny(errors);
    }

    public static void ValidateAndThrow(CreateCustomerBookingCommand command)
    {
        var errors = Common(command.BranchId, command.Services);
        ValidateSchedule(errors, command.LocalAppointmentDate, command.LocalStartTime);
        ValidateLength(errors, "customerNotes", command.CustomerNotes, MaximumNoteLength);
        if (string.IsNullOrWhiteSpace(command.IdempotencyKey))
            Add(errors, "idempotencyKey", "Idempotency key is required.");
        else if (command.IdempotencyKey.Trim().Length > MaximumIdempotencyKeyLength)
            Add(errors, "idempotencyKey", $"Idempotency key cannot exceed {MaximumIdempotencyKeyLength} characters.");
        ThrowIfAny(errors);
    }

    public static void ValidateAndThrow(RescheduleCustomerBookingCommand command)
    {
        var errors = Common(null, command.Services);
        if (command.AppointmentId == Guid.Empty)
            Add(errors, "appointmentId", "Appointment id is required.");
        ValidateSchedule(errors, command.LocalAppointmentDate, command.LocalStartTime);
        ValidateLength(errors, "customerNotes", command.CustomerNotes, MaximumNoteLength);
        if (command.VersionNumber <= 0)
            Add(errors, "versionNumber", "A valid version number is required.");
        ThrowIfAny(errors);
    }

    public static void ValidateAndThrow(CancelCustomerBookingCommand command)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        if (command.AppointmentId == Guid.Empty)
            Add(errors, "appointmentId", "Appointment id is required.");
        if (command.VersionNumber <= 0)
            Add(errors, "versionNumber", "A valid version number is required.");
        if (string.IsNullOrWhiteSpace(command.Reason))
            Add(errors, "reason", "Cancellation reason is required.");
        else if (command.Reason.Trim().Length > MaximumReasonLength)
            Add(errors, "reason", $"Cancellation reason cannot exceed {MaximumReasonLength} characters.");
        ThrowIfAny(errors);
    }

    public static void ValidateAndThrow(CustomerBookingListQuery query)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        if (!CustomerBookingScopes.IsSupported(query.Scope))
            Add(errors, "scope", "Scope must be UPCOMING or PAST.");
        if (query.Page < 1) Add(errors, "page", "Page must be at least 1.");
        if (query.PageSize is < 1 or > MaximumPageSize)
            Add(errors, "pageSize", $"Page size must be between 1 and {MaximumPageSize}.");
        ThrowIfAny(errors);
    }

    private static Dictionary<string, List<string>> Common(
        Guid? branchId,
        IReadOnlyCollection<CustomerBookingServiceSelection>? services)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        if (branchId == Guid.Empty) Add(errors, "branchId", "Branch is required.");
        if (services is null || services.Count == 0)
        {
            Add(errors, "services", "At least one service is required.");
            return errors;
        }
        if (services.Count > MaximumServices)
            Add(errors, "services", $"A booking cannot contain more than {MaximumServices} services.");
        if (services.Any(item => item.ServiceId == Guid.Empty))
            Add(errors, "services", "Every service requires a valid id.");
        if (services.Where(item => item.ServiceId != Guid.Empty)
            .GroupBy(item => item.ServiceId).Any(group => group.Count() > 1))
            Add(errors, "services", "The same service cannot be selected more than once.");
        if (services.Any(item => item.PreferredEmployeeId == Guid.Empty))
            Add(errors, "services", "Preferred employee id is invalid.");
        return errors;
    }

    private static void ValidateSchedule(
        Dictionary<string, List<string>> errors,
        DateOnly date,
        TimeOnly time)
    {
        if (date == default) Add(errors, "localAppointmentDate", "Appointment date is required.");
        if (time == default) Add(errors, "localStartTime", "Appointment start time is required.");
    }

    private static void ValidateLength(
        Dictionary<string, List<string>> errors,
        string field,
        string? value,
        int maximum)
    {
        if (value?.Trim().Length > maximum)
            Add(errors, field, $"{field} cannot exceed {maximum} characters.");
    }

    private static void Add(
        Dictionary<string, List<string>> errors,
        string field,
        string message)
    {
        if (!errors.TryGetValue(field, out var messages))
        {
            messages = [];
            errors[field] = messages;
        }
        messages.Add(message);
    }

    private static void ThrowIfAny(Dictionary<string, List<string>> errors)
    {
        if (errors.Count == 0) return;
        throw new CustomerBookingValidationException(errors.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Distinct(StringComparer.Ordinal).ToArray(),
            StringComparer.OrdinalIgnoreCase));
    }
}
