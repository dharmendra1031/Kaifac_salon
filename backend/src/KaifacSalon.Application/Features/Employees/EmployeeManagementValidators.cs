using System.Net.Mail;
using System.Text.RegularExpressions;

namespace KaifacSalon.Application.Features.Employees;

public static partial class EmployeeManagementValidators
{
    private const int MaximumNameLength = 160;

    public static void ValidateAndThrow(CreateEmployeeCommand command) =>
        ThrowIfInvalid(ValidateEmployee(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.PhotoUrl,
            command.Mobile,
            command.Email,
            command.JobTitleEnglish,
            command.JobTitleArabic,
            command.HireDate,
            command.Notes,
            command.Branches,
            command.Skills,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateEmployeeCommand command) =>
        ThrowIfInvalid(ValidateEmployee(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.PhotoUrl,
            command.Mobile,
            command.Email,
            command.JobTitleEnglish,
            command.JobTitleArabic,
            command.HireDate,
            command.Notes,
            command.Branches,
            command.Skills,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeEmployeeStatusCommand command) =>
        ValidateVersionAndThrow(command.VersionNumber);

    public static void ValidateAndThrow(CreateEmployeeAvailabilityRuleCommand command) =>
        ThrowIfInvalid(ValidateAvailability(
            command.EmployeeId,
            command.DayOfWeek,
            command.StartTime,
            command.EndTime,
            command.EffectiveFrom,
            command.EffectiveTo,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateEmployeeAvailabilityRuleCommand command) =>
        ThrowIfInvalid(ValidateAvailability(
            command.EmployeeId,
            command.DayOfWeek,
            command.StartTime,
            command.EndTime,
            command.EffectiveFrom,
            command.EffectiveTo,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeEmployeeAvailabilityStatusCommand command) =>
        ValidateVersionAndThrow(command.VersionNumber);

    public static void ValidateAndThrow(CreateEmployeeShiftCommand command) =>
        ThrowIfInvalid(ValidateShift(
            command.EmployeeId,
            command.BranchId,
            command.ShiftDate,
            command.StartTime,
            command.EndTime,
            command.BreakMinutes,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateEmployeeShiftCommand command) =>
        ThrowIfInvalid(ValidateShift(
            command.EmployeeId,
            command.BranchId,
            command.ShiftDate,
            command.StartTime,
            command.EndTime,
            command.BreakMinutes,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeEmployeeShiftStatusCommand command) =>
        ValidateVersionAndThrow(command.VersionNumber);

    private static Dictionary<string, string[]> ValidateEmployee(
        string code,
        string nameEnglish,
        string nameArabic,
        string? photoUrl,
        string? mobile,
        string? email,
        string? jobTitleEnglish,
        string? jobTitleArabic,
        DateOnly hireDate,
        string? notes,
        IReadOnlyCollection<EmployeeBranchAssignmentInput> branches,
        IReadOnlyCollection<EmployeeSkillInput> skills,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateCode(code, errors);
        ValidateRequired(nameEnglish, nameof(nameEnglish), "English name", MaximumNameLength, errors);
        ValidateRequired(nameArabic, nameof(nameArabic), "Arabic name", MaximumNameLength, errors);
        ValidateOptional(photoUrl, nameof(photoUrl), "Photo URL", 500, errors);
        ValidateOptional(jobTitleEnglish, nameof(jobTitleEnglish), "English job title", 120, errors);
        ValidateOptional(jobTitleArabic, nameof(jobTitleArabic), "Arabic job title", 120, errors);
        ValidateOptional(notes, nameof(notes), "Notes", 2000, errors);

        var normalizedMobile = mobile?.Trim() ?? string.Empty;
        if (normalizedMobile.Length > 30 || (normalizedMobile.Length > 0 && !PhonePattern().IsMatch(normalizedMobile)))
        {
            errors[nameof(mobile)] = ["Enter a valid phone number containing digits and an optional leading plus sign."];
        }

        var normalizedEmail = email?.Trim() ?? string.Empty;
        if (normalizedEmail.Length > 254 || (normalizedEmail.Length > 0 && !IsValidEmail(normalizedEmail)))
        {
            errors[nameof(email)] = ["Enter a valid email address."];
        }

        if (hireDate < new DateOnly(1900, 1, 1) || hireDate > DateOnly.FromDateTime(DateTime.UtcNow.AddYears(2)))
        {
            errors[nameof(hireDate)] = ["Hire date must be between 1900 and two years from today."];
        }

        if (branches.Count == 0)
        {
            errors[nameof(branches)] = ["Assign at least one branch."];
        }
        else
        {
            if (branches.Any(item => item.BranchId == Guid.Empty))
            {
                errors[nameof(branches)] = ["Every branch assignment must contain a valid branch."];
            }
            else if (branches.Select(item => item.BranchId).Distinct().Count() != branches.Count)
            {
                errors[nameof(branches)] = ["The same branch cannot be assigned more than once."];
            }
            else if (branches.Count(item => item.IsPrimary) != 1)
            {
                errors[nameof(branches)] = ["Exactly one assigned branch must be marked as primary."];
            }
        }

        if (skills.Select(item => item.ServiceId).Distinct().Count() != skills.Count)
        {
            errors[nameof(skills)] = ["The same service skill cannot be assigned more than once."];
        }
        else if (skills.Any(item => item.ServiceId == Guid.Empty || item.ProficiencyLevel is < 1 or > 5 ||
                                    (item.CustomDurationMinutes.HasValue && item.CustomDurationMinutes is < 5 or > 720)))
        {
            errors[nameof(skills)] = ["Each skill requires a valid service, proficiency from 1 to 5 and optional duration from 5 to 720 minutes."];
        }

        if (versionNumber is long version)
        {
            ValidateVersion(version, errors);
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateAvailability(
        Guid employeeId,
        int dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (employeeId == Guid.Empty) errors[nameof(employeeId)] = ["Employee is required."];
        if (dayOfWeek is < 0 or > 6) errors[nameof(dayOfWeek)] = ["Day of week must be between 0 and 6."];
        if (startTime >= endTime) errors[nameof(endTime)] = ["End time must be later than start time."];
        if (effectiveTo.HasValue && effectiveTo.Value < effectiveFrom)
        {
            errors[nameof(effectiveTo)] = ["Effective end date cannot be earlier than the start date."];
        }
        if (versionNumber is long version) ValidateVersion(version, errors);
        return errors;
    }

    private static Dictionary<string, string[]> ValidateShift(
        Guid employeeId,
        Guid branchId,
        DateOnly shiftDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int breakMinutes,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (employeeId == Guid.Empty) errors[nameof(employeeId)] = ["Employee is required."];
        if (branchId == Guid.Empty) errors[nameof(branchId)] = ["Branch is required."];
        if (startTime >= endTime) errors[nameof(endTime)] = ["End time must be later than start time."];
        var durationMinutes = (int)(endTime.ToTimeSpan() - startTime.ToTimeSpan()).TotalMinutes;
        if (breakMinutes < 0 || breakMinutes >= durationMinutes)
        {
            errors[nameof(breakMinutes)] = ["Break minutes must be zero or less than the shift duration."];
        }
        if (shiftDate < DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-2)) ||
            shiftDate > DateOnly.FromDateTime(DateTime.UtcNow.AddYears(3)))
        {
            errors[nameof(shiftDate)] = ["Shift date must be within the supported five-year scheduling window."];
        }
        if (versionNumber is long version) ValidateVersion(version, errors);
        return errors;
    }

    private static void ValidateCode(string code, IDictionary<string, string[]> errors)
    {
        var normalized = code?.Trim() ?? string.Empty;
        if (normalized.Length == 0) errors[nameof(code)] = ["Code is required."];
        else if (normalized.Length > 50) errors[nameof(code)] = ["Code cannot exceed 50 characters."];
        else if (!CodePattern().IsMatch(normalized)) errors[nameof(code)] = ["Code can contain letters, numbers, hyphens and underscores only."];
    }

    private static void ValidateRequired(string? value, string fieldName, string label, int maximumLength, IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0) errors[fieldName] = [$"{label} is required."];
        else if (normalized.Length > maximumLength) errors[fieldName] = [$"{label} cannot exceed {maximumLength} characters."];
    }

    private static void ValidateOptional(string? value, string fieldName, string label, int maximumLength, IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > maximumLength)
        {
            errors[fieldName] = [$"{label} cannot exceed {maximumLength} characters."];
        }
    }

    private static void ValidateVersionAndThrow(long versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateVersion(versionNumber, errors);
        ThrowIfInvalid(errors);
    }

    private static void ValidateVersion(long versionNumber, IDictionary<string, string[]> errors)
    {
        if (versionNumber < 1) errors[nameof(versionNumber)] = ["A valid record version is required."];
    }

    private static bool IsValidEmail(string value)
    {
        try
        {
            return new MailAddress(value).Address.Equals(value, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static void ThrowIfInvalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new EmployeeManagementValidationException(errors);
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();

    [GeneratedRegex("^\\+?[0-9]{7,15}$", RegexOptions.CultureInvariant)]
    private static partial Regex PhonePattern();
}
