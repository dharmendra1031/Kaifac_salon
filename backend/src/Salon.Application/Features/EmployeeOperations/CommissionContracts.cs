namespace Salon.Application.Features.EmployeeOperations;

public static class CommissionPermissionCodes
{
    public const string View = "commission.view";
    public const string Manage = "commission.manage";
}

public sealed record CommissionItemOption(Guid Id, string Code, string Name);

public sealed record CommissionOptionsResult(
    IReadOnlyCollection<AttendanceBranchOption> Branches,
    IReadOnlyCollection<AttendanceEmployeeOption> Employees,
    IReadOnlyCollection<CommissionItemOption> Services,
    IReadOnlyCollection<CommissionItemOption> Products
);

public sealed record CommissionRuleResult(
    Guid Id,
    Guid? BranchId,
    Guid? EmployeeId,
    Guid? ServiceId,
    Guid? ProductId,
    string Code,
    string Name,
    string AppliesTo,
    string CalculationMethod,
    string Basis,
    decimal Value,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    bool IsActive,
    long VersionNumber
);

public sealed record SaveCommissionRuleCommand(
    Guid? BranchId,
    Guid? EmployeeId,
    Guid? ServiceId,
    Guid? ProductId,
    string Code,
    string Name,
    string AppliesTo,
    string CalculationMethod,
    string Basis,
    decimal Value,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    long? VersionNumber
);

public sealed record CommissionEarningResult(
    Guid Id,
    Guid BranchId,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    Guid InvoiceId,
    Guid InvoiceLineId,
    Guid? CommissionRuleId,
    Guid? ReversesCommissionId,
    DateOnly BusinessDate,
    string Status,
    string CalculationMethod,
    string Basis,
    decimal BasisAmount,
    decimal RuleValue,
    decimal ContributionPercentage,
    decimal CommissionAmount,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    DateTime EarnedAtUtc,
    string? Reason
);

public sealed record CommissionGenerationResult(
    int EligibleAssignments,
    int CreatedEarnings,
    decimal CreatedAmount,
    string CurrencyCode,
    int CurrencyDecimalDigits
);

public interface ICommissionManagementService
{
    Task<CommissionOptionsResult> GetOptionsAsync(CancellationToken token = default);
    Task<IReadOnlyCollection<CommissionRuleResult>> GetRulesAsync(
        bool includeInactive,
        CancellationToken token = default
    );
    Task<CommissionRuleResult> SaveRuleAsync(
        Guid? id,
        SaveCommissionRuleCommand command,
        CancellationToken token = default
    );
    Task<CommissionRuleResult> ChangeRuleStatusAsync(
        Guid id,
        bool isActive,
        long versionNumber,
        CancellationToken token = default
    );
    Task<IReadOnlyCollection<CommissionEarningResult>> GetEarningsAsync(
        Guid? branchId,
        Guid? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    );
    Task<CommissionGenerationResult> GenerateAsync(
        Guid branchId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    );
    Task<CommissionEarningResult> ReverseAsync(
        Guid id,
        string reason,
        CancellationToken token = default
    );
}

public sealed class CommissionValidationException(string message) : Exception(message);

public sealed class CommissionNotFoundException(string message) : Exception(message);

public sealed class CommissionConflictException(string message) : Exception(message);
