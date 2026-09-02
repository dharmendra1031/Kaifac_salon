namespace Salon.Application.Features.EmployeeOperations;

public static class CommissionPermissionCodes
{
    public const string View = "commission.view";
    public const string Manage = "commission.manage";
}

public sealed record CommissionItemOption(long Id, string Code, string Name);

public sealed record CommissionOptionsResult(
    IReadOnlyCollection<AttendanceBranchOption> Branches,
    IReadOnlyCollection<AttendanceEmployeeOption> Employees,
    IReadOnlyCollection<CommissionItemOption> Services,
    IReadOnlyCollection<CommissionItemOption> Products
);

public sealed record CommissionRuleResult(
    long Id,
    long? BranchId,
    long? EmployeeId,
    long? ServiceId,
    long? ProductId,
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
    long? BranchId,
    long? EmployeeId,
    long? ServiceId,
    long? ProductId,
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
    long Id,
    long BranchId,
    long EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    long InvoiceId,
    long InvoiceLineId,
    long? CommissionRuleId,
    long? ReversesCommissionId,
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
        long? id,
        SaveCommissionRuleCommand command,
        CancellationToken token = default
    );
    Task<CommissionRuleResult> ChangeRuleStatusAsync(
        long id,
        bool isActive,
        long versionNumber,
        CancellationToken token = default
    );
    Task<IReadOnlyCollection<CommissionEarningResult>> GetEarningsAsync(
        long? branchId,
        long? employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    );
    Task<CommissionGenerationResult> GenerateAsync(
        long branchId,
        DateOnly from,
        DateOnly to,
        CancellationToken token = default
    );
    Task<CommissionEarningResult> ReverseAsync(
        long id,
        string reason,
        CancellationToken token = default
    );
}

public sealed class CommissionValidationException(string message) : Exception(message);

public sealed class CommissionNotFoundException(string message) : Exception(message);

public sealed class CommissionConflictException(string message) : Exception(message);
