using System.Data;
using System.Text.Json;
using Salon.Application.Abstractions;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed class BranchLifecycleAdministrationService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    AdministrationManagementService innerService,
    AdministrationOverviewReader overviewReader)
    : IAdministrationManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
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
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(
            scope,
            AdministrationPermissionCodes.BranchesManage,
            cancellationToken);

        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                var salon = await _dbContext.Salons
                    .Include(item => item.Settings)
                    .SingleOrDefaultAsync(
                        item => item.Id == scope.SalonId && item.DeletedAtUtc == null,
                        cancellationToken)
                    ?? throw new AdministrationConflictException(
                        "Salon settings are not configured.");

                var timeZoneId = NormalizeOptional(command.TimeZoneId) ?? salon.Settings.TimeZoneId;
                ValidateTimeZone(timeZoneId);

                var branch = new Branch
                {
                    SalonId = scope.SalonId,
                    Code = NormalizeCode(command.Code),
                    Name = command.Name.Trim(),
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

                // Save the principal first so SQL Server assigns the real BIGINT identity.
                // Dependent rows must never be created from the pre-save zero/default key.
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
                _dbContext.AuditLogs.Add(new AuditLog
                {
                    SalonId = scope.SalonId,
                    BranchId = branch.Id,
                    UserId = scope.UserId,
                    Action = "BRANCH_CREATED",
                    EntityName = nameof(Branch),
                    EntityId = branch.Id.ToString(),
                    MetadataJson = JsonSerializer.Serialize(new { branch.Code, branch.Name })
                });

                await SaveBranchChangesAsync(cancellationToken);
                await EnsureCurrentUserDefaultBranchAccessAsync(
                    scope,
                    preferredBranchId: branch.Id,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);
                return MapBranch(branch);
            }
            catch
            {
                await RollbackAndClearAsync(transaction);
                throw;
            }
        });
    }

    public Task<AdministrationBranchResult> UpdateBranchAsync(
        UpdateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateBranchAsync(command, cancellationToken);

    public async Task<AdministrationBranchResult> ChangeBranchStatusAsync(
        ChangeAdministrationBranchStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(
            scope,
            AdministrationPermissionCodes.BranchesManage,
            cancellationToken);

        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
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
                    {
                        throw new AdministrationConflictException(
                            "The salon must keep at least one active branch.");
                    }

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
                    ownerAccess = new UserBranchAccess
                    {
                        UserId = scope.UserId,
                        BranchId = branch.Id,
                        IsDefault = false,
                        IsActive = true
                    };
                    _dbContext.UserBranchAccess.Add(ownerAccess);
                }
                else
                {
                    ownerAccess.IsActive = true;
                }

                _dbContext.Entry(branch)
                    .Property(item => item.VersionNumber)
                    .OriginalValue = command.VersionNumber;
                branch.IsActive = command.IsActive;
                branch.UpdatedByUserId = scope.UserId;

                _dbContext.AuditLogs.Add(new AuditLog
                {
                    SalonId = scope.SalonId,
                    BranchId = branch.Id,
                    UserId = scope.UserId,
                    Action = command.IsActive ? "BRANCH_ACTIVATED" : "BRANCH_DEACTIVATED",
                    EntityName = nameof(Branch),
                    EntityId = branch.Id.ToString(),
                    MetadataJson = JsonSerializer.Serialize(new { branch.Code })
                });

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
                    preferredBranchId: command.IsActive ? branch.Id : null,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);
                return MapBranch(branch);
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
                    .OrderByDescending(access => access.IsDefault)
                    .ThenBy(access => access.Branch.Name)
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
                         assignment.BranchId is long branchId && activeBranchIds.Contains(branchId));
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
        long? preferredBranchId,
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

    private async Task RequireSalonPermissionAsync(
        AdministrationScope scope,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        var allowed = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking()
                on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId &&
                  assignment.SalonId == scope.SalonId &&
                  assignment.IsActive &&
                  assignment.ScopeType == AdministrationScopeTypes.Salon &&
                  assignment.ScopeId == scope.SalonId &&
                  role.SalonId == scope.SalonId &&
                  role.IsActive &&
                  role.DeletedAtUtc == null &&
                  permission.Code == permissionCode &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select permission.Id)
            .AnyAsync(cancellationToken);

        if (!allowed)
        {
            throw new AdministrationAuthorizationException(
                $"Salon-level permission '{permissionCode}' is required.");
        }
    }

    private async Task SaveBranchChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            throw new AdministrationConflictException(
                "The branch could not be saved. Check that the branch code and related data are unique and valid.",
                exception);
        }
    }

    private async Task<AppUser> LoadUserAsync(
        long salonId,
        long userId,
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
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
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

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested)
        {
            throw new AdministrationConcurrencyException();
        }
    }

    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeEmail(string? value) =>
        NormalizeOptional(value)?.ToLowerInvariant();

    private static void ValidateTimeZone(string timeZoneId)
    {
        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new AdministrationValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["timeZoneId"] = ["Select a valid timezone identifier."]
                });
        }
        catch (InvalidTimeZoneException)
        {
            throw new AdministrationValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["timeZoneId"] = ["Select a valid timezone identifier."]
                });
        }
    }

    private static AdministrationBranchResult MapBranch(Branch item) => new(
        item.Id,
        item.Code,
        item.Name,
        item.CoverImageUrl,
        item.GalleryImageUrlsJson,
        item.Phone,
        item.Email,
        item.AddressLine1,
        item.AddressLine2,
        item.Locality,
        item.AdministrativeArea,
        item.PostalCode,
        item.CountryCode,
        item.TimeZoneId,
        item.IsActive,
        item.VersionNumber);

    private static AdministrationUserResult MapUser(AppUser item, long currentUserId) => new(
        item.Id,
        item.FullName,
        item.AvatarUrl,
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

    private sealed record AdministrationScope(long UserId, long SalonId);
}
