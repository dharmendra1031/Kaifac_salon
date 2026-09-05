using Salon.Application.Features.Administration;
using Salon.Application.Features.Customers;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    private async Task<PreparedUserAssignments> PrepareUserAssignmentsAsync(
        long salonId,
        long? employeeId,
        string? email,
        string? phone,
        IReadOnlyCollection<AdministrationUserBranchInput> branchInputs,
        IReadOnlyCollection<AdministrationUserRoleInput> roleInputs,
        long? excludedUserId,
        CancellationToken cancellationToken)
    {
        var branchIds = branchInputs.Select(item => item.BranchId).ToHashSet();
        var branches = await _dbContext.Branches.AsNoTracking()
            .Where(item => item.SalonId == salonId && branchIds.Contains(item.Id) && item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (branches.Count != branchIds.Count)
            throw Validation("branches", "Select active branches from the current salon.");

        if (employeeId is long linkedEmployeeId)
        {
            var employee = await _dbContext.Employees.AsNoTracking().SingleOrDefaultAsync(item =>
                item.Id == linkedEmployeeId &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null,
                cancellationToken);
            if (employee is null)
                throw Validation("employeeId", "Select an active employee from the current salon.");

            var employeeBranchIds = (await _dbContext.EmployeeBranchAssignments.AsNoTracking()
                .Where(item =>
                    item.SalonId == salonId &&
                    item.EmployeeId == linkedEmployeeId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    item.Branch.IsActive &&
                    item.Branch.DeletedAtUtc == null)
                .Select(item => item.BranchId)
                .ToArrayAsync(cancellationToken))
                .ToHashSet();
            if (branchIds.Any(branchId => !employeeBranchIds.Contains(branchId)))
            {
                throw Validation(
                    "branches",
                    "A linked employee account can access only branches assigned to that employee.");
            }

            var alreadyLinked = await _dbContext.AppUsers.AsNoTracking().AnyAsync(item =>
                item.SalonId == salonId &&
                item.EmployeeId == linkedEmployeeId &&
                item.DeletedAtUtc == null &&
                (!excludedUserId.HasValue || item.Id != excludedUserId.Value),
                cancellationToken);
            if (alreadyLinked)
                throw new AdministrationConflictException("This employee is already linked to another user account.");
        }

        var roleIds = roleInputs.Select(item => item.RoleId).ToHashSet();
        var roles = await _dbContext.Roles.AsNoTracking()
            .Where(item => item.SalonId == salonId && roleIds.Contains(item.Id) && item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (roles.Count != roleIds.Count)
            throw Validation("roles", "Select active roles from the current salon.");
        if (roles.Values.Any(item => string.Equals(item.Code, "OWNER", StringComparison.OrdinalIgnoreCase)))
            throw new AdministrationConflictException("The OWNER role cannot be assigned through staff administration.");
        if (roleInputs.Any(item => item.BranchId.HasValue && !branchIds.Contains(item.BranchId.Value)))
            throw Validation("roles", "A branch-scoped role requires active access to the same branch.");

        var normalizedPhone = await NormalizePhoneAsync(salonId, phone, cancellationToken);
        var normalizedEmail = NormalizeEmail(email);
        await EnsureUserIdentityAvailableAsync(salonId, normalizedEmail, normalizedPhone, excludedUserId, cancellationToken);
        return new PreparedUserAssignments(
            employeeId,
            normalizedEmail,
            normalizedPhone,
            branchInputs.ToArray(),
            roleInputs.Select(item => new PreparedRoleInput(
                item.RoleId,
                item.ScopeType.Trim().ToUpperInvariant(),
                item.BranchId)).ToArray(),
            branchInputs.Single(item => item.IsDefault).BranchId);
    }

    private void AddUserAssignments(AppUser user, AdministrationScope scope, PreparedUserAssignments prepared)
    {
        _dbContext.UserBranchAccess.AddRange(prepared.Branches.Select(item => new UserBranchAccess
        {
            UserId = user.Id,
            BranchId = item.BranchId,
            IsDefault = item.IsDefault,
            IsActive = true
        }));
        _dbContext.UserRoleAssignments.AddRange(prepared.Roles.Select(item => CreateRoleAssignment(user.Id, scope, item)));
    }

    private void SynchronizeUserAssignments(AppUser user, AdministrationScope scope, PreparedUserAssignments prepared)
    {
        var desiredBranches = prepared.Branches.ToDictionary(item => item.BranchId);
        _dbContext.UserBranchAccess.RemoveRange(user.BranchAccess.Where(item => !desiredBranches.ContainsKey(item.BranchId)));
        foreach (var input in prepared.Branches)
        {
            var access = user.BranchAccess.SingleOrDefault(item => item.BranchId == input.BranchId);
            if (access is null)
                _dbContext.UserBranchAccess.Add(new UserBranchAccess
                {
                    UserId = user.Id,
                    BranchId = input.BranchId,
                    IsDefault = input.IsDefault,
                    IsActive = true
                });
            else
            {
                access.IsDefault = input.IsDefault;
                access.IsActive = true;
            }
        }

        var desiredRoles = prepared.Roles.ToDictionary(RoleKey);
        _dbContext.UserRoleAssignments.RemoveRange(user.RoleAssignments.Where(item =>
            !desiredRoles.ContainsKey(RoleKey(new PreparedRoleInput(item.RoleId, item.ScopeType, item.BranchId)))));
        foreach (var input in prepared.Roles)
        {
            var key = RoleKey(input);
            var assignment = user.RoleAssignments.SingleOrDefault(item =>
                RoleKey(new PreparedRoleInput(item.RoleId, item.ScopeType, item.BranchId)) == key);
            if (assignment is null)
                _dbContext.UserRoleAssignments.Add(CreateRoleAssignment(user.Id, scope, input));
            else
            {
                assignment.IsActive = true;
                assignment.UpdatedByUserId = scope.UserId;
            }
        }
    }

    private static UserRoleAssignment CreateRoleAssignment(
        long userId,
        AdministrationScope scope,
        PreparedRoleInput input) =>
        new()
        {
            UserId = userId,
            RoleId = input.RoleId,
            SalonId = scope.SalonId,
            BranchId = input.BranchId,
            ScopeType = input.ScopeType,
            ScopeId = input.BranchId ?? scope.SalonId,
            IsActive = true,
            CreatedByUserId = scope.UserId
        };

    private static string RoleKey(PreparedRoleInput item) =>
        $"{item.RoleId}|{item.ScopeType}|{item.BranchId?.ToString(global::System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty}";

    private async Task EnsureUserIdentityAvailableAsync(
        long salonId,
        string? email,
        string? phone,
        long? excludedUserId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.AppUsers.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId && item.DeletedAtUtc == null &&
            (!excludedUserId.HasValue || item.Id != excludedUserId.Value) &&
            ((email != null && item.EmailNormalized == email) || (phone != null && item.PhoneNormalized == phone)),
            cancellationToken);
        if (exists)
            throw new AdministrationConflictException("A user with this email address or phone number already exists.");
    }

    private async Task<string?> NormalizePhoneAsync(
        long salonId,
        string? phone,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;
        var rules = await _dbContext.Salons.AsNoTracking()
            .Where(item => item.Id == salonId && item.DeletedAtUtc == null)
            .Select(item => new PhoneRules(
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMinLength,
                item.CountryProfile.PhoneMaxLength))
            .SingleAsync(cancellationToken);
        var digits = CustomerPhoneText.ExtractAsciiDigits(phone);
        var prefix = CustomerPhoneText.ExtractAsciiDigits(rules.CountryCode);
        var min = rules.MinimumLength ?? 1;
        var max = rules.MaximumLength ?? 30;
        if (digits.Length > max)
        {
            var international = $"00{prefix}";
            if (digits.StartsWith(international, StringComparison.Ordinal)) digits = digits[international.Length..];
            else if (digits.StartsWith(prefix, StringComparison.Ordinal)) digits = digits[prefix.Length..];
        }
        if (digits.Length < min || digits.Length > max)
            throw Validation("phone", $"Phone number must contain between {min} and {max} digits after the country code.");
        return digits;
    }

    private IQueryable<AppUser> UserQuery(bool asTracking)
    {
        IQueryable<AppUser> query = _dbContext.AppUsers
            .Include(item => item.BranchAccess).ThenInclude(item => item.Branch)
            .Include(item => item.RoleAssignments).ThenInclude(item => item.Role)
            .Include(item => item.RoleAssignments).ThenInclude(item => item.Branch);
        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<AdministrationUserResult> GetUserResultAsync(
        AdministrationScope scope,
        long userId,
        CancellationToken cancellationToken)
    {
        var user = await UserQuery(asTracking: false).SingleAsync(
            item => item.Id == userId && item.SalonId == scope.SalonId,
            cancellationToken);
        return MapUser(user, scope.UserId);
    }

    private sealed record PhoneRules(string CountryCode, int? MinimumLength, int? MaximumLength);
    private sealed record PreparedRoleInput(long RoleId, string ScopeType, long? BranchId);
    private sealed record PreparedUserAssignments(
        long? EmployeeId,
        string? Email,
        string? Phone,
        IReadOnlyCollection<AdministrationUserBranchInput> Branches,
        IReadOnlyCollection<PreparedRoleInput> Roles,
        long DefaultBranchId);
}
