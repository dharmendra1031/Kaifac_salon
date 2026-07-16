namespace KaifacSalon.Application.Features.Appointments;

public sealed record AppointmentSlotServiceInput(
    Guid ServiceId,
    Guid? PreferredEmployeeId);

public sealed record AppointmentSlotSearchCommand(
    Guid BranchId,
    DateOnly From,
    DateOnly To,
    IReadOnlyCollection<AppointmentSlotServiceInput> Services);

public sealed record AppointmentSlotAssignmentResult(
    Guid ServiceId,
    string ServiceCode,
    string ServiceNameEnglish,
    string ServiceNameArabic,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeNameEnglish,
    string EmployeeNameArabic,
    int DurationMinutes,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    DateTime StartAtUtc,
    DateTime EndAtUtc);

public sealed record AppointmentSlotCombinationResult(
    int TotalDurationMinutes,
    TimeOnly LocalEndTime,
    DateTime EndAtUtc,
    IReadOnlyCollection<AppointmentSlotAssignmentResult> Assignments);

public sealed record AppointmentAvailableSlotResult(
    DateOnly Date,
    TimeOnly LocalStartTime,
    IReadOnlyCollection<AppointmentSlotCombinationResult> Combinations);

public sealed record AppointmentSlotSearchResult(
    Guid BranchId,
    string BranchCode,
    string BranchName,
    string TimeZoneId,
    int SlotIntervalMinutes,
    DateOnly From,
    DateOnly To,
    bool IsTruncated,
    IReadOnlyCollection<AppointmentAvailableSlotResult> Slots);

public interface IAppointmentAvailabilityService
{
    Task<AppointmentSlotSearchResult> SearchAsync(
        AppointmentSlotSearchCommand command,
        CancellationToken cancellationToken = default);
}

public static class AppointmentAvailabilityValidators
{
    private const int MaximumSearchRangeDays = 31;
    private const int MaximumServices = 10;

    public static void ValidateAndThrow(AppointmentSlotSearchCommand command)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        void Add(string field, string message)
        {
            if (!errors.TryGetValue(field, out var messages))
            {
                messages = [];
                errors[field] = messages;
            }
            messages.Add(message);
        }

        if (command.BranchId == Guid.Empty)
        {
            Add("branchId", "Branch is required.");
        }
        if (command.From == default)
        {
            Add("from", "From date is required.");
        }
        if (command.To == default)
        {
            Add("to", "To date is required.");
        }
        if (command.To < command.From)
        {
            Add("to", "To date cannot be earlier than from date.");
        }
        else if (command.From != default &&
                 command.To.DayNumber - command.From.DayNumber + 1 > MaximumSearchRangeDays)
        {
            Add("to", $"Available-slot search cannot exceed {MaximumSearchRangeDays} days.");
        }

        if (command.Services is null || command.Services.Count == 0)
        {
            Add("services", "At least one service is required for slot search.");
        }
        else
        {
            if (command.Services.Count > MaximumServices)
            {
                Add("services", $"Slot search cannot contain more than {MaximumServices} services.");
            }
            if (command.Services.Any(item => item.ServiceId == Guid.Empty))
            {
                Add("services", "Every slot-search service requires a service id.");
            }
            if (command.Services
                .Where(item => item.ServiceId != Guid.Empty)
                .GroupBy(item => item.ServiceId)
                .Any(group => group.Count() > 1))
            {
                Add("services", "The same service cannot be requested more than once.");
            }
            if (command.Services.Any(item => item.PreferredEmployeeId == Guid.Empty))
            {
                Add("services", "Preferred employee id is invalid.");
            }
        }

        if (errors.Count > 0)
        {
            throw new AppointmentValidationException(
                errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value.Distinct(StringComparer.Ordinal).ToArray(),
                    StringComparer.OrdinalIgnoreCase));
        }
    }
}
