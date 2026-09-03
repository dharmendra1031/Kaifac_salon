using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    public async Task<AdministrationBranchResult> CreateBranchAsync(
        CreateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.BranchesManage, cancellationToken);

        var salon = await _dbContext.Salons
            .Include(item => item.Settings)
            .SingleOrDefaultAsync(item => item.Id == scope.SalonId && item.DeletedAtUtc == null, cancellationToken)
            ?? throw new AdministrationConflictException("Salon settings are not configured.");

        var timeZoneId = NormalizeOptional(command.TimeZoneId) ?? salon.Settings.TimeZoneId;
        ValidateTimeZone(timeZoneId);
        var branch = new Branch
        {
            SalonId = scope.SalonId,
            Code = NormalizeCode(command.Code),
            Name = NormalizeRequired(command.Name),
            CoverImageUrl = NormalizeOptional(command.CoverImageUrl),
            GalleryImageUrlsJson = NormalizeOptional(command.GalleryImageUrlsJson),
            Phone = NormalizeOptional(command.Phone),
            Email = NormalizeEmail(command.Email),
            AddressLine1 = NormalizeOptional(command.AddressLine1),
            AddressLine2 = NormalizeOptional(command.AddressLine2),
            Locality = NormalizeOptional(command.Locality),
            AdministrativeArea = NormalizeOptional(command.AdministrativeArea),
            PostalCode = NormalizeOptional(command.PostalCode),
            CountryCode = salon.Settings.CountryCode,
            TimeZoneId = timeZoneId,
            CreatedByUserId = scope.UserId
        };

        _dbContext.Branches.Add(branch);
        _dbContext.BranchSettings.Add(new BranchSettings
        {
            BranchId = branch.Id,
            CreatedByUserId = scope.UserId
        });
        _dbContext.UserBranchAccess.Add(new UserBranchAccess
        {
            UserId = scope.UserId,
            BranchId = branch.Id,
            IsDefault = false,
            IsActive = true
        });
        AddAudit(scope, branch.Id, "BRANCH_CREATED", nameof(Branch), branch.Id, new { branch.Code, branch.Name });

        await SaveWithHandlingAsync(cancellationToken);
        return MapBranch(branch);
    }

    public async Task<AdministrationBranchResult> UpdateBranchAsync(
        UpdateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.BranchesManage, cancellationToken);
        var branch = await GetBranchAsync(scope.SalonId, command.Id, true, cancellationToken);
        EnsureVersion(branch.VersionNumber, command.VersionNumber);
        SetOriginalVersion(branch, command.VersionNumber);

        var timeZoneId = NormalizeOptional(command.TimeZoneId) ?? branch.TimeZoneId;
        ValidateTimeZone(timeZoneId);
        branch.Code = NormalizeCode(command.Code);
        branch.Name = NormalizeRequired(command.Name);
        branch.CoverImageUrl = NormalizeOptional(command.CoverImageUrl);
        branch.GalleryImageUrlsJson = NormalizeOptional(command.GalleryImageUrlsJson);
        branch.Phone = NormalizeOptional(command.Phone);
        branch.Email = NormalizeEmail(command.Email);
        branch.AddressLine1 = NormalizeOptional(command.AddressLine1);
        branch.AddressLine2 = NormalizeOptional(command.AddressLine2);
        branch.Locality = NormalizeOptional(command.Locality);
        branch.AdministrativeArea = NormalizeOptional(command.AdministrativeArea);
        branch.PostalCode = NormalizeOptional(command.PostalCode);
        branch.TimeZoneId = timeZoneId;
        branch.UpdatedByUserId = scope.UserId;
        AddAudit(scope, branch.Id, "BRANCH_UPDATED", nameof(Branch), branch.Id, new { branch.Code, branch.Name });

        await SaveWithHandlingAsync(cancellationToken);
        return MapBranch(branch);
    }

    public async Task<AdministrationBranchResult> ChangeBranchStatusAsync(
        ChangeAdministrationBranchStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.BranchesManage, cancellationToken);
        var branch = await GetBranchAsync(scope.SalonId, command.Id, true, cancellationToken);
        EnsureVersion(branch.VersionNumber, command.VersionNumber);

        if (!command.IsActive)
        {
            if (scope.BranchId == branch.Id)
                throw new AdministrationConflictException("Switch away from this branch before deactivating it.");
            var hasActiveAccess = await _dbContext.UserBranchAccess.AsNoTracking().AnyAsync(
                item => item.BranchId == branch.Id && item.IsActive, cancellationToken);
            if (hasActiveAccess)
                throw new AdministrationConflictException("Remove active user branch access before deactivating this branch.");
            var remainingActive = await _dbContext.Branches.AsNoTracking().CountAsync(
                item => item.SalonId == scope.SalonId && item.Id != branch.Id && item.IsActive && item.DeletedAtUtc == null,
                cancellationToken);
            if (remainingActive == 0)
                throw new AdministrationConflictException("The salon must keep at least one active branch.");
        }

        SetOriginalVersion(branch, command.VersionNumber);
        branch.IsActive = command.IsActive;
        branch.UpdatedByUserId = scope.UserId;
        AddAudit(scope, branch.Id, command.IsActive ? "BRANCH_ACTIVATED" : "BRANCH_DEACTIVATED",
            nameof(Branch), branch.Id, new { branch.Code });
        await SaveWithHandlingAsync(cancellationToken);
        return MapBranch(branch);
    }
}
