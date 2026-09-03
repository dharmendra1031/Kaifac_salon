namespace Salon.Application.Features.Administration;

public static class AdministrationModulePermissionCodes
{
    public const string Manage = "settings.modules.manage";
}

public sealed record AdministrationModuleResult(
    long Id,
    string Code,
    string Name,
    string? Description,
    bool IsCore,
    bool IsAllowed,
    bool IsEnabled,
    IReadOnlyCollection<string> RequiredModuleCodes,
    long VersionNumber);

public sealed record AdministrationModuleInput(
    long ModuleId,
    bool IsEnabled,
    long VersionNumber);

public sealed record UpdateAdministrationModulesCommand(
    IReadOnlyCollection<AdministrationModuleInput> Modules);

public interface IAdministrationModuleManagementService
{
    Task<IReadOnlyCollection<AdministrationModuleResult>> GetModulesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AdministrationModuleResult>> UpdateModulesAsync(
        UpdateAdministrationModulesCommand command,
        CancellationToken cancellationToken = default);
}
