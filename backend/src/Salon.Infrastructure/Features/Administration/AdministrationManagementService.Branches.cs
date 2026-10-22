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

        return await ExecuteSerializableAsync(async () =>
        {
            var salon = await _dbContext.Salons
                .Include(item => item.Settings)
                .SingleOrDefaultAsync(
                    item => item.Id == scope.SalonId && item.DeletedAtUtc == null,
                    cancellationToken)
                ?? throw new AdministrationConflictException("Salon settings are not configured.");

            var timeZoneId = NormalizeOptional(command.TimeZoneId) ?? salon.Settings.TimeZoneId;
            ValidateBranchTimeZone(timeZoneId);
            var code = NormalizeCode(command.Code);
            var name = NormalizeRequired(command.Name);

            // Same salon me duplicate branch code allowed nahi hai.
            var duplicateCode = await _dbContext.Branches
                .AsNoTracking()
                .AnyAsync(
                    item =>
                        item.SalonId == scope.SalonId &&
                        item.Code == code &&
                        item.DeletedAtUtc == null,
                    cancellationToken);

            if (duplicateCode)
            {
                throw new AdministrationValidationException(
                    new Dictionary<string, string[]>
                    {
                        ["code"] = ["Branch code already exists."]
                    });
            }

            // Same salon me duplicate branch name bhi allowed nahi hai.
            var duplicateName = await _dbContext.Branches
                .AsNoTracking()
                .AnyAsync(
                    item =>
                        item.SalonId == scope.SalonId &&
                        item.Name == name &&
                        item.DeletedAtUtc == null,
                    cancellationToken);

            if (duplicateName)
            {
                throw new AdministrationValidationException(
                    new Dictionary<string, string[]>
                    {
                        ["name"] = ["Branch name already exists."]
                    });
            }

            var branch = new Branch
            {
                SalonId = scope.SalonId,
                Code = NormalizeCode(command.Code),
                Name = NormalizeRequired(command.Name),
                PosNo = command.PosNo,
                MonthlySalesTarget = command.MonthlySalesTarget,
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

            // Save the principal first so SQL Server assigns the real identity
            // before dependent branch settings/access rows are created.
            _dbContext.Branches.Add(branch);
            await SaveBranchChangesAsync(cancellationToken);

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
            AddAudit(scope, branch.Id, "BRANCH_CREATED", nameof(Branch), branch.Id,
                new { branch.Code, branch.Name });

            await SaveBranchChangesAsync(cancellationToken);
            await EnsureCurrentUserDefaultBranchAccessAsync(scope, branch.Id, cancellationToken);
            return MapBranch(branch);
        }, cancellationToken);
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
        var code = NormalizeCode(command.Code);
        var name = NormalizeRequired(command.Name);

        var duplicateCode = await _dbContext.Branches
            .AsNoTracking()
            .AnyAsync(
                item =>
                    item.SalonId == scope.SalonId &&
                    item.Id != branch.Id &&
                    item.Code == code &&
                    item.DeletedAtUtc == null,
                cancellationToken);

        if (duplicateCode)
        {
            throw new AdministrationValidationException(
                new Dictionary<string, string[]>
                {
                    ["code"] = ["Branch code already exists."]
                });
        }

        var duplicateName = await _dbContext.Branches
            .AsNoTracking()
            .AnyAsync(
                item =>
                    item.SalonId == scope.SalonId &&
                    item.Id != branch.Id &&
                    item.Name == name &&
                    item.DeletedAtUtc == null,
                cancellationToken);

        if (duplicateName)
        {
            throw new AdministrationValidationException(
                new Dictionary<string, string[]>
                {
                    ["name"] = ["Branch name already exists."]
                });
        }
        branch.Code = NormalizeCode(command.Code);
        branch.Name = NormalizeRequired(command.Name);
        branch.PosNo = command.PosNo;
        branch.MonthlySalesTarget = command.MonthlySalesTarget;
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
        AddAudit(scope, branch.Id, "BRANCH_UPDATED", nameof(Branch), branch.Id,
            new { branch.Code, branch.Name });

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
        if (!command.IsActive)
            await EnsureBranchCanBeDeactivatedAsync(scope, command.Id, cancellationToken);

        return await ExecuteSerializableAsync(async () =>
        {
            var branch = await _dbContext.Branches.SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
                ?? throw new AdministrationNotFoundException("Branch was not found.");
            EnsureVersion(branch.VersionNumber, command.VersionNumber);

            var ownerAccess = await _dbContext.UserBranchAccess.SingleOrDefaultAsync(
                access => access.UserId == scope.UserId && access.BranchId == branch.Id,
                cancellationToken);

            if (!command.IsActive)
            {
                var remainingActiveBranches = await _dbContext.Branches.AsNoTracking().CountAsync(
                    item => item.SalonId == scope.SalonId &&
                            item.Id != branch.Id &&
                            item.IsActive &&
                            item.DeletedAtUtc == null,
                    cancellationToken);
                if (remainingActiveBranches == 0)
                    throw new AdministrationConflictException("The salon must keep at least one active branch.");

                var hasOtherActiveAccess = await _dbContext.UserBranchAccess.AsNoTracking().AnyAsync(
                    access => access.BranchId == branch.Id &&
                              access.UserId != scope.UserId &&
                              access.IsActive,
                    cancellationToken);
                if (hasOtherActiveAccess)
                {
                    throw new AdministrationConflictException(
                        "Remove active user branch access before deactivating this branch.");
                }

                if (ownerAccess is not null)
                {
                    ownerAccess.IsActive = false;
                    ownerAccess.IsDefault = false;
                }
            }
            else if (ownerAccess is null)
            {
                _dbContext.UserBranchAccess.Add(new UserBranchAccess
                {
                    UserId = scope.UserId,
                    BranchId = branch.Id,
                    IsDefault = false,
                    IsActive = true
                });
            }
            else
            {
                ownerAccess.IsActive = true;
            }

            SetOriginalVersion(branch, command.VersionNumber);
            branch.IsActive = command.IsActive;
            branch.UpdatedByUserId = scope.UserId;
            AddAudit(scope, branch.Id,
                command.IsActive ? "BRANCH_ACTIVATED" : "BRANCH_DEACTIVATED",
                nameof(Branch), branch.Id, new { branch.Code });

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new AdministrationConcurrencyException();
            }

            await EnsureCurrentUserDefaultBranchAccessAsync(
                scope,
                command.IsActive ? branch.Id : null,
                cancellationToken);
            return MapBranch(branch);
        }, cancellationToken);
    }
}
