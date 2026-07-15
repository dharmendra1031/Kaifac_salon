using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Administration;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Administration;

public sealed class AdministrationSelfLockoutService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    SalonSettingsPermissionAdministrationService innerService)
    : IAdministrationManagementService
{
    private static readonly string[] RequiredConsolePermissions =
    [
        AdministrationPermissionCodes.UsersView,
        AdministrationPermissionCodes.UsersManage,
        AdministrationPermissionCodes.RolesManage,
        AdministrationPermissionCodes.BranchesView,
        AdministrationPermissionCodes.BranchesManage,
        AdministrationPermissionCodes.CurrencyManage,
        AdministrationPermissionCodes.TaxManage,
        AdministrationPermissionCodes.PaymentsManage,
        AdministrationPermissionCodes.LanguagesManage,
        AdministrationPermissionCodes.BranchSettingsManage,
        FoundationSettingsPermissionCodes.NotificationTemplatesManage
    ];

    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly SalonSettingsPermissionAdministrationService _innerService = innerService;

    public Task<AdministrationOverviewResult> GetOverviewAsync(
        CancellationToken cancellationToken = default) =>
        _innerService.GetOverviewAsync(cancellationToken);

    public Task<AdministrationBranchResult> CreateBranchAsync(
        CreateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateBranchAsync(command, cancellationToken);

    public Task<AdministrationBranchResult> UpdateBranchAsync(
        UpdateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateBranchAsync(command, cancellationToken);

    public Task<AdministrationBranchResult> ChangeBranchStatusAsync(
        ChangeAdministrationBranchStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ChangeBranchStatusAsync(command, cancellationToken);

    public Task<AdministrationRoleResult> CreateRoleAsync(
        CreateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateRoleAsync(command, cancellationToken);

    public async Task<AdministrationRoleResult> UpdateRoleAsync(
        UpdateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        var assignedToCurrentUser = await _dbContext.UserRoleAssignments.AsNoTracking().AnyAsync(
            assignment => assignment.UserId == scope.UserId &&
                          assignment.SalonId == scope.SalonId &&
                          assignment.RoleId == command.Id &&
                          assignment.IsActive &&
                          assignment.ScopeType == AdministrationScopeTypes.Salon &&
                          assignment.ScopeId == scope.SalonId,
            cancellationToken);

        if (assignedToCurrentUser)
        {
            var desiredPermissionCodes = await _dbContext.Permissions.AsNoTracking()
                .Where(permission => command.PermissionIds.Contains(permission.Id) &&
                                     permission.IsActive &&
                                     permission.DeletedAtUtc == null)
                .Select(permission => permission.Code)
                .ToListAsync(cancellationToken);

            var otherRolePermissionCodes = await (
                from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
                join role in _dbContext.Roles.AsNoTracking()
                    on assignment.RoleId equals role.Id
                join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                    on role.Id equals rolePermission.RoleId
                join permission in _dbContext.Permissions.AsNoTracking()
                    on rolePermission.PermissionId equals permission.Id
                where assignment.UserId == scope.UserId &&
                      assignment.SalonId == scope.SalonId &&
                      assignment.RoleId != command.Id &&
                      assignment.IsActive &&
                      assignment.ScopeType == AdministrationScopeTypes.Salon &&
                      assignment.ScopeId == scope.SalonId &&
                      role.SalonId == scope.SalonId &&
                      role.IsActive &&
                      role.DeletedAtUtc == null &&
                      permission.IsActive &&
                      permission.DeletedAtUtc == null
                select permission.Code)
                .Distinct()
                .ToListAsync(cancellationToken);

            var effectivePermissions = desiredPermissionCodes
                .Concat(otherRolePermissionCodes)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missingPermissions = RequiredConsolePermissions
                .Where(permission => !effectivePermissions.Contains(permission))
                .ToArray();

            if (missingPermissions.Length > 0)
            {
                throw new AdministrationConflictException(
                    $"This role update would remove your own Administration Console access. Missing permissions: {string.Join(", ", missingPermissions)}.");
            }
        }

        return await _innerService.UpdateRoleAsync(command, cancellationToken);
    }

    public Task<AdministrationRoleResult> ChangeRoleStatusAsync(
        ChangeAdministrationRoleStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ChangeRoleStatusAsync(command, cancellationToken);

    public Task<AdministrationUserResult> CreateUserAsync(
        CreateAdministrationUserCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateUserAsync(command, cancellationToken);

    public Task<AdministrationUserResult> UpdateUserAsync(
        UpdateAdministrationUserCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateUserAsync(command, cancellationToken);

    public Task<AdministrationUserResult> ChangeUserStatusAsync(
        ChangeAdministrationUserStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ChangeUserStatusAsync(command, cancellationToken);

    public Task<AdministrationSalonSettingsResult> UpdateSalonSettingsAsync(
        UpdateAdministrationSalonSettingsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateSalonSettingsAsync(command, cancellationToken);

    public Task<IReadOnlyCollection<AdministrationLanguageResult>> UpdateLanguagesAsync(
        UpdateAdministrationLanguagesCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateLanguagesAsync(command, cancellationToken);

    public Task<IReadOnlyCollection<AdministrationPaymentMethodResult>> UpdatePaymentMethodsAsync(
        UpdateAdministrationPaymentMethodsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdatePaymentMethodsAsync(command, cancellationToken);

    private AdministrationScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new AdministrationAuthenticationException();
        }

        return new AdministrationScope(userId, salonId);
    }

    private sealed record AdministrationScope(Guid UserId, Guid SalonId);
}
