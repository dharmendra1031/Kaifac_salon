using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    private async Task EnsureBranchCanBeDeactivatedAsync(
        AdministrationScope scope,
        long branchId,
        CancellationToken cancellationToken)
    {
        var branchExists = await _dbContext.Branches.AsNoTracking().AnyAsync(
            branch => branch.Id == branchId &&
                      branch.SalonId == scope.SalonId &&
                      branch.DeletedAtUtc == null,
            cancellationToken);
        if (!branchExists)
            throw new AdministrationNotFoundException("Branch was not found.");

        var hasActiveScopedRoles = await _dbContext.UserRoleAssignments.AsNoTracking().AnyAsync(
            assignment => assignment.SalonId == scope.SalonId &&
                          assignment.BranchId == branchId &&
                          assignment.ScopeType == AdministrationScopeTypes.Branch &&
                          assignment.IsActive,
            cancellationToken);
        if (hasActiveScopedRoles)
        {
            throw new AdministrationConflictException(
                "Remove active branch-scoped role assignments before deactivating this branch.");
        }

        var hasEnabledTaxRates = await _dbContext.TaxRates.AsNoTracking().AnyAsync(
            rate => rate.BranchId == branchId && rate.IsEnabled,
            cancellationToken);
        if (hasEnabledTaxRates)
        {
            throw new AdministrationConflictException(
                "Disable branch-scoped tax rates before deactivating this branch.");
        }

        var hasActiveNotificationTemplates = await _dbContext.NotificationTemplates.AsNoTracking().AnyAsync(
            template => template.SalonId == scope.SalonId &&
                        template.BranchId == branchId &&
                        template.IsActive &&
                        template.DeletedAtUtc == null,
            cancellationToken);
        if (hasActiveNotificationTemplates)
        {
            throw new AdministrationConflictException(
                "Deactivate branch-scoped notification templates before deactivating this branch.");
        }
    }

    private async Task EnsureCurrentUserDefaultBranchAccessAsync(
        AdministrationScope scope,
        long? preferredBranchId,
        CancellationToken cancellationToken)
    {
        var accesses = await _dbContext.UserBranchAccess
            .Include(access => access.Branch)
            .Where(access => access.UserId == scope.UserId)
            .ToListAsync(cancellationToken);

        var activeAccesses = accesses
            .Where(access => access.IsActive &&
                             access.Branch.SalonId == scope.SalonId &&
                             access.Branch.IsActive &&
                             access.Branch.DeletedAtUtc == null)
            .OrderBy(access => access.Branch.Name)
            .ToList();

        if (activeAccesses.Count == 0)
        {
            var fallbackBranch = await _dbContext.Branches
                .Where(branch => branch.SalonId == scope.SalonId &&
                                 branch.IsActive &&
                                 branch.DeletedAtUtc == null)
                .OrderBy(branch => branch.Name)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new AdministrationConflictException(
                    "The salon must keep at least one active branch.");

            var fallbackAccess = accesses.SingleOrDefault(
                access => access.BranchId == fallbackBranch.Id);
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
            access.IsDefault = access == selectedDefault;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
