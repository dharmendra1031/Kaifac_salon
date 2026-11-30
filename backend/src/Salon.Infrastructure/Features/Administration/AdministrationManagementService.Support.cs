using System.Data;
using System.Text.Json;
using Salon.Application.Features.Administration;
using Salon.Application.Common.Security;
using Salon.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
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

    private async Task<HashSet<long>> ValidatePermissionIdsAsync(
        IReadOnlyCollection<long> permissionIds,
        CancellationToken cancellationToken)
    {
        var desired = permissionIds.ToHashSet();
        var selected = await _dbContext.Permissions.AsNoTracking()
            .Where(item => desired.Contains(item.Id) && item.IsActive && item.DeletedAtUtc == null)
            .Select(item => new { item.Id, item.Code })
            .ToListAsync(cancellationToken);
        if (selected.Count != desired.Count || selected.Any(item => DeveloperPermissionBoundary.IsReserved(item.Code)))
            throw Validation("permissionIds", "Select active permissions from the permission catalog.");

        var selectedCodes = selected
            .Select(item => item.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = selectedCodes
            .SelectMany(code => AdministrationPermissionPrerequisites.GetRequired(code)
                .Where(required => !selectedCodes.Contains(required))
                .Select(required => $"{code} requires {required}."))
            .ToArray();
        if (missing.Length > 0)
            throw Validation("permissionIds", string.Join(" ", missing));

        return desired;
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
        CancellationToken cancellationToken)
    {
        var countryCode = await _dbContext.SalonSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => item.CountryCode)
            .SingleAsync(cancellationToken);

        var configured = await _dbContext.SalonPaymentMethods
            .AsNoTracking()
            .Include(item => item.PaymentMethod)
            .Where(item => item.SalonId == salonId)
            .ToListAsync(cancellationToken);
        var configuredByCatalogId = configured.ToDictionary(item => item.PaymentMethodId);

        var catalog = await _dbContext.PaymentMethodCatalog
            .AsNoTracking()
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);

        return catalog
            .Where(item =>
                configuredByCatalogId.ContainsKey(item.Id) ||
                PaymentMethodSupportsCountry(item.SupportedCountryCodesJson, countryCode))
            .Select(item =>
            {
                configuredByCatalogId.TryGetValue(item.Id, out var salonMethod);
                return new AdministrationPaymentMethodResult(
                    item.Id,
                    item.Code,
                    item.Name,
                    salonMethod?.DisplayName ?? item.Name,
                    salonMethod?.DisplayOrder ?? DefaultPaymentDisplayOrder(item.Code),
                    salonMethod?.IsEnabled ?? false,
                    salonMethod?.ProviderCode,
                    salonMethod?.SecretReference,
                    salonMethod?.VersionNumber ?? 0);
            })
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Code)
            .ToArray();
    }

    private static bool PaymentMethodSupportsCountry(string? json, string countryCode)
    {
        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            return (JsonSerializer.Deserialize<string[]>(json) ?? [])
                .Contains(countryCode, StringComparer.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static int DefaultPaymentDisplayOrder(string code) =>
        code.ToUpperInvariant() switch
        {
            "CASH" => 0,
            "UPI" or "KNET" => 10,
            "WAMD" => 20,
            "CARD" => 30,
            "VISA" => 40,
            "MASTERCARD" => 50,
            "APPLE_PAY" => 60,
            "NET_BANKING" => 70,
            "WALLET" => 80,
            _ => 100
        };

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

    private sealed record AdministrationScope(long UserId, long SalonId, long? BranchId);
}
