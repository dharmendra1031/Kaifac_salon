using Salon.Application.Features.Appointments;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Appointments;

public sealed class AppointmentAvailabilityService(
    SalonDbContext dbContext,
    AppointmentAccessService accessService,
    AppointmentRuntimeResolver runtimeResolver)
    : IAppointmentAvailabilityService
{
    private const int MaximumCandidateCombinations = 200;
    private const int MaximumCombinationsPerSlot = 20;
    private const int MaximumReturnedSlots = 500;

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly AppointmentAccessService _accessService = accessService;
    private readonly AppointmentRuntimeResolver _runtimeResolver = runtimeResolver;

    public async Task<AppointmentSlotSearchResult> SearchAsync(
        AppointmentSlotSearchCommand command,
        CancellationToken cancellationToken = default)
    {
        AppointmentAvailabilityValidators.ValidateAndThrow(command);

        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        AppointmentAccessService.EnsureReadable(access, command.BranchId);

        var runtime = await _runtimeResolver.ResolveBranchAsync(
            scope.SalonId,
            command.BranchId,
            cancellationToken);
        if (command.From < runtime.TodayLocalDate)
        {
            throw Validation(
                "from",
                "Available-slot search cannot start before the branch-local current date.");
        }
        if (command.To == DateOnly.MaxValue)
        {
            throw Validation(
                "to",
                "Available-slot search end date is outside the supported range.");
        }

        var serviceSets = await LoadCandidateSetsAsync(
            scope.SalonId,
            runtime.BranchId,
            command.Services,
            cancellationToken);
        var combinations = BuildCandidateCombinations(serviceSets);
        if (combinations.Count == 0)
        {
            return EmptyResult(runtime, command);
        }

        var employeeIds = combinations
            .SelectMany(item => item.Employees)
            .Select(item => item.Employee.Id)
            .Distinct()
            .ToArray();
        var shifts = runtime.EmployeeShiftsEnabled
            ? await LoadShiftsAsync(scope.SalonId, employeeIds, command.From, command.To,
                cancellationToken)
            : [];
        var rules = runtime.EmployeeAvailabilityEnabled
            ? await LoadAvailabilityRulesAsync(scope.SalonId, runtime.BranchId, employeeIds,
                command.From, command.To, cancellationToken)
            : [];
        var approvedTimeOff = await AppointmentTimeOffPolicy.LoadApprovedAsync(
            _dbContext,
            scope.SalonId,
            employeeIds,
            runtime.BranchId,
            command.From,
            command.To,
            cancellationToken);
        var reservations = await LoadReservationsAsync(
            scope.SalonId,
            employeeIds,
            runtime,
            command.From,
            command.To,
            cancellationToken);

        var nowUtc = DateTime.UtcNow;
        var slots = new List<AppointmentAvailableSlotResult>();
        var isTruncated = false;
        for (var dayNumber = command.From.DayNumber;
             dayNumber <= command.To.DayNumber;
             dayNumber++)
        {
            var date = DateOnly.FromDayNumber(dayNumber);
            for (var startMinutes = 0;
                 startMinutes < 24 * 60;
                 startMinutes += runtime.SlotIntervalMinutes)
            {
                if (slots.Count >= MaximumReturnedSlots)
                {
                    isTruncated = true;
                    break;
                }

                var localStartTime = new TimeOnly(
                    startMinutes / 60,
                    startMinutes % 60);
                var localStart = DateTime.SpecifyKind(
                    date.ToDateTime(localStartTime),
                    DateTimeKind.Unspecified);
                if (!TryConvertLocalToUtc(runtime, localStart, out var slotStartUtc) ||
                    slotStartUtc < nowUtc)
                {
                    continue;
                }

                var validCombinations = combinations
                    .Select(combination => TryBuildCombination(
                        runtime,
                        date,
                        localStart,
                        combination,
                        shifts,
                        rules,
                        approvedTimeOff,
                        reservations))
                    .Where(item => item is not null)
                    .Select(item => item!)
                    .OrderBy(item => item.TotalDurationMinutes)
                    .ThenBy(item => string.Join(
                        "|",
                        item.Assignments.Select(assignment => assignment.EmployeeCode)))
                    .Take(MaximumCombinationsPerSlot)
                    .ToArray();

                if (validCombinations.Length > 0)
                {
                    slots.Add(new AppointmentAvailableSlotResult(
                        date,
                        localStartTime,
                        validCombinations));
                }
            }

            if (isTruncated)
            {
                break;
            }
        }

        return new AppointmentSlotSearchResult(
            runtime.BranchId,
            runtime.BranchCode,
            runtime.BranchName,
            runtime.TimeZoneId,
            runtime.SlotIntervalMinutes,
            command.From,
            command.To,
            isTruncated,
            slots);
    }

    private async Task<IReadOnlyCollection<SlotServiceCandidateSet>> LoadCandidateSetsAsync(
        long salonId,
        long branchId,
        IReadOnlyCollection<AppointmentSlotServiceInput> requests,
        CancellationToken cancellationToken)
    {
        var serviceIds = requests.Select(item => item.ServiceId).ToArray();
        var services = await _dbContext.Services
            .AsNoTracking()
            .Where(item =>
                serviceIds.Contains(item.Id) &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Category.IsActive &&
                item.Category.DeletedAtUtc == null &&
                item.BranchAvailability.Any(availability =>
                    availability.BranchId == branchId &&
                    availability.IsActive &&
                    availability.DeletedAtUtc == null))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (services.Count != serviceIds.Length)
        {
            throw Validation(
                "services",
                "Select active services from the current salon.");
        }

        var employees = await _dbContext.Employees
            .AsNoTracking()
            .Include(item => item.BranchAssignments)
            .Include(item => item.Skills)
            .Where(item =>
                item.SalonId == salonId &&
                item.IsActive &&
                item.IsBookable &&
                item.DeletedAtUtc == null &&
                item.BranchAssignments.Any(assignment =>
                    assignment.BranchId == branchId &&
                    assignment.IsActive &&
                    assignment.DeletedAtUtc == null) &&
                item.Skills.Any(skill =>
                    serviceIds.Contains(skill.ServiceId) &&
                    skill.IsActive &&
                    skill.IsBookable &&
                    skill.DeletedAtUtc == null))
            .OrderBy(item => item.Code)
            .ToListAsync(cancellationToken);

        var result = new List<SlotServiceCandidateSet>(requests.Count);
        var requestIndex = 0;
        foreach (var request in requests)
        {
            var service = services[request.ServiceId];
            var candidates = employees
                .Where(employee =>
                    !request.PreferredEmployeeId.HasValue ||
                    employee.Id == request.PreferredEmployeeId.Value)
                .Select(employee => new
                {
                    Employee = employee,
                    Skill = employee.Skills.SingleOrDefault(skill =>
                        skill.ServiceId == service.Id &&
                        skill.IsActive &&
                        skill.IsBookable &&
                        skill.DeletedAtUtc == null)
                })
                .Where(item => item.Skill is not null)
                .Select(item => new SlotEmployeeCandidate(
                    service,
                    item.Employee,
                    item.Skill!,
                    item.Skill!.CustomDurationMinutes ?? service.DurationMinutes))
                .OrderBy(item => item.Employee.Code)
                .ToArray();

            if (candidates.Length == 0)
            {
                var field = request.PreferredEmployeeId.HasValue
                    ? $"services[{requestIndex}].preferredEmployeeId"
                    : $"services[{requestIndex}].serviceId";
                var message = request.PreferredEmployeeId.HasValue
                    ? "The preferred employee is not active, bookable, assigned to this branch and skilled for the service."
                    : "No active, bookable employee at this branch is skilled for the service.";
                throw Validation(field, message);
            }

            result.Add(new SlotServiceCandidateSet(service, candidates));
            requestIndex++;
        }

        return result;
    }

    private async Task<IReadOnlyCollection<EmployeeShift>> LoadShiftsAsync(
        long salonId,
        IReadOnlyCollection<long> employeeIds,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken) =>
        await _dbContext.EmployeeShifts
            .AsNoTracking()
            .Where(item =>
                employeeIds.Contains(item.EmployeeId) &&
                item.SalonId == salonId &&
                item.ShiftDate >= from &&
                item.ShiftDate <= to &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);

    private async Task<IReadOnlyCollection<EmployeeAvailabilityRule>> LoadAvailabilityRulesAsync(
        long salonId,
        long branchId,
        IReadOnlyCollection<long> employeeIds,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken) =>
        await _dbContext.EmployeeAvailabilityRules
            .AsNoTracking()
            .Where(item =>
                employeeIds.Contains(item.EmployeeId) &&
                item.SalonId == salonId &&
                item.EffectiveFrom <= to &&
                (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= from) &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                (!item.BranchId.HasValue || item.BranchId == branchId))
            .ToListAsync(cancellationToken);

    private async Task<IReadOnlyCollection<ExistingReservation>> LoadReservationsAsync(
        long salonId,
        IReadOnlyCollection<long> employeeIds,
        AppointmentBranchRuntime runtime,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var searchStartUtc = _runtimeResolver.ConvertLocalToUtc(
            runtime,
            from,
            TimeOnly.MinValue,
            "from");
        var searchEndUtc = _runtimeResolver.ConvertLocalToUtc(
            runtime,
            to.AddDays(1),
            TimeOnly.MinValue,
            "to");

        return await _dbContext.AppointmentServiceEmployees
            .AsNoTracking()
            .Where(item =>
                item.SalonId == salonId &&
                employeeIds.Contains(item.EmployeeId) &&
                item.DeletedAtUtc == null &&
                item.AppointmentService.DeletedAtUtc == null &&
                item.AppointmentService.Appointment.DeletedAtUtc == null &&
                item.AppointmentService.Appointment.Status != AppointmentStatuses.Cancelled &&
                item.AppointmentService.Appointment.Status != AppointmentStatuses.NoShow &&
                item.AssignedStartAtUtc < searchEndUtc &&
                item.AssignedEndAtUtc > searchStartUtc)
            .Select(item => new ExistingReservation(
                item.EmployeeId,
                item.AssignedStartAtUtc,
                item.AssignedEndAtUtc))
            .ToListAsync(cancellationToken);
    }

    private static IReadOnlyCollection<SlotCandidateCombination> BuildCandidateCombinations(
        IReadOnlyCollection<SlotServiceCandidateSet> serviceSets)
    {
        var sets = serviceSets.ToArray();
        var combinations = new List<SlotCandidateCombination>();
        var current = new SlotEmployeeCandidate[sets.Length];

        void Add(int index)
        {
            if (combinations.Count >= MaximumCandidateCombinations)
            {
                return;
            }
            if (index == sets.Length)
            {
                combinations.Add(new SlotCandidateCombination(current.ToArray()));
                return;
            }

            foreach (var employee in sets[index].Candidates)
            {
                current[index] = employee;
                Add(index + 1);
                if (combinations.Count >= MaximumCandidateCombinations)
                {
                    return;
                }
            }
        }

        Add(0);
        return combinations;
    }

    private static AppointmentSlotCombinationResult? TryBuildCombination(
        AppointmentBranchRuntime runtime,
        DateOnly date,
        DateTime localStart,
        SlotCandidateCombination combination,
        IReadOnlyCollection<EmployeeShift> shifts,
        IReadOnlyCollection<EmployeeAvailabilityRule> rules,
        IReadOnlyCollection<EmployeeTimeOff> approvedTimeOff,
        IReadOnlyCollection<ExistingReservation> reservations)
    {
        var cursor = localStart;
        var assignments = new List<AppointmentSlotAssignmentResult>(combination.Employees.Count);
        foreach (var candidate in combination.Employees)
        {
            var end = cursor.AddMinutes(candidate.DurationMinutes);
            var localStartTime = TimeOnly.FromDateTime(cursor);
            var localEndTime = TimeOnly.FromDateTime(end);
            if (DateOnly.FromDateTime(end) != date ||
                AppointmentTimeOffPolicy.Blocks(
                    candidate.Employee.Id,
                    runtime.BranchId,
                    date,
                    localStartTime,
                    localEndTime,
                    approvedTimeOff) ||
                !IsWithinWorkingWindow(
                    candidate.Employee.Id,
                    runtime.BranchId,
                    date,
                    localStartTime,
                    localEndTime,
                    shifts,
                    rules,
                    runtime.EmployeeAvailabilityEnabled) ||
                !TryConvertLocalToUtc(runtime, cursor, out var startAtUtc) ||
                !TryConvertLocalToUtc(runtime, end, out var endAtUtc) ||
                reservations.Any(item =>
                    item.EmployeeId == candidate.Employee.Id &&
                    startAtUtc < item.EndAtUtc &&
                    endAtUtc > item.StartAtUtc))
            {
                return null;
            }

            assignments.Add(new AppointmentSlotAssignmentResult(
                candidate.Service.Id,
                candidate.Service.Code,
                candidate.Service.NameEnglish,
                candidate.Service.NameArabic,
                candidate.Employee.Id,
                candidate.Employee.Code,
                candidate.Employee.NameEnglish,
                candidate.Employee.NameArabic,
                candidate.DurationMinutes,
                localStartTime,
                localEndTime,
                startAtUtc,
                endAtUtc));
            cursor = end;
        }

        var last = assignments[^1];
        return new AppointmentSlotCombinationResult(
            assignments.Sum(item => item.DurationMinutes),
            last.LocalEndTime,
            last.EndAtUtc,
            assignments);
    }

    private static bool IsWithinWorkingWindow(
        long employeeId,
        long branchId,
        DateOnly date,
        TimeOnly start,
        TimeOnly end,
        IReadOnlyCollection<EmployeeShift> shifts,
        IReadOnlyCollection<EmployeeAvailabilityRule> rules,
        bool availabilityEnabled)
    {
        var datedShifts = shifts
            .Where(item =>
                item.EmployeeId == employeeId &&
                item.ShiftDate == date)
            .ToArray();
        if (datedShifts.Length > 0)
        {
            return datedShifts.Any(item =>
                item.BranchId == branchId &&
                item.StartTime <= start &&
                item.EndTime >= end);
        }

        if (!availabilityEnabled) return true;

        var dayOfWeek = (int)date.DayOfWeek;
        var effectiveRules = rules
            .Where(item =>
                item.EmployeeId == employeeId &&
                item.DayOfWeek == dayOfWeek &&
                item.EffectiveFrom <= date &&
                (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= date))
            .ToArray();
        var available = effectiveRules.Any(item =>
            item.IsAvailable &&
            item.StartTime <= start &&
            item.EndTime >= end);
        var blocked = effectiveRules.Any(item =>
            !item.IsAvailable &&
            item.StartTime < end &&
            item.EndTime > start);
        return available && !blocked;
    }

    private static bool TryConvertLocalToUtc(
        AppointmentBranchRuntime runtime,
        DateTime local,
        out DateTime utc)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (runtime.TimeZone.IsInvalidTime(local) ||
            runtime.TimeZone.IsAmbiguousTime(local))
        {
            utc = default;
            return false;
        }

        utc = TimeZoneInfo.ConvertTimeToUtc(local, runtime.TimeZone);
        return true;
    }

    private static AppointmentSlotSearchResult EmptyResult(
        AppointmentBranchRuntime runtime,
        AppointmentSlotSearchCommand command) =>
        new(
            runtime.BranchId,
            runtime.BranchCode,
            runtime.BranchName,
            runtime.TimeZoneId,
            runtime.SlotIntervalMinutes,
            command.From,
            command.To,
            false,
            []);

    private static AppointmentValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    private sealed record SlotServiceCandidateSet(
        SalonService Service,
        IReadOnlyCollection<SlotEmployeeCandidate> Candidates);

    private sealed record SlotEmployeeCandidate(
        SalonService Service,
        EmployeeProfile Employee,
        EmployeeSkill Skill,
        int DurationMinutes);

    private sealed record SlotCandidateCombination(
        IReadOnlyCollection<SlotEmployeeCandidate> Employees);

    private sealed record ExistingReservation(
        long EmployeeId,
        DateTime StartAtUtc,
        DateTime EndAtUtc);
}
