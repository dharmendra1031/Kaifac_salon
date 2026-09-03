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
        var prepared = await PrepareUserAssignmentsAsync(
            scope.SalonId,
            command.EmployeeId,
            command.Email,
            command.Phone,
            command.Branches,
            command.Roles,
            null,
            cancellationToken);

        return await ExecuteSerializableAsync(async () =>
        {
            await EnsureUserIdentityAvailableAsync(
                scope.SalonId,
                prepared.Email,
                prepared.Phone,
                null,
                cancellationToken);
            var user = new AppUser
            {
                SalonId = scope.SalonId,
                EmployeeId = prepared.EmployeeId,
                FullName = NormalizeRequired(command.FullName),
                AvatarUrl = NormalizeOptional(command.AvatarUrl),
                EmailNormalized = prepared.Email,
                PhoneNormalized = prepared.Phone,
                PasswordHash = _passwordHasher.Hash(command.Password),
                UserType = command.UserType.Trim().ToUpperInvariant(),
                CreatedByUserId = scope.UserId
            };
            _dbContext.AppUsers.Add(user);
            // SQL Server generates numeric IDs. Persist the principal before using
            // its ID in assignment foreign keys or the audit record.
            await SaveWithHandlingAsync(cancellationToken);

            AddUserAssignments(user, scope, prepared);
            AddAudit(scope, prepared.DefaultBranchId, "USER_CREATED", nameof(AppUser), user.Id,
                new
                {
                    user.UserType,
                    user.EmployeeId,
                    BranchCount = prepared.Branches.Count,
                    RoleCount = prepared.Roles.Count
                });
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
        {
            throw new AdministrationConflictException(
                "Use the profile flow for your own account to prevent administrator lockout.");
        }

        var prepared = await PrepareUserAssignmentsAsync(
            scope.SalonId,
            command.EmployeeId,
            command.Email,
            command.Phone,
            command.Branches,
            command.Roles,
            command.Id,
            cancellationToken);

        var result = await ExecuteSerializableAsync(async () =>
        {
            var user = await UserQuery(asTracking: true).SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
                ?? throw new AdministrationNotFoundException("User was not found.");
            if (string.Equals(user.UserType, "OWNER", StringComparison.OrdinalIgnoreCase))
            {
                throw new AdministrationConflictException(
                    "The owner account cannot be edited through staff administration.");
            }

            EnsureVersion(user.VersionNumber, command.VersionNumber);
            await EnsureUserIdentityAvailableAsync(
                scope.SalonId,
                prepared.Email,
                prepared.Phone,
                user.Id,
                cancellationToken);

            foreach (var access in user.BranchAccess)
                access.IsDefault = false;
            await _dbContext.SaveChangesAsync(cancellationToken);

            SetOriginalVersion(user, command.VersionNumber);
            user.EmployeeId = prepared.EmployeeId;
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
                new
                {
                    user.UserType,
                    user.EmployeeId,
                    BranchCount = prepared.Branches.Count,
                    RoleCount = prepared.Roles.Count
                });
            await SaveWithHandlingAsync(cancellationToken);
            return await GetUserResultAsync(scope, user.Id, cancellationToken);
        }, cancellationToken);

        if (result.IsActive)
            return result;

        var inactiveUser = await UserQuery(asTracking: true).SingleAsync(
            item => item.Id == command.Id &&
                    item.SalonId == scope.SalonId &&
                    item.DeletedAtUtc == null,
            cancellationToken);
        foreach (var access in inactiveUser.BranchAccess)
            access.IsActive = false;
        foreach (var assignment in inactiveUser.RoleAssignments)
            assignment.IsActive = false;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapUser(inactiveUser, scope.UserId);
    }

    public async Task<AdministrationUserResult> ChangeUserStatusAsync(
        ChangeAdministrationUserStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.UsersManage, cancellationToken);

        if (!command.IsActive)
            return await ChangeUserStatusCoreAsync(command, scope, cancellationToken);

        return await ExecuteSerializableAsync(async () =>
        {
            _ = await ChangeUserStatusCoreAsync(command, scope, cancellationToken);
            var user = await UserQuery(asTracking: true).SingleAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken);

            HashSet<long>? employeeBranchIds = null;
            if (user.EmployeeId is long employeeId)
            {
                var employeeIsActive = await _dbContext.Employees.AsNoTracking().AnyAsync(item =>
                    item.Id == employeeId &&
                    item.SalonId == scope.SalonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null,
                    cancellationToken);
                if (!employeeIsActive)
                    throw new AdministrationConflictException("The linked employee is inactive.");

                employeeBranchIds = (await _dbContext.EmployeeBranchAssignments.AsNoTracking()
                    .Where(item =>
                        item.SalonId == scope.SalonId &&
                        item.EmployeeId == employeeId &&
                        item.IsActive &&
                        item.DeletedAtUtc == null &&
                        item.Branch.IsActive &&
                        item.Branch.DeletedAtUtc == null)
                    .Select(item => item.BranchId)
                    .ToArrayAsync(cancellationToken))
                    .ToHashSet();
            }

            var activeBranchAccess = user.BranchAccess
                .Where(access => access.Branch.SalonId == scope.SalonId &&
                                 access.Branch.IsActive &&
                                 access.Branch.DeletedAtUtc == null &&
                                 (employeeBranchIds is null || employeeBranchIds.Contains(access.BranchId)))
                .OrderByDescending(access => access.IsDefault)
                .ThenBy(access => access.Branch.Name)
                .ToArray();
            if (activeBranchAccess.Length == 0)
            {
                throw new AdministrationConflictException(
                    "Assign at least one active branch shared by the user and linked employee before activating this user.");
            }

            foreach (var access in user.BranchAccess)
                access.IsActive = activeBranchAccess.Contains(access);

            var defaultAccess = activeBranchAccess.FirstOrDefault(access => access.IsDefault)
                ?? activeBranchAccess[0];
            foreach (var access in user.BranchAccess)
                access.IsDefault = access == defaultAccess;

            var activeBranchIds = activeBranchAccess.Select(access => access.BranchId).ToHashSet();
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
            return MapUser(user, scope.UserId);
        }, cancellationToken);
    }

    private async Task<AdministrationUserResult> ChangeUserStatusCoreAsync(
        ChangeAdministrationUserStatusCommand command,
        AdministrationScope scope,
        CancellationToken cancellationToken)
    {
        if (command.Id == scope.UserId)
            throw new AdministrationConflictException("You cannot deactivate your current account.");

        var user = await UserQuery(asTracking: true).SingleOrDefaultAsync(
            item => item.Id == command.Id &&
                    item.SalonId == scope.SalonId &&
                    item.DeletedAtUtc == null,
            cancellationToken)
            ?? throw new AdministrationNotFoundException("User was not found.");
        if (string.Equals(user.UserType, "OWNER", StringComparison.OrdinalIgnoreCase))
            throw new AdministrationConflictException("The owner account cannot be deactivated.");

        EnsureVersion(user.VersionNumber, command.VersionNumber);
        SetOriginalVersion(user, command.VersionNumber);
        user.IsActive = command.IsActive;
        user.UpdatedByUserId = scope.UserId;
        if (!command.IsActive)
        {
            foreach (var access in user.BranchAccess)
                access.IsActive = false;
            foreach (var assignment in user.RoleAssignments)
                assignment.IsActive = false;
        }

        AddAudit(scope, scope.BranchId,
            command.IsActive ? "USER_ACTIVATED" : "USER_DEACTIVATED",
            nameof(AppUser), user.Id, new { user.UserType, user.EmployeeId });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetUserResultAsync(scope, user.Id, cancellationToken);
    }
}
