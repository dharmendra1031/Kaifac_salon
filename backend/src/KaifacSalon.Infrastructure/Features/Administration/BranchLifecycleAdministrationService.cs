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
    AdministrationManagementService innerService)
    : IAdministrationManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly AdministrationManagementService _innerService = innerService;

    public Task<AdministrationOverviewResult> GetOverviewAsync(CancellationToken cancellationToken = default) =>
        _innerService.GetOverviewAsync(cancellationToken);

    public Task<AdministrationBranchResult> CreateBranchAsync(CreateAdministrationBranchCommand command, CancellationToken cancellationToken = default) =>
        _innerService.CreateBranchAsync(command, cancellationToken);

    public Task<AdministrationBranchResult> UpdateBranchAsync(UpdateAdministrationBranchCommand command, CancellationToken cancellationToken = default) =>
        _innerService.UpdateBranchAsync(command, cancellationToken);

    public async Task<AdministrationBranchResult> ChangeBranchStatusAsync(
        ChangeAdministrationBranchStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new AdministrationAuthenticationException();
        }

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
                              branch.SalonId == salonId &&
                              branch.DeletedAtUtc == null,
                    cancellationToken);
                if (!branchBelongsToSalon)
                {
                    throw new AdministrationNotFoundException("Branch was not found.");
                }

                var ownerAccess = await _dbContext.UserBranchAccess.SingleOrDefaultAsync(
                    access => access.UserId == userId && access.BranchId == command.Id,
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
                            UserId = userId,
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

                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                }

                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    public Task<AdministrationRoleResult> CreateRoleAsync(CreateAdministrationRoleCommand command, CancellationToken cancellationToken = default) =>
        _innerService.CreateRoleAsync(command, cancellationToken);

    public Task<AdministrationRoleResult> UpdateRoleAsync(UpdateAdministrationRoleCommand command, CancellationToken cancellationToken = default) =>
        _innerService.UpdateRoleAsync(command, cancellationToken);

    public Task<AdministrationRoleResult> ChangeRoleStatusAsync(ChangeAdministrationRoleStatusCommand command, CancellationToken cancellationToken = default) =>
        _innerService.ChangeRoleStatusAsync(command, cancellationToken);

    public Task<AdministrationUserResult> CreateUserAsync(CreateAdministrationUserCommand command, CancellationToken cancellationToken = default) =>
        _innerService.CreateUserAsync(command, cancellationToken);

    public Task<AdministrationUserResult> UpdateUserAsync(UpdateAdministrationUserCommand command, CancellationToken cancellationToken = default) =>
        _innerService.UpdateUserAsync(command, cancellationToken);

    public Task<AdministrationUserResult> ChangeUserStatusAsync(ChangeAdministrationUserStatusCommand command, CancellationToken cancellationToken = default) =>
        _innerService.ChangeUserStatusAsync(command, cancellationToken);

    public Task<AdministrationSalonSettingsResult> UpdateSalonSettingsAsync(UpdateAdministrationSalonSettingsCommand command, CancellationToken cancellationToken = default) =>
        _innerService.UpdateSalonSettingsAsync(command, cancellationToken);

    public Task<IReadOnlyCollection<AdministrationLanguageResult>> UpdateLanguagesAsync(UpdateAdministrationLanguagesCommand command, CancellationToken cancellationToken = default) =>
        _innerService.UpdateLanguagesAsync(command, cancellationToken);

    public Task<IReadOnlyCollection<AdministrationPaymentMethodResult>> UpdatePaymentMethodsAsync(UpdateAdministrationPaymentMethodsCommand command, CancellationToken cancellationToken = default) =>
        _innerService.UpdatePaymentMethodsAsync(command, cancellationToken);
}
