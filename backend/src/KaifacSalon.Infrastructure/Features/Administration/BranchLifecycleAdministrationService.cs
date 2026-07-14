using System.Data;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Administration;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Administration;

public sealed class BranchLifecycleAdministrationService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    AdministrationManagementService innerService,
    AdministrationOverviewReader overviewReader)
    : IAdministrationManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly AdministrationManagementService _innerService = innerService;
    private readonly AdministrationOverviewReader _overviewReader = overviewReader;

    public Task<AdministrationOverviewResult> GetOverviewAsync(
        CancellationToken cancellationToken = default) =>
        _overviewReader.GetAsync(cancellationToken);

    public async Task<AdministrationBranchResult> CreateBranchAsync(
        CreateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default)
    {
        var result = await _innerService.CreateBranchAsync(command, cancellationToken);
        var scope = GetScope();
        await EnsureCurrentUserDefaultBranchAccessAsync(
            scope,
            preferredBranchId: result.Id,
            cancellationToken);
        return result;
    }

    public Task<AdministrationBranchResult> UpdateBranchAsync(
        UpdateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateBranchAsync(command, cancellationToken);

    public async Task<AdministrationBranchResult> ChangeBranchStatusAsync(
        ChangeAdministrationBranchStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                var branchBelongsToSalon = await _dbContext.Branches.AsNoTracking().AnyAsync(
                    branch => branch.Id == command.Id &&
                              branch.SalonId == scope.SalonId &&
                              branch.DeletedAtUtc == null,
                    cancellationToken);
                if (!branchBelongsToSalon)
                {
                    throw new AdministrationNotFoundException("Branch was not found.");
                }

                var ownerAccess = await _dbContext.UserBranchAccess.SingleOrDefaultAsync(
                    access => access.UserId == scope.UserId && access.BranchId == command.Id,
                    cancellationToken);

                if (!command.IsActive && ownerAccess is not null)
                {
                    ownerAccess.IsActive = false;
                    ownerAccess.IsDefault = false;
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                var result = await _innerService.ChangeBranchStatusAsync(command, cancellationToken);

                if (command.IsActive)
                {
                    if (ownerAccess is null)
                    {
                        _dbContext.UserBranchAccess.Add(new UserBranchAccess
                        {
                            UserId = scope.UserId,
                            BranchId = command.Id,
                            IsDefault = false,
                            IsActive = true
                        });
                    }
                    else
                    {
                        ownerAccess.IsActive = true;
                    }

                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                await EnsureCurrentUserDefaultBranchAccessAsync(
                    scope,
                    preferredBranchId: command.IsActive ? command.Id : null,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                await RollbackAndClearAsync(transaction);
                throw;
            }
        });
    }

    public Task<AdministrationRoleResult> CreateRoleAsync(
        CreateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateRoleAsync(command, cancellationToken);

    public Task<AdministrationRoleResult> UpdateRoleAsync(
        UpdateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateRoleAsync(command, cancellationToken);

    public Task<AdministrationRoleResult> ChangeRoleStatusAsync(
        ChangeAdministrationRoleStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ChangeRoleStatusAsync(command, cancellationToken);

    public Task<AdministrationUserResult> CreateUserAsync(
        CreateAdministrationUserCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateUserAsync(command, cancellationToken);

    public async Task<AdministrationUserResult> UpdateUserAsync(
        UpdateAdministrationUserCommand command,
        CancellationToken cancellationToken = default)
    {
        var result = await _innerService.UpdateUserAsync(command, cancellationToken);
        if (result.IsActive)
        {
            return result;
        }

        var scope = GetScope();
        var user = await LoadUserAsync(scope.SalonId, command.Id, cancellationToken);
        foreach (var access in user.BranchAccess)
        {
            access.IsActive = false;
            access.IsDefault = false;
        }
        foreach (var assignment in user.RoleAssignments)
        {
            assignment.IsActive = false;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapUser(user, scope.UserId);
    }

    public async Task<AdministrationUserResult> ChangeUserStatusAsync(
        ChangeAdministrationUserStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!command.IsActive)
        {
            return await _innerService.ChangeUserStatusAsync(command, cancellationToken);
        }

        var scope = GetScope();
        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                _ = await _innerService.ChangeUserStatusAsync(command, cancellationToken);
                var user = await LoadUserAsync(scope.SalonId, command.Id, cancellationToken);

                var activeBranchAccess = user.BranchAccess
                    .Where(access =>
                        access.Branch.SalonId == scope.SalonId &&
                        access.Branch.IsActive &&
                        access.Branch.DeletedAtUtc == null)
                    .ToArray();
                if (activeBranchAccess.Length == 0)
                {
                    throw new AdministrationConflictException(
                        "Assign at least one active branch before activating this user.");
                }

                foreach (var access in user.BranchAccess)
                {
                    access.IsActive = activeBranchAccess.Contains(access);
                }

                var defaultAccess = activeBranchAccess.FirstOrDefault(access => access.IsDefault)
                    ?? activeBranchAccess[0];
                foreach (var access in user.BranchAccess)
                {
                    access.IsDefault = access == defaultAccess;
                }

                var activeBranchIds = activeBranchAccess
                    .Select(access => access.BranchId)
                    .ToHashSet();
                foreach (var assignment in user.RoleAssignments)
                {
                    assignment.IsActive = assignment.Role.IsActive &&
                        assignment.Role.DeletedAtUtc == null &&
                        (assignment.ScopeType == AdministrationScopeTypes.Salon ||
                         assignment.BranchId is Guid branchId && activeBranchIds.Contains(branchId));
                }

                if (!user.RoleAssignments.Any(assignment => assignment.IsActive))
                {
                    throw new AdministrationConflictException(
                        "Assign at least one active role before activating this user.");
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return MapUser(user, scope.UserId);
            }
            catch
            {
                await RollbackAndClearAsync(transaction);
                throw;
            }
        });
    }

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

    private async Task EnsureCurrentUserDefaultBranchAccessAsync(
        AdministrationScope scope,
        Guid? preferredBranchId,
        CancellationToken cancellationToken)
    {
        var accesses = await _dbContext.UserBranchAccess
            .Include(access => access.Branch)
            .Where(access => access.UserId == scope.UserId)
            .ToListAsync(cancellationToken);

        var activeAccesses = accesses
            .Where(access =>
                access.IsActive &&
                access.Branch.SalonId == scope.SalonId &&
                access.Branch.IsActive &&
                access.Branch.DeletedAtUtc == null)
            .OrderBy(access => access.Branch.Name)
            .ToList();

        if (activeAccesses.Count == 0)
        {
            var fallbackBranch = await _dbContext.Branches
                .Where(branch =>
                    branch.SalonId == scope.SalonId &&
                    branch.IsActive &&
                    branch.DeletedAtUtc == null)
                .OrderBy(branch => branch.Name)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new AdministrationConflictException(
                    "The salon must keep at least one active branch.");

            var fallbackAccess = accesses.SingleOrDefault(access => access.BranchId == fallbackBranch.Id);
            if (fallbackAccess is null)
            {
                fallbackAccess = new UserBranchAccess
                {
                    UserId = scope.UserId,
                    BranchId = fallbackBranch.Id,
                    IsActive = true,
                    IsDefault = true
                };
                _dbContext.UserBranchAccess.Add(fallbackAccess);
                accesses.Add(fallbackAccess);
            }
            else
            {
                fallbackAccess.IsActive = true;
                fallbackAccess.IsDefault = true;
            }

            activeAccesses.Add(fallbackAccess);
        }

        var selectedDefault = activeAccesses.FirstOrDefault(access => access.IsDefault)
            ?? activeAccesses.FirstOrDefault(access => access.BranchId == preferredBranchId)
            ?? activeAccesses[0];

        foreach (var access in accesses)
        {
            access.IsDefault = access == selectedDefault;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<AppUser> LoadUserAsync(
        Guid salonId,
        Guid userId,
        CancellationToken cancellationToken) =>
        await _dbContext.AppUsers
            .Include(item => item.BranchAccess)
                .ThenInclude(item => item.Branch)
            .Include(item => item.RoleAssignments)
                .ThenInclude(item => item.Role)
            .Include(item => item.RoleAssignments)
                .ThenInclude(item => item.Branch)
            .SingleAsync(
                item => item.Id == userId &&
                        item.SalonId == salonId &&
                        item.DeletedAtUtc == null,
                cancellationToken);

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

    private async Task RollbackAndClearAsync(
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch
        {
        }

        _dbContext.ChangeTracker.Clear();
    }

    private static AdministrationUserResult MapUser(AppUser item, Guid currentUserId) => new(
        item.Id,
        item.FullName,
        item.EmailNormalized,
        item.PhoneNormalized,
        item.UserType,
        item.Id == currentUserId,
        item.IsActive,
        item.VersionNumber,
        item.BranchAccess
            .OrderByDescending(access => access.IsDefault)
            .ThenBy(access => access.Branch.Name)
            .Select(access => new AdministrationUserBranchResult(
                access.BranchId,
                access.Branch.Code,
                access.Branch.Name,
                access.IsDefault,
                access.IsActive))
            .ToArray(),
        item.RoleAssignments
            .OrderBy(assignment => assignment.Role.Name)
            .Select(assignment => new AdministrationUserRoleResult(
                assignment.Id,
                assignment.RoleId,
                assignment.Role.Code,
                assignment.Role.Name,
                assignment.ScopeType,
                assignment.ScopeId,
                assignment.BranchId,
                assignment.Branch?.Name,
                assignment.IsActive))
            .ToArray());

    private sealed record AdministrationScope(Guid UserId, Guid SalonId);
}
