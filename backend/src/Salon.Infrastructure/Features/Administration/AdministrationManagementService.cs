using System.Data;
using System.Text.Json;
using Salon.Application.Abstractions;
using Salon.Application.Common.Security;
using Salon.Application.Features.Administration;
using Salon.Application.Features.Customers;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

/// <summary>
/// Composition root for administration operations.
/// Business operations are grouped by responsibility in the adjacent partial files.
/// </summary>
public sealed partial class AdministrationManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    IPasswordHasher passwordHasher)
    : IAdministrationManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;

    private async Task RequireSalonPermissionAsync(
        AdministrationScope scope,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        var allowed = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking() on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking() on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId && assignment.SalonId == scope.SalonId && assignment.IsActive &&
                  assignment.ScopeType == AdministrationScopeTypes.Salon && assignment.ScopeId == scope.SalonId &&
                  role.SalonId == scope.SalonId && role.IsActive && role.DeletedAtUtc == null &&
                  permission.Code == permissionCode && permission.IsActive && permission.DeletedAtUtc == null
            select permission.Id).AnyAsync(cancellationToken);
        if (!allowed)
            throw new AdministrationAuthorizationException($"Salon-level permission '{permissionCode}' is required.");
    }

    private async Task<PreparedUserAssignments> PrepareUserAssignmentsAsync(
        long salonId,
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

    private async Task<HashSet<long>> ValidatePermissionIdsAsync(
        IReadOnlyCollection<long> permissionIds,
        CancellationToken cancellationToken)
    {
        var desired = permissionIds.ToHashSet();
        var count = await _dbContext.Permissions.AsNoTracking().CountAsync(
            item => desired.Contains(item.Id) && item.IsActive && item.DeletedAtUtc == null,
            cancellationToken);
        if (count != desired.Count)
            throw Validation("permissionIds", "Select active permissions from the permission catalog.");
        return desired;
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

    private async Task<AdministrationRoleResult> GetRoleResultAsync(
        long salonId,
        long roleId,
        CancellationToken cancellationToken)
    {
        var role = await _dbContext.Roles.AsNoTracking().Include(item => item.Permissions).SingleAsync(
            item => item.Id == roleId && item.SalonId == salonId,
            cancellationToken);
        return MapRole(role);
    }

    private async Task<Branch> GetBranchAsync(
        long salonId,
        long branchId,
        bool asTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Branch> query = _dbContext.Branches;
        if (!asTracking) query = query.AsNoTracking();
        return await query.SingleOrDefaultAsync(
            item => item.Id == branchId && item.SalonId == salonId && item.DeletedAtUtc == null,
            cancellationToken) ?? throw new AdministrationNotFoundException("Branch was not found.");
    }

    private async Task<IReadOnlyCollection<AdministrationLanguageResult>> GetLanguagesAsync(
        long salonId,
        CancellationToken cancellationToken) =>
        await _dbContext.Languages.AsNoTracking()
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .GroupJoin(_dbContext.SalonLanguages.AsNoTracking().Where(item => item.SalonId == salonId),
                language => language.Id,
                salonLanguage => salonLanguage.LanguageId,
                (language, selections) => new { language, selection = selections.FirstOrDefault() })
            .OrderBy(item => item.language.Name)
            .Select(item => new AdministrationLanguageResult(
                item.language.Id,
                item.language.Code,
                item.language.Name,
                item.language.NativeName,
                item.language.IsRightToLeft,
                item.selection != null && item.selection.IsEnabled,
                item.selection != null && item.selection.IsDefault,
                item.selection != null && item.selection.IsRequired))
            .ToListAsync(cancellationToken);

    private async Task<IReadOnlyCollection<AdministrationPaymentMethodResult>> GetPaymentMethodsAsync(
        long salonId,
        CancellationToken cancellationToken) =>
        await _dbContext.SalonPaymentMethods.AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.DisplayName)
            .Select(item => new AdministrationPaymentMethodResult(
                item.PaymentMethodId,
                item.PaymentMethod.Code,
                item.PaymentMethod.Name,
                item.DisplayName,
                item.DisplayOrder,
                item.IsEnabled,
                item.ProviderCode,
                item.SecretReference,
                item.VersionNumber))
            .ToListAsync(cancellationToken);

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            try
            {
                var result = await operation();
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                try { await transaction.RollbackAsync(CancellationToken.None); } catch { }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private async Task SaveWithHandlingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AdministrationConcurrencyException();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new AdministrationConflictException(
                "A record with the same code, email, phone or assignment already exists.");
        }
    }

    private AdministrationScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
            throw new AdministrationAuthenticationException();
        return new AdministrationScope(userId, salonId, _currentUserContext.BranchId);
    }

    private void AddAudit(
        AdministrationScope scope,
        long? branchId,
        string action,
        string entityName,
        long entityId,
        object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata)
        });

    private void SetOriginalVersion(Entity entity, long version) =>
        _dbContext.Entry(entity).Property(item => item.VersionNumber).OriginalValue = version;

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested) throw new AdministrationConcurrencyException();
    }

    private static void ValidateTimeZone(string timeZoneId)
    {
        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            var converted = OperatingSystem.IsWindows()
                ? TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId) ? windowsId : null
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId) ? ianaId : null;
            if (converted is null)
                throw Validation("timeZoneId", "The selected timezone is not available on this server.");
            try
            {
                _ = TimeZoneInfo.FindSystemTimeZoneById(converted);
            }
            catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                throw Validation("timeZoneId", "The selected timezone is not available on this server.");
            }
        }
        catch (InvalidTimeZoneException)
        {
            throw Validation("timeZoneId", "The selected timezone is invalid.");
        }
    }

    private static AdministrationValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private static string NormalizeRequired(string value) => value.Trim();
    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();
    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? NormalizeEmail(string? value) => NormalizeOptional(value)?.ToLowerInvariant();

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

    private static AdministrationRoleResult MapRole(Role item) => new(
        item.Id,
        item.Code,
        item.Name,
        item.Description,
        item.Permissions.Select(value => value.PermissionId).Order().ToArray(),
        string.Equals(item.Code, "OWNER", StringComparison.OrdinalIgnoreCase),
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
        item.BranchAccess.OrderByDescending(value => value.IsDefault).ThenBy(value => value.Branch.Name)
            .Select(value => new AdministrationUserBranchResult(
                value.BranchId,
                value.Branch.Code,
                value.Branch.Name,
                value.IsDefault,
                value.IsActive)).ToArray(),
        item.RoleAssignments.OrderBy(value => value.Role.Name).Select(value => new AdministrationUserRoleResult(
            value.Id,
            value.RoleId,
            value.Role.Code,
            value.Role.Name,
            value.ScopeType,
            value.ScopeId,
            value.BranchId,
            value.Branch?.Name,
            value.IsActive)).ToArray());

    private static AdministrationSalonSettingsResult MapSalonSettings(
        SalonSettings item,
        string? logoUrl) => new(
        logoUrl,
        item.CountryCode,
        item.CurrencyCode,
        item.CurrencySymbol,
        item.CurrencyDecimalDigits,
        item.TimeZoneId,
        item.DefaultLanguageCode,
        item.DateFormat,
        item.TimeFormat,
        item.WeekStartDay,
        item.FiscalYearStartMonth,
        item.FiscalYearStartDay,
        item.InvoiceRoundingMode,
        item.InvoiceRoundingDecimalDigits,
        item.IsTaxEnabled,
        item.PricesIncludeTax,
        item.VersionNumber);

    private sealed record AdministrationScope(long UserId, long SalonId, long? BranchId);
    private sealed record PhoneRules(string CountryCode, int? MinimumLength, int? MaximumLength);
    private sealed record PreparedRoleInput(long RoleId, string ScopeType, long? BranchId);
    private sealed record PreparedUserAssignments(
        string? Email,
        string? Phone,
        IReadOnlyCollection<AdministrationUserBranchInput> Branches,
        IReadOnlyCollection<PreparedRoleInput> Roles,
        long DefaultBranchId);
}
