using System.Text.Json;
using Salon.Application.Abstractions;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed class SafeFoundationSettingsManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    FoundationSettingsManagementService innerService)
    : IFoundationSettingsManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly FoundationSettingsManagementService _innerService = innerService;

    public Task<FoundationSettingsOverviewResult> GetOverviewAsync(
        bool includeTax,
        bool includeNotifications,
        CancellationToken cancellationToken = default) =>
        _innerService.GetOverviewAsync(includeTax, includeNotifications, cancellationToken);

    public Task<BranchSettingsOverrideResult> UpdateBranchSettingsAsync(
        UpdateBranchSettingsOverrideCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateBranchSettingsAsync(command, cancellationToken);

    public Task<BookingPolicySettingsResult> UpdateBookingPolicyAsync(
        UpdateBookingPolicySettingsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateBookingPolicyAsync(command, cancellationToken);

    public Task<BranchFeatureSettingsResult> UpdateBranchFeaturesAsync(
        UpdateBranchFeatureSettingsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateBranchFeaturesAsync(command, cancellationToken);

    public Task<CustomerSignupSettingsResult> GetCustomerSignupSettingsAsync(
        CancellationToken cancellationToken = default) =>
        _innerService.GetCustomerSignupSettingsAsync(cancellationToken);

    public Task<CustomerSignupSettingsResult> UpdateCustomerSignupSettingsAsync(
        UpdateCustomerSignupSettingsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateCustomerSignupSettingsAsync(command, cancellationToken);

    public Task<TaxSchemeResult> CreateTaxSchemeAsync(
        CreateTaxSchemeCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateTaxSchemeAsync(command, cancellationToken);

    public Task<TaxSchemeResult> UpdateTaxSchemeAsync(
        UpdateTaxSchemeCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateTaxSchemeAsync(command, cancellationToken);

    public Task<TaxSchemeResult> ChangeTaxSchemeStatusAsync(
        ChangeTaxSchemeStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ChangeTaxSchemeStatusAsync(command, cancellationToken);

    public Task<TaxComponentResult> CreateTaxComponentAsync(
        CreateTaxComponentCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateTaxComponentAsync(command, cancellationToken);

    public Task<TaxComponentResult> UpdateTaxComponentAsync(
        UpdateTaxComponentCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateTaxComponentAsync(command, cancellationToken);

    public Task<TaxComponentResult> ChangeTaxComponentStatusAsync(
        ChangeTaxComponentStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ChangeTaxComponentStatusAsync(command, cancellationToken);

    public Task<TaxRateResult> CreateTaxRateAsync(
        CreateTaxRateCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateTaxRateAsync(command, cancellationToken);

    public async Task<TaxRateResult> UpdateTaxRateAsync(
        UpdateTaxRateCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateTaxRate(command);
        var scope = GetScope();
        await RequirePermissionAsync(
            scope,
            FoundationSettingsPermissionCodes.TaxManage,
            cancellationToken);

        var rate = await _dbContext.TaxRates
            .Include(item => item.TaxComponent)
                .ThenInclude(item => item.TaxScheme)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.TaxComponent.TaxScheme.SalonId == scope.SalonId,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Tax rate was not found.");

        EnsureVersion(rate.VersionNumber, command.VersionNumber);
        var resolved = await ResolveTaxScopeAsync(
            scope,
            command.ScopeType,
            command.BranchId,
            requireActiveBranch: command.IsEnabled,
            cancellationToken);

        if (command.IsEnabled)
        {
            if (!rate.TaxComponent.IsActive ||
                rate.TaxComponent.DeletedAtUtc is not null ||
                !rate.TaxComponent.TaxScheme.IsActive ||
                rate.TaxComponent.TaxScheme.DeletedAtUtc is not null)
            {
                throw new FoundationSettingsConflictException(
                    "Activate the tax scheme and component before enabling this rate.");
            }

            await EnsureNoRateOverlapAsync(
                rate.TaxComponentId,
                resolved.ScopeType,
                resolved.ScopeId,
                command.EffectiveFrom,
                command.EffectiveTo,
                rate.Id,
                cancellationToken);
        }

        _dbContext.Entry(rate)
            .Property(item => item.VersionNumber)
            .OriginalValue = command.VersionNumber;
        rate.BranchId = resolved.BranchId;
        rate.ScopeType = resolved.ScopeType;
        rate.ScopeId = resolved.ScopeId;
        rate.Percentage = command.Percentage;
        rate.EffectiveFrom = command.EffectiveFrom;
        rate.EffectiveTo = command.EffectiveTo;
        rate.IsEnabled = command.IsEnabled;
        rate.UpdatedByUserId = scope.UserId;

        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = resolved.BranchId ?? scope.BranchId,
            UserId = scope.UserId,
            Action = "TAX_RATE_UPDATED",
            EntityName = nameof(TaxRate),
            EntityId = rate.Id.ToString(),
            MetadataJson = JsonSerializer.Serialize(new
            {
                rate.ScopeType,
                rate.ScopeId,
                rate.Percentage,
                rate.EffectiveFrom,
                rate.EffectiveTo,
                rate.IsEnabled
            })
        });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new FoundationSettingsConcurrencyException();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new FoundationSettingsConflictException(
                "A tax rate already exists for this component, scope and effective-from date.");
        }

        return MapTaxRate(rate);
    }

    public Task<NotificationTemplateResult> CreateNotificationTemplateAsync(
        CreateNotificationTemplateCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateNotificationTemplateAsync(command, cancellationToken);

    public Task<NotificationTemplateResult> UpdateNotificationTemplateAsync(
        UpdateNotificationTemplateCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateNotificationTemplateAsync(command, cancellationToken);

    public async Task<NotificationTemplateResult> ChangeNotificationTemplateStatusAsync(
        ChangeNotificationTemplateStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!command.IsActive)
        {
            return await _innerService.ChangeNotificationTemplateStatusAsync(
                command,
                cancellationToken);
        }

        var scope = GetScope();
        var template = await _dbContext.NotificationTemplates
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException(
                "Notification template was not found.");

        var languageEnabled = await _dbContext.SalonLanguages
            .AsNoTracking()
            .AnyAsync(
                item => item.SalonId == scope.SalonId &&
                        item.LanguageId == template.LanguageId &&
                        item.IsEnabled &&
                        item.Language.IsActive &&
                        item.Language.DeletedAtUtc == null,
                cancellationToken);
        if (!languageEnabled)
        {
            throw new FoundationSettingsConflictException(
                "Enable the template language before activating this notification template.");
        }

        if (template.ScopeType == FoundationSettingScopeTypes.Branch)
        {
            var branchActive = template.BranchId is long branchId &&
                await _dbContext.Branches.AsNoTracking().AnyAsync(
                    item => item.Id == branchId &&
                            item.SalonId == scope.SalonId &&
                            item.IsActive &&
                            item.DeletedAtUtc == null,
                    cancellationToken);
            if (!branchActive)
            {
                throw new FoundationSettingsConflictException(
                    "Activate the template branch before activating this notification template.");
            }
        }
        else if (template.ScopeType != FoundationSettingScopeTypes.Salon ||
                 template.ScopeId != scope.SalonId ||
                 template.BranchId.HasValue)
        {
            throw new FoundationSettingsConflictException(
                "The notification template has an invalid salon or branch scope.");
        }

        return await _innerService.ChangeNotificationTemplateStatusAsync(
            command,
            cancellationToken);
    }

    private async Task<ResolvedScope> ResolveTaxScopeAsync(
        FoundationScope scope,
        string scopeType,
        long? branchId,
        bool requireActiveBranch,
        CancellationToken cancellationToken)
    {
        var normalized = scopeType.Trim().ToUpperInvariant();
        if (normalized == FoundationSettingScopeTypes.Salon)
        {
            if (branchId.HasValue)
            {
                throw Validation(
                    "branchId",
                    "Salon-scoped tax rates cannot have a branch.");
            }
            return new ResolvedScope(normalized, scope.SalonId, null);
        }

        if (normalized != FoundationSettingScopeTypes.Branch ||
            branchId is not long selectedBranchId)
        {
            throw Validation(
                "scopeType",
                "Scope must be SALON without a branch or BRANCH with a branch.");
        }

        var query = _dbContext.Branches.AsNoTracking().Where(item =>
            item.Id == selectedBranchId &&
            item.SalonId == scope.SalonId &&
            item.DeletedAtUtc == null);
        if (requireActiveBranch)
        {
            query = query.Where(item => item.IsActive);
        }

        if (!await query.AnyAsync(cancellationToken))
        {
            throw Validation(
                "branchId",
                requireActiveBranch
                    ? "Select an active branch from the current salon."
                    : "Select a branch from the current salon.");
        }

        return new ResolvedScope(normalized, selectedBranchId, selectedBranchId);
    }

    private async Task EnsureNoRateOverlapAsync(
        long taxComponentId,
        string scopeType,
        long scopeId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        long excludedRateId,
        CancellationToken cancellationToken)
    {
        var end = effectiveTo ?? DateOnly.MaxValue;
        var overlap = await _dbContext.TaxRates.AsNoTracking().AnyAsync(
            item => item.TaxComponentId == taxComponentId &&
                    item.ScopeType == scopeType &&
                    item.ScopeId == scopeId &&
                    item.IsEnabled &&
                    item.Id != excludedRateId &&
                    item.EffectiveFrom <= end &&
                    (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= effectiveFrom),
            cancellationToken);
        if (overlap)
        {
            throw new FoundationSettingsConflictException(
                "An enabled tax rate already overlaps this scope and effective-date range.");
        }
    }

    private async Task RequirePermissionAsync(
        FoundationScope scope,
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
                  assignment.ScopeType == FoundationSettingScopeTypes.Salon &&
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
            throw new FoundationSettingsAuthorizationException(
                $"Salon-level permission '{permissionCode}' is required.");
        }
    }

    private FoundationScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new FoundationSettingsAuthenticationException();
        }

        return new FoundationScope(userId, salonId, _currentUserContext.BranchId);
    }

    private static void ValidateTaxRate(UpdateTaxRateCommand command)
    {
        if (command.Id == 0)
        {
            throw Validation("id", "A valid tax rate is required.");
        }
        if (string.IsNullOrWhiteSpace(command.ScopeType))
        {
            throw Validation("scopeType", "Tax rate scope is required.");
        }
        if (command.Percentage is < 0 or > 100)
        {
            throw Validation("percentage", "Tax percentage must be between 0 and 100.");
        }
        if (command.EffectiveFrom == default)
        {
            throw Validation("effectiveFrom", "A valid effective-from date is required.");
        }
        if (command.EffectiveTo.HasValue &&
            command.EffectiveTo.Value < command.EffectiveFrom)
        {
            throw Validation(
                "effectiveTo",
                "Effective-to date cannot be before effective-from date.");
        }
        if (command.VersionNumber < 1)
        {
            throw Validation("versionNumber", "A valid record version is required.");
        }
    }

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested)
        {
            throw new FoundationSettingsConcurrencyException();
        }
    }

    private static FoundationSettingsValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    private static TaxRateResult MapTaxRate(TaxRate item) => new(
        item.Id,
        item.TaxComponentId,
        item.BranchId,
        item.ScopeType,
        item.ScopeId,
        item.Percentage,
        item.EffectiveFrom,
        item.EffectiveTo,
        item.IsEnabled,
        item.VersionNumber);

    private sealed record FoundationScope(long UserId, long SalonId, long? BranchId);
    private sealed record ResolvedScope(string ScopeType, long ScopeId, long? BranchId);
}
