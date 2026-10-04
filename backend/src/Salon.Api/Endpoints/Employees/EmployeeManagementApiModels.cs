using Salon.Application.Features.Employees;

namespace Salon.Api.Endpoints.Employees;

public sealed record EmployeeBranchAssignmentRequest(long BranchId, bool IsPrimary)
{
    public EmployeeBranchAssignmentInput ToInput() => new(BranchId, IsPrimary);
}

public sealed record EmployeeSkillRequest(long ServiceId, int ProficiencyLevel, int? CustomDurationMinutes, bool IsBookable)
{
    public EmployeeSkillInput ToInput() => new(ServiceId, ProficiencyLevel, CustomDurationMinutes, IsBookable);
}

public sealed record CreateEmployeeRequest(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? Mobile,
    string? Email,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
    int Target,
    bool IsBookable,
    string? Notes,
    IReadOnlyCollection<EmployeeBranchAssignmentRequest>? Branches,
    IReadOnlyCollection<EmployeeSkillRequest>? Skills)
{
    public CreateEmployeeCommand ToCommand() => new(
        Code,
        NameEnglish,
        NameArabic,
        PhotoUrl,
        Mobile,
        Email,
        JobTitleEnglish,
        JobTitleArabic,
        HireDate,
        Target,
        IsBookable,
        Notes,
        Branches?.OfType<EmployeeBranchAssignmentRequest>().Select(item => item.ToInput()).ToArray() ?? [],
        Skills?.OfType<EmployeeSkillRequest>().Select(item => item.ToInput()).ToArray() ?? []);
}

public sealed record UpdateEmployeeRequest(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PhotoUrl,
    string? Mobile,
    string? Email,
    string? JobTitleEnglish,
    string? JobTitleArabic,
    DateOnly HireDate,
    int Target,
    bool IsBookable,
    string? Notes,
    IReadOnlyCollection<EmployeeBranchAssignmentRequest>? Branches,
    IReadOnlyCollection<EmployeeSkillRequest>? Skills,
    long VersionNumber)
{
    public UpdateEmployeeCommand ToCommand(long id) => new(
        id,
        Code,
        NameEnglish,
        NameArabic,
        PhotoUrl,
        Mobile,
        Email,
        JobTitleEnglish,
        JobTitleArabic,
        HireDate,
        Target,
        IsBookable,
        Notes,
        Branches?.OfType<EmployeeBranchAssignmentRequest>().Select(item => item.ToInput()).ToArray() ?? [],
        Skills?.OfType<EmployeeSkillRequest>().Select(item => item.ToInput()).ToArray() ?? [],
        VersionNumber);
}

public sealed record ChangeEmployeeStatusRequest(bool IsActive, long VersionNumber);

public sealed record SaveEmployeeAvailabilityRequest(
    long EmployeeId,
    long? BranchId,
    int DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsAvailable,
    long? VersionNumber)
{
    public CreateEmployeeAvailabilityRuleCommand ToCreateCommand() =>
        new(EmployeeId, BranchId, DayOfWeek, StartTime, EndTime, EffectiveFrom, EffectiveTo, IsAvailable);

    public UpdateEmployeeAvailabilityRuleCommand ToUpdateCommand(long id) =>
        new(id, EmployeeId, BranchId, DayOfWeek, StartTime, EndTime, EffectiveFrom, EffectiveTo, IsAvailable,
            VersionNumber ?? 0);
}

public sealed record SaveEmployeeShiftRequest(
    long EmployeeId,
    long BranchId,
    DateOnly ShiftDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    long? VersionNumber)
{
    public CreateEmployeeShiftCommand ToCreateCommand() =>
        new(EmployeeId, BranchId, ShiftDate, StartTime, EndTime, BreakMinutes);

    public UpdateEmployeeShiftCommand ToUpdateCommand(long id) =>
        new(id, EmployeeId, BranchId, ShiftDate, StartTime, EndTime, BreakMinutes, VersionNumber ?? 0);
}

public sealed record ChangeEmployeeScheduleStatusRequest(bool IsActive, long VersionNumber);

public static class EmployeeApiResponses
{
    //public static object Options(EmployeeOptionsResult result) => new
    //{
    //    result.TodayLocalDate,
    //    result.Branches,
    //    result.Services,
    //    result.CanManageMaster,
    //    result.PhoneCountryCode,
    //    result.PhoneMinLength,
    //    result.PhoneMaxLength
    //};

    public static object Options(EmployeeOptionsResult result) => new
    {
        result.TodayLocalDate,
        result.NextEmployeeCode,
        result.Branches,
        result.Services,
        result.CanManageMaster,
        result.PhoneCountryCode,
        result.PhoneMinLength,
        result.PhoneMaxLength
    };

    public static object Summary(EmployeeSummaryResult result) => result;
    public static object Details(EmployeeDetailsResult result) => result;
    public static object Availability(EmployeeAvailabilityRuleResult result) => result;
    public static object Shift(EmployeeShiftResult result) => result;
}
