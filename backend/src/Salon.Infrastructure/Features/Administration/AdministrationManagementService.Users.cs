using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    public async Task<AdministrationUserResult> CreateUserAsync(
        CreateAdministrationUserCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.UsersManage, cancellationToken);
        var prepared = await PrepareUserAssignmentsAsync(scope.SalonId, command.Email, command.Phone,
            command.Branches, command.Roles, null, cancellationToken);

        return await ExecuteSerializableAsync(async () =>
        {
            await EnsureUserIdentityAvailableAsync(scope.SalonId, prepared.Email, prepared.Phone, null, cancellationToken);
            var user = new AppUser
            {
                SalonId = scope.SalonId,
                FullName = NormalizeRequired(command.FullName),
                AvatarUrl = NormalizeOptional(command.AvatarUrl),
                EmailNormalized = prepared.Email,
                PhoneNormalized = prepared.Phone,
                PasswordHash = _passwordHasher.Hash(command.Password),
                UserType = command.UserType.Trim().ToUpperInvariant(),
                CreatedByUserId = scope.UserId
            };
            _dbContext.AppUsers.Add(user);
            AddUserAssignments(user, scope, prepared);
            AddAudit(scope, prepared.DefaultBranchId, "USER_CREATED", nameof(AppUser), user.Id,
                new { user.UserType, BranchCount = prepared.Branches.Count, RoleCount = prepared.Roles.Count });
            await SaveWithHandlingAsync(cancellationToken);
            return await GetUserResultAsync(scope, user.Id, cancellationToken);
        }, cancellationToken);
    }

    public async Task<AdministrationUserResult> UpdateUserAsync(
        UpdateAdministrationUserCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.UsersManage, cancellationToken);
        if (command.Id == scope.UserId)
            throw new AdministrationConflictException("Use the profile flow for your own account to prevent administrator lockout.");

        var prepared = await PrepareUserAssignmentsAsync(scope.SalonId, command.Email, command.Phone,
            command.Branches, command.Roles, command.Id, cancellationToken);
        return await ExecuteSerializableAsync(async () =>
        {
            var user = await UserQuery(asTracking: true).SingleOrDefaultAsync(
                item => item.Id == command.Id && item.SalonId == scope.SalonId && item.DeletedAtUtc == null,
                cancellationToken) ?? throw new AdministrationNotFoundException("User was not found.");
            if (string.Equals(user.UserType, "OWNER", StringComparison.OrdinalIgnoreCase))
                throw new AdministrationConflictException("The owner account cannot be edited through staff administration.");
            EnsureVersion(user.VersionNumber, command.VersionNumber);
            await EnsureUserIdentityAvailableAsync(scope.SalonId, prepared.Email, prepared.Phone, user.Id, cancellationToken);

            foreach (var access in user.BranchAccess) access.IsDefault = false;
            await _dbContext.SaveChangesAsync(cancellationToken);

            SetOriginalVersion(user, command.VersionNumber);
            user.FullName = NormalizeRequired(command.FullName);
            user.AvatarUrl = NormalizeOptional(command.AvatarUrl);
            user.EmailNormalized = prepared.Email;
            user.PhoneNormalized = prepared.Phone;
            user.UserType = command.UserType.Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(command.NewPassword))
                user.PasswordHash = _passwordHasher.Hash(command.NewPassword);
            user.UpdatedByUserId = scope.UserId;
            SynchronizeUserAssignments(user, scope, prepared);
            AddAudit(scope, prepared.DefaultBranchId, "USER_UPDATED", nameof(AppUser), user.Id,
                new { user.UserType, BranchCount = prepared.Branches.Count, RoleCount = prepared.Roles.Count });
            await SaveWithHandlingAsync(cancellationToken);
            return await GetUserResultAsync(scope, user.Id, cancellationToken);
        }, cancellationToken);
    }

    public async Task<AdministrationUserResult> ChangeUserStatusAsync(
        ChangeAdministrationUserStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.UsersManage, cancellationToken);
        if (command.Id == scope.UserId)
            throw new AdministrationConflictException("You cannot deactivate your current account.");
        var user = await UserQuery(asTracking: true).SingleOrDefaultAsync(
            item => item.Id == command.Id && item.SalonId == scope.SalonId && item.DeletedAtUtc == null,
            cancellationToken) ?? throw new AdministrationNotFoundException("User was not found.");
        if (string.Equals(user.UserType, "OWNER", StringComparison.OrdinalIgnoreCase))
            throw new AdministrationConflictException("The owner account cannot be deactivated.");
        EnsureVersion(user.VersionNumber, command.VersionNumber);
        SetOriginalVersion(user, command.VersionNumber);
        user.IsActive = command.IsActive;
        user.UpdatedByUserId = scope.UserId;
        if (!command.IsActive)
        {
            foreach (var access in user.BranchAccess) access.IsActive = false;
            foreach (var assignment in user.RoleAssignments) assignment.IsActive = false;
        }
        AddAudit(scope, scope.BranchId, command.IsActive ? "USER_ACTIVATED" : "USER_DEACTIVATED",
            nameof(AppUser), user.Id, new { user.UserType });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetUserResultAsync(scope, user.Id, cancellationToken);
    }
}
