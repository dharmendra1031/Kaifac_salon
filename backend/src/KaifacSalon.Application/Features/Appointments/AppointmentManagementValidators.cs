using KaifacSalon.Domain.Entities;

namespace KaifacSalon.Application.Features.Appointments;

public static class AppointmentManagementValidators
{
    private const int MaximumServices = 20;
    private const int MaximumEmployeesPerRequestLine = 20;
    private const int MaximumSearchLength = 100;
    private const int MaximumCalendarRangeDays = 366;

    public static void ValidateAndThrow(CreateAppointmentCommand command)
    {
        var errors = ValidateCommon(
            command.BranchId,
            command.CustomerId,
            command.GuestName,
            command.GuestMobile,
            command.Source,
            command.LocalAppointmentDate,
            command.Notes,
            command.CustomerNotes,
            command.Services);

        ValidateLength(errors, "idempotencyKey", command.IdempotencyKey, 200);
        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(UpdateAppointmentCommand command)
    {
        var errors = ValidateCommon(
            command.BranchId,
            command.CustomerId,
            command.GuestName,
            command.GuestMobile,
            command.Source,
            command.LocalAppointmentDate,
            command.Notes,
            command.CustomerNotes,
            command.Services);

        if (command.Id == Guid.Empty)
        {
            errors.Add("id", "Appointment id is required.");
        }
        if (command.VersionNumber <= 0)
        {
            errors.Add("versionNumber", "A valid appointment version is required.");
        }

        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(AppointmentListQuery query)
    {
        var errors = new ValidationBag();
        if (query.From == default)
        {
            errors.Add("from", "From date is required.");
        }
        if (query.To == default)
        {
            errors.Add("to", "To date is required.");
        }
        if (query.To < query.From)
        {
            errors.Add("to", "To date cannot be earlier than from date.");
        }
        else if (query.From != default && query.To.DayNumber - query.From.DayNumber > MaximumCalendarRangeDays)
        {
            errors.Add("to", $"Appointment date range cannot exceed {MaximumCalendarRangeDays} days.");
        }
        if (query.Page is < 1 or > 10_000)
        {
            errors.Add("page", "Page must be between 1 and 10000.");
        }
        if (query.PageSize is < 1 or > 200)
        {
            errors.Add("pageSize", "Page size must be between 1 and 200.");
        }
        if (!string.IsNullOrWhiteSpace(query.Status) && !AppointmentStatuses.IsSupported(query.Status.Trim().ToUpperInvariant()))
        {
            errors.Add("status", "Appointment status is not supported.");
        }
        if (!string.IsNullOrWhiteSpace(query.Source) && !AppointmentSources.IsSupported(query.Source.Trim().ToUpperInvariant()))
        {
            errors.Add("source", "Appointment source is not supported.");
        }
        if (query.Search?.Trim().Length > MaximumSearchLength)
        {
            errors.Add("search", $"Search cannot exceed {MaximumSearchLength} characters.");
        }

        ThrowIfInvalid(errors);
    }

    public static void ValidateAndThrow(AppointmentLifecycleCommand command)
    {
        var errors = new ValidationBag();
        if (command.Id == Guid.Empty)
        {
            errors.Add("id", "Appointment id is required.");
        }
        if (command.VersionNumber <= 0)
        {
            errors.Add("versionNumber", "A valid appointment version is required.");
        }
        ValidateLength(errors, "reason", command.Reason, 1000);
        ThrowIfInvalid(errors);
    }

    private static ValidationBag ValidateCommon(
        Guid branchId,
        Guid? customerId,
        string? guestName,
        string? guestMobile,
        string source,
        DateOnly localAppointmentDate,
        string? notes,
        string? customerNotes,
        IReadOnlyCollection<AppointmentServiceInput>? services)
    {
        var errors = new ValidationBag();
        if (branchId == Guid.Empty)
        {
            errors.Add("branchId", "Branch is required.");
        }
        if (customerId == Guid.Empty)
        {
            errors.Add("customerId", "Customer id is invalid.");
        }
        if (localAppointmentDate == default)
        {
            errors.Add("localAppointmentDate", "Appointment date is required.");
        }

        var normalizedSource = source?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedSource) || !AppointmentSources.IsSupported(normalizedSource))
        {
            errors.Add("source", "Appointment source is not supported.");
        }
        else if (normalizedSource == AppointmentSources.WalkIn)
        {
            if (customerId is null && string.IsNullOrWhiteSpace(guestName))
            {
                errors.Add("guestName", "Guest name is required for a customerless walk-in.");
            }
        }
        else if (customerId is null)
        {
            errors.Add("customerId", "A customer is required for a scheduled appointment.");
        }

        ValidateLength(errors, "guestName", guestName, 160);
        ValidateLength(errors, "guestMobile", guestMobile, 30);
        ValidateLength(errors, "notes", notes, 2000);
        ValidateLength(errors, "customerNotes", customerNotes, 1000);

        if (services is null || services.Count == 0)
        {
            errors.Add("services", "At least one appointment service is required.");
            return errors;
        }
        if (services.Count > MaximumServices)
        {
            errors.Add("services", $"An appointment cannot contain more than {MaximumServices} services.");
        }

        var duplicateServiceIds = services
            .Where(item => item.ServiceId != Guid.Empty)
            .GroupBy(item => item.ServiceId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateServiceIds.Length > 0)
        {
            errors.Add("services", "The same service cannot be added more than once to an appointment.");
        }

        var serviceIndex = 0;
        foreach (var service in services)
        {
            var prefix = $"services[{serviceIndex}]";
            if (service.ServiceId == Guid.Empty)
            {
                errors.Add($"{prefix}.serviceId", "Service is required.");
            }
            ValidateLength(errors, $"{prefix}.notes", service.Notes, 1000);
            ValidateEmployees(errors, prefix, service.Employees);
            serviceIndex++;
        }

        return errors;
    }

    private static void ValidateEmployees(
        ValidationBag errors,
        string servicePrefix,
        IReadOnlyCollection<AppointmentServiceEmployeeInput>? employees)
    {
        if (employees is null || employees.Count == 0)
        {
            errors.Add($"{servicePrefix}.employees", "At least one employee is required for every appointment service.");
            return;
        }
        if (employees.Count > MaximumEmployeesPerRequestLine)
        {
            errors.Add(
                $"{servicePrefix}.employees",
                $"A service cannot contain more than {MaximumEmployeesPerRequestLine} employee assignments in one request.");
        }
        if (employees.Count(item => item.IsPrimary) != 1)
        {
            errors.Add($"{servicePrefix}.employees", "Exactly one primary employee is required for every appointment service.");
        }
        if (employees.Any(item => item.EmployeeId == Guid.Empty))
        {
            errors.Add($"{servicePrefix}.employees", "Every employee assignment requires an employee id.");
        }
        if (employees.GroupBy(item => item.EmployeeId).Any(group => group.Key != Guid.Empty && group.Count() > 1))
        {
            errors.Add($"{servicePrefix}.employees", "The same employee cannot be assigned twice to one service.");
        }

        var normalizedMethods = employees
            .Select(item => item.ContributionMethod?.Trim().ToUpperInvariant())
            .ToArray();
        if (normalizedMethods.Any(method => string.IsNullOrWhiteSpace(method) || !AppointmentContributionMethods.IsSupported(method)))
        {
            errors.Add($"{servicePrefix}.employees", "Employee contribution method is not supported.");
        }
        else if (normalizedMethods.Distinct(StringComparer.Ordinal).Count() > 1)
        {
            errors.Add($"{servicePrefix}.employees", "All employee assignments on one service must use the same contribution method.");
        }

        var method = normalizedMethods.FirstOrDefault();
        if (method == AppointmentContributionMethods.Percentage)
        {
            if (employees.Any(item => item.ContributionValue is null or < 0 or > 100))
            {
                errors.Add($"{servicePrefix}.employees", "Percentage contributions must be between 0 and 100.");
            }
            else if (employees.Sum(item => item.ContributionValue ?? 0) != 100m)
            {
                errors.Add($"{servicePrefix}.employees", "Percentage contributions must total exactly 100.");
            }
        }
        else if (employees.Any(item => item.ContributionValue is not null))
        {
            errors.Add(
                $"{servicePrefix}.employees",
                "Contribution value is only accepted when the contribution method is PERCENTAGE.");
        }

        var employeeIndex = 0;
        foreach (var employee in employees)
        {
            ValidateLength(
                errors,
                $"{servicePrefix}.employees[{employeeIndex}].roleCode",
                employee.RoleCode,
                50);
            employeeIndex++;
        }
    }

    private static void ValidateLength(
        ValidationBag errors,
        string field,
        string? value,
        int maximumLength)
    {
        if (value?.Trim().Length > maximumLength)
        {
            errors.Add(field, $"Value cannot exceed {maximumLength} characters.");
        }
    }

    private static void ThrowIfInvalid(ValidationBag errors)
    {
        if (errors.Count > 0)
        {
            throw new AppointmentValidationException(errors.ToDictionary());
        }
    }

    private sealed class ValidationBag
    {
        private readonly Dictionary<string, List<string>> _errors =
            new(StringComparer.OrdinalIgnoreCase);

        public int Count => _errors.Count;

        public void Add(string field, string message)
        {
            if (!_errors.TryGetValue(field, out var messages))
            {
                messages = [];
                _errors[field] = messages;
            }
            messages.Add(message);
        }

        public IReadOnlyDictionary<string, string[]> ToDictionary() =>
            _errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.OrdinalIgnoreCase);
    }
}
