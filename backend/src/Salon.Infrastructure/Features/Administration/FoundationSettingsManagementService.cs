using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using Salon.Application.Abstractions;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class FoundationSettingsManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IFoundationSettingsManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<FoundationSettingsOverviewResult> GetOverviewAsync(
        bool includeTax,
        bool includeNotifications,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.BranchSettingsManage, cancellationToken);
        if (includeTax)
            await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        if (includeNotifications)
            await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.NotificationTemplatesManage, cancellationToken);

        var salonSettings = await GetSalonSettingsAsync(scope.SalonId, cancellationToken);
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Include(item => item.Settings)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);

        var taxSchemes = includeTax
            ? await TaxSchemeQuery(asTracking: false)
                .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
                .OrderBy(item => item.Name)
                .ToListAsync(cancellationToken)
            : [];

        var templates = includeNotifications
            ? await NotificationTemplateQuery(asTracking: false)
                .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
                .OrderBy(item => item.Code)
                .ThenBy(item => item.Channel)
                .ThenBy(item => item.Language.Code)
                .ToListAsync(cancellationToken)
            : [];
        var bookingPolicies = await GetBookingPoliciesAsync(
            scope.SalonId, branches, cancellationToken);
        var branchFeatures = await GetBranchFeaturesAsync(
            scope.SalonId, branches, cancellationToken);

        return new FoundationSettingsOverviewResult(
            branches.Select(branch => MapBranchSettings(branch, salonSettings)).ToArray(),
            taxSchemes.Select(MapTaxScheme).ToArray(),
            templates.Select(MapNotificationTemplate).ToArray(),
            bookingPolicies,
            branchFeatures);
    }

    public async Task<BranchSettingsOverrideResult> UpdateBranchSettingsAsync(
        UpdateBranchSettingsOverrideCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateBranchSettings(command);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.BranchSettingsManage, cancellationToken);

        var salonSettings = await GetSalonSettingsAsync(scope.SalonId, cancellationToken);
        var branch = await _dbContext.Branches
            .Include(item => item.Settings)
            .SingleOrDefaultAsync(
                item => item.Id == command.BranchId &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Branch was not found.");

        EnsureVersion(branch.Settings.VersionNumber, command.VersionNumber);
        SetOriginalVersion(branch.Settings, command.VersionNumber);

        var effectiveTaxEnabled = command.IsTaxEnabled ?? salonSettings.IsTaxEnabled;
        var effectivePricesIncludeTax = command.PricesIncludeTax ?? salonSettings.PricesIncludeTax;
        if (effectivePricesIncludeTax && !effectiveTaxEnabled)
        {
            throw Validation(
                "pricesIncludeTax",
                "Prices cannot include tax when tax is disabled for the effective branch configuration.");
        }

        branch.Settings.CurrencyCode = NormalizeUpperOptional(command.CurrencyCode);
        branch.Settings.CurrencySymbol = NormalizeOptional(command.CurrencySymbol);
        branch.Settings.CurrencyDecimalDigits = command.CurrencyDecimalDigits;
        branch.Settings.TimeZoneId = NormalizeOptional(command.TimeZoneId);
        branch.Settings.DateFormat = NormalizeOptional(command.DateFormat);
        branch.Settings.TimeFormat = NormalizeOptional(command.TimeFormat);
        branch.Settings.InvoiceRoundingMode = NormalizeUpperOptional(command.InvoiceRoundingMode);
        branch.Settings.InvoiceRoundingDecimalDigits = command.InvoiceRoundingDecimalDigits;
        branch.Settings.IsTaxEnabled = command.IsTaxEnabled;
        branch.Settings.PricesIncludeTax = command.PricesIncludeTax;
        branch.Settings.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            branch.Id,
            "BRANCH_SETTINGS_UPDATED",
            nameof(BranchSettings),
            branch.Settings.Id,
            new
            {
                branch.Code,
                Overrides = new
                {
                    branch.Settings.CurrencyCode,
                    branch.Settings.CurrencySymbol,
                    branch.Settings.CurrencyDecimalDigits,
                    branch.Settings.TimeZoneId,
                    branch.Settings.DateFormat,
                    branch.Settings.TimeFormat,
                    branch.Settings.InvoiceRoundingMode,
                    branch.Settings.InvoiceRoundingDecimalDigits,
                    branch.Settings.IsTaxEnabled,
                    branch.Settings.PricesIncludeTax
                }
            });

        await SaveAsync(cancellationToken);
        return MapBranchSettings(branch, salonSettings);
    }

    public async Task<TaxSchemeResult> CreateTaxSchemeAsync(
        CreateTaxSchemeCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateTaxScheme(command.Code, command.Name);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        var salonSettings = await GetSalonSettingsAsync(scope.SalonId, cancellationToken);

        var scheme = new TaxScheme
        {
            SalonId = scope.SalonId,
            Code = NormalizeCode(command.Code),
            Name = NormalizeRequired(command.Name),
            CountryCode = salonSettings.CountryCode,
            PricesIncludeTax = command.PricesIncludeTax,
            CreatedByUserId = scope.UserId
        };

        _dbContext.TaxSchemes.Add(scheme);
        await SaveCreatedEntityWithAuditAsync(
            () => AddAudit(scope, scope.BranchId, "TAX_SCHEME_CREATED", nameof(TaxScheme), scheme.Id,
                new { scheme.Code, scheme.CountryCode, scheme.PricesIncludeTax }),
            cancellationToken);
        return MapTaxScheme(scheme);
    }

    public async Task<TaxSchemeResult> UpdateTaxSchemeAsync(
        UpdateTaxSchemeCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateRequired(command.Name, "name", "Tax scheme name", 120);
        ValidateVersion(command.VersionNumber);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        var scheme = await TaxSchemeQuery(asTracking: true)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Tax scheme was not found.");

        EnsureVersion(scheme.VersionNumber, command.VersionNumber);
        SetOriginalVersion(scheme, command.VersionNumber);
        scheme.Name = NormalizeRequired(command.Name);
        scheme.PricesIncludeTax = command.PricesIncludeTax;
        scheme.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId, "TAX_SCHEME_UPDATED", nameof(TaxScheme), scheme.Id,
            new { scheme.Code, scheme.PricesIncludeTax });
        await SaveAsync(cancellationToken);
        return MapTaxScheme(scheme);
    }

    public async Task<TaxSchemeResult> ChangeTaxSchemeStatusAsync(
        ChangeTaxSchemeStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateVersion(command.VersionNumber);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        var scheme = await TaxSchemeQuery(asTracking: true)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Tax scheme was not found.");

        EnsureVersion(scheme.VersionNumber, command.VersionNumber);
        if (!command.IsActive && scheme.Components.Any(component => component.IsActive))
        {
            throw new FoundationSettingsConflictException(
                "Deactivate every active tax component before deactivating this scheme.");
        }

        SetOriginalVersion(scheme, command.VersionNumber);
        scheme.IsActive = command.IsActive;
        scheme.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId,
            command.IsActive ? "TAX_SCHEME_ACTIVATED" : "TAX_SCHEME_DEACTIVATED",
            nameof(TaxScheme), scheme.Id, new { scheme.Code });
        await SaveAsync(cancellationToken);
        return MapTaxScheme(scheme);
    }

    public async Task<TaxComponentResult> CreateTaxComponentAsync(
        CreateTaxComponentCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateTaxComponent(command.Code, command.Name, command.CalculationOrder);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        var scheme = await _dbContext.TaxSchemes
            .SingleOrDefaultAsync(
                item => item.Id == command.TaxSchemeId &&
                        item.SalonId == scope.SalonId &&
                        item.IsActive &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Active tax scheme was not found.");

        var component = new TaxComponent
        {
            TaxSchemeId = scheme.Id,
            Code = NormalizeCode(command.Code),
            Name = NormalizeRequired(command.Name),
            CalculationOrder = command.CalculationOrder,
            CreatedByUserId = scope.UserId
        };
        _dbContext.TaxComponents.Add(component);
        await SaveCreatedEntityWithAuditAsync(
            () => AddAudit(scope, scope.BranchId, "TAX_COMPONENT_CREATED", nameof(TaxComponent), component.Id,
                new { SchemeId = scheme.Id, component.Code, component.CalculationOrder }),
            cancellationToken);
        return MapTaxComponent(component);
    }

    public async Task<TaxComponentResult> UpdateTaxComponentAsync(
        UpdateTaxComponentCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateRequired(command.Name, "name", "Tax component name", 120);
        ValidateCalculationOrder(command.CalculationOrder);
        ValidateVersion(command.VersionNumber);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        var component = await TaxComponentQuery(asTracking: true)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.TaxScheme.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Tax component was not found.");

        EnsureVersion(component.VersionNumber, command.VersionNumber);
        SetOriginalVersion(component, command.VersionNumber);
        component.Name = NormalizeRequired(command.Name);
        component.CalculationOrder = command.CalculationOrder;
        component.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId, "TAX_COMPONENT_UPDATED", nameof(TaxComponent), component.Id,
            new { component.Code, component.CalculationOrder });
        await SaveAsync(cancellationToken);
        return MapTaxComponent(component);
    }

    public async Task<TaxComponentResult> ChangeTaxComponentStatusAsync(
        ChangeTaxComponentStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateVersion(command.VersionNumber);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        var component = await TaxComponentQuery(asTracking: true)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.TaxScheme.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Tax component was not found.");

        EnsureVersion(component.VersionNumber, command.VersionNumber);
        if (!command.IsActive && component.Rates.Any(rate => rate.IsEnabled))
        {
            throw new FoundationSettingsConflictException(
                "Disable every active tax rate before deactivating this component.");
        }

        SetOriginalVersion(component, command.VersionNumber);
        component.IsActive = command.IsActive;
        component.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId,
            command.IsActive ? "TAX_COMPONENT_ACTIVATED" : "TAX_COMPONENT_DEACTIVATED",
            nameof(TaxComponent), component.Id, new { component.Code });
        await SaveAsync(cancellationToken);
        return MapTaxComponent(component);
    }

    public async Task<TaxRateResult> CreateTaxRateAsync(
        CreateTaxRateCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateTaxRate(command.ScopeType, command.BranchId, command.Percentage,
            command.EffectiveFrom, command.EffectiveTo, versionNumber: null);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        var component = await _dbContext.TaxComponents
            .Include(item => item.TaxScheme)
            .SingleOrDefaultAsync(
                item => item.Id == command.TaxComponentId &&
                        item.TaxScheme.SalonId == scope.SalonId &&
                        item.IsActive &&
                        item.DeletedAtUtc == null &&
                        item.TaxScheme.IsActive &&
                        item.TaxScheme.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Active tax component was not found.");

        var resolved = await ResolveScopeAsync(scope, command.ScopeType, command.BranchId, cancellationToken);
        await EnsureNoRateOverlapAsync(component.Id, resolved.ScopeType, resolved.ScopeId,
            command.EffectiveFrom, command.EffectiveTo, excludedRateId: null, cancellationToken);

        var rate = new TaxRate
        {
            TaxComponentId = component.Id,
            BranchId = resolved.BranchId,
            ScopeType = resolved.ScopeType,
            ScopeId = resolved.ScopeId,
            Percentage = command.Percentage,
            EffectiveFrom = command.EffectiveFrom,
            EffectiveTo = command.EffectiveTo,
            IsEnabled = true,
            CreatedByUserId = scope.UserId
        };
        _dbContext.TaxRates.Add(rate);
        await SaveCreatedEntityWithAuditAsync(
            () => AddAudit(scope, resolved.BranchId ?? scope.BranchId, "TAX_RATE_CREATED", nameof(TaxRate), rate.Id,
                new { component.Code, rate.ScopeType, rate.ScopeId, rate.Percentage, rate.EffectiveFrom, rate.EffectiveTo }),
            cancellationToken);
        return MapTaxRate(rate);
    }

    public async Task<TaxRateResult> UpdateTaxRateAsync(
        UpdateTaxRateCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateTaxRate(command.ScopeType, command.BranchId, command.Percentage,
            command.EffectiveFrom, command.EffectiveTo, command.VersionNumber);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.TaxManage, cancellationToken);
        var rate = await _dbContext.TaxRates
            .Include(item => item.TaxComponent)
                .ThenInclude(item => item.TaxScheme)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.TaxComponent.TaxScheme.SalonId == scope.SalonId,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Tax rate was not found.");

        EnsureVersion(rate.VersionNumber, command.VersionNumber);
        var resolved = await ResolveScopeAsync(scope, command.ScopeType, command.BranchId, cancellationToken);
        if (command.IsEnabled)
        {
            await EnsureNoRateOverlapAsync(rate.TaxComponentId, resolved.ScopeType, resolved.ScopeId,
                command.EffectiveFrom, command.EffectiveTo, rate.Id, cancellationToken);
        }

        SetOriginalVersion(rate, command.VersionNumber);
        rate.BranchId = resolved.BranchId;
        rate.ScopeType = resolved.ScopeType;
        rate.ScopeId = resolved.ScopeId;
        rate.Percentage = command.Percentage;
        rate.EffectiveFrom = command.EffectiveFrom;
        rate.EffectiveTo = command.EffectiveTo;
        rate.IsEnabled = command.IsEnabled;
        rate.UpdatedByUserId = scope.UserId;
        AddAudit(scope, resolved.BranchId ?? scope.BranchId, "TAX_RATE_UPDATED", nameof(TaxRate), rate.Id,
            new { rate.ScopeType, rate.ScopeId, rate.Percentage, rate.EffectiveFrom, rate.EffectiveTo, rate.IsEnabled });
        await SaveAsync(cancellationToken);
        return MapTaxRate(rate);
    }

    public async Task<NotificationTemplateResult> CreateNotificationTemplateAsync(
        CreateNotificationTemplateCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateNotification(command.ScopeType, command.BranchId, command.LanguageId,
            command.Code, command.Channel, command.Subject, command.Body, versionNumber: null);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.NotificationTemplatesManage, cancellationToken);
        var resolved = await ResolveScopeAsync(scope, command.ScopeType, command.BranchId, cancellationToken);
        var language = await GetEnabledLanguageAsync(scope.SalonId, command.LanguageId, cancellationToken);

        var template = new NotificationTemplate
        {
            SalonId = scope.SalonId,
            BranchId = resolved.BranchId,
            ScopeType = resolved.ScopeType,
            ScopeId = resolved.ScopeId,
            LanguageId = language.Id,
            Code = NormalizeCode(command.Code),
            Channel = command.Channel.Trim().ToUpperInvariant(),
            Subject = NormalizeOptional(command.Subject),
            BannerImageUrl = NormalizeOptional(command.BannerImageUrl),
            Body = NormalizeRequired(command.Body),
            CreatedByUserId = scope.UserId
        };
        _dbContext.NotificationTemplates.Add(template);
        await SaveCreatedEntityWithAuditAsync(
            () => AddAudit(scope, resolved.BranchId ?? scope.BranchId,
                "NOTIFICATION_TEMPLATE_CREATED", nameof(NotificationTemplate), template.Id,
                new { template.Code, template.Channel, template.ScopeType, template.ScopeId, Language = language.Code }),
            cancellationToken);
        template.Language = language;
        return MapNotificationTemplate(template);
    }

    public async Task<NotificationTemplateResult> UpdateNotificationTemplateAsync(
        UpdateNotificationTemplateCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateNotification(command.ScopeType, command.BranchId, command.LanguageId,
            command.Code, command.Channel, command.Subject, command.Body, command.VersionNumber);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.NotificationTemplatesManage, cancellationToken);
        var template = await NotificationTemplateQuery(asTracking: true)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Notification template was not found.");

        EnsureVersion(template.VersionNumber, command.VersionNumber);
        var resolved = await ResolveScopeAsync(scope, command.ScopeType, command.BranchId, cancellationToken);
        var language = await GetEnabledLanguageAsync(scope.SalonId, command.LanguageId, cancellationToken);
        SetOriginalVersion(template, command.VersionNumber);
        template.BranchId = resolved.BranchId;
        template.ScopeType = resolved.ScopeType;
        template.ScopeId = resolved.ScopeId;
        template.LanguageId = language.Id;
        template.Code = NormalizeCode(command.Code);
        template.Channel = command.Channel.Trim().ToUpperInvariant();
        template.Subject = NormalizeOptional(command.Subject);
        template.BannerImageUrl = NormalizeOptional(command.BannerImageUrl);
        template.Body = NormalizeRequired(command.Body);
        template.UpdatedByUserId = scope.UserId;
        AddAudit(scope, resolved.BranchId ?? scope.BranchId,
            "NOTIFICATION_TEMPLATE_UPDATED", nameof(NotificationTemplate), template.Id,
            new { template.Code, template.Channel, template.ScopeType, template.ScopeId, Language = language.Code });
        await SaveAsync(cancellationToken);
        template.Language = language;
        return MapNotificationTemplate(template);
    }

    public async Task<NotificationTemplateResult> ChangeNotificationTemplateStatusAsync(
        ChangeNotificationTemplateStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateVersion(command.VersionNumber);
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.NotificationTemplatesManage, cancellationToken);
        var template = await NotificationTemplateQuery(asTracking: true)
            .SingleOrDefaultAsync(
                item => item.Id == command.Id &&
                        item.SalonId == scope.SalonId &&
                        item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Notification template was not found.");

        EnsureVersion(template.VersionNumber, command.VersionNumber);
        SetOriginalVersion(template, command.VersionNumber);
        template.IsActive = command.IsActive;
        template.UpdatedByUserId = scope.UserId;
        AddAudit(scope, template.BranchId ?? scope.BranchId,
            command.IsActive ? "NOTIFICATION_TEMPLATE_ACTIVATED" : "NOTIFICATION_TEMPLATE_DEACTIVATED",
            nameof(NotificationTemplate), template.Id,
            new { template.Code, template.Channel });
        await SaveAsync(cancellationToken);
        return MapNotificationTemplate(template);
    }

    private IQueryable<TaxScheme> TaxSchemeQuery(bool asTracking)
    {
        IQueryable<TaxScheme> query = _dbContext.TaxSchemes
            .Include(item => item.Components)
                .ThenInclude(item => item.Rates);
        return asTracking ? query : query.AsNoTracking();
    }

    private IQueryable<TaxComponent> TaxComponentQuery(bool asTracking)
    {
        IQueryable<TaxComponent> query = _dbContext.TaxComponents
            .Include(item => item.TaxScheme)
            .Include(item => item.Rates);
        return asTracking ? query : query.AsNoTracking();
    }

    private IQueryable<NotificationTemplate> NotificationTemplateQuery(bool asTracking)
    {
        IQueryable<NotificationTemplate> query = _dbContext.NotificationTemplates
            .Include(item => item.Language);
        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<SalonSettings> GetSalonSettingsAsync(
        long salonId,
        CancellationToken cancellationToken) =>
        await _dbContext.SalonSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.SalonId == salonId, cancellationToken)
        ?? throw new FoundationSettingsConflictException("Salon settings are not configured.");

    private async Task<Language> GetEnabledLanguageAsync(
        long salonId,
        long languageId,
        CancellationToken cancellationToken) =>
        await _dbContext.SalonLanguages
            .AsNoTracking()
            .Where(item => item.SalonId == salonId &&
                           item.LanguageId == languageId &&
                           item.IsEnabled &&
                           item.Language.IsActive &&
                           item.Language.DeletedAtUtc == null)
            .Select(item => item.Language)
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw Validation("languageId", "Select an enabled salon language.");

    private async Task<ResolvedScope> ResolveScopeAsync(
        FoundationScope scope,
        string scopeType,
        long? branchId,
        CancellationToken cancellationToken)
    {
        var normalized = scopeType.Trim().ToUpperInvariant();
        if (normalized == FoundationSettingScopeTypes.Salon)
        {
            return new ResolvedScope(normalized, scope.SalonId, null);
        }

        if (normalized != FoundationSettingScopeTypes.Branch || branchId is not long selectedBranchId)
        {
            throw Validation("scopeType", "Scope must be SALON without a branch or BRANCH with a branch.");
        }

        var exists = await _dbContext.Branches.AsNoTracking().AnyAsync(
            item => item.Id == selectedBranchId &&
                    item.SalonId == scope.SalonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null,
            cancellationToken);
        if (!exists)
        {
            throw Validation("branchId", "Select an active branch from the current salon.");
        }

        return new ResolvedScope(normalized, selectedBranchId, selectedBranchId);
    }

    private async Task EnsureNoRateOverlapAsync(
        long taxComponentId,
        string scopeType,
        long scopeId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        long? excludedRateId,
        CancellationToken cancellationToken)
    {
        var end = effectiveTo ?? DateOnly.MaxValue;
        var overlap = await _dbContext.TaxRates.AsNoTracking().AnyAsync(
            item => item.TaxComponentId == taxComponentId &&
                    item.ScopeType == scopeType &&
                    item.ScopeId == scopeId &&
                    item.IsEnabled &&
                    (!excludedRateId.HasValue || item.Id != excludedRateId.Value) &&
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

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new FoundationSettingsConcurrencyException();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new FoundationSettingsConflictException(
                "A settings record with the same code, scope, channel, language or effective date already exists.");
        }
    }

    private async Task SaveCreatedEntityWithAuditAsync(
        Action addAudit,
        CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);
            try
            {
                // The first save obtains the SQL Server identity. The audit is then
                // persisted with that ID in the same transaction.
                await SaveAsync(cancellationToken);
                addAudit();
                await SaveAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                try { await transaction.RollbackAsync(CancellationToken.None); } catch { }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested)
        {
            throw new FoundationSettingsConcurrencyException();
        }
    }

    private void AddAudit(
        FoundationScope scope,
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

    private static BranchSettingsOverrideResult MapBranchSettings(
        Branch branch,
        SalonSettings salonSettings) => new(
        branch.Id,
        branch.Code,
        branch.Name,
        branch.IsActive,
        salonSettings.CurrencyCode,
        salonSettings.CurrencySymbol,
        salonSettings.CurrencyDecimalDigits,
        salonSettings.TimeZoneId,
        salonSettings.DateFormat,
        salonSettings.TimeFormat,
        salonSettings.InvoiceRoundingMode,
        salonSettings.InvoiceRoundingDecimalDigits,
        salonSettings.IsTaxEnabled,
        salonSettings.PricesIncludeTax,
        branch.Settings.CurrencyCode,
        branch.Settings.CurrencySymbol,
        branch.Settings.CurrencyDecimalDigits,
        branch.Settings.TimeZoneId,
        branch.Settings.DateFormat,
        branch.Settings.TimeFormat,
        branch.Settings.InvoiceRoundingMode,
        branch.Settings.InvoiceRoundingDecimalDigits,
        branch.Settings.IsTaxEnabled,
        branch.Settings.PricesIncludeTax,
        branch.Settings.VersionNumber);

    private static TaxSchemeResult MapTaxScheme(TaxScheme item) => new(
        item.Id,
        item.Code,
        item.Name,
        item.CountryCode,
        item.PricesIncludeTax,
        item.IsActive,
        item.VersionNumber,
        item.Components
            .Where(component => component.DeletedAtUtc == null)
            .OrderBy(component => component.CalculationOrder)
            .ThenBy(component => component.Name)
            .Select(MapTaxComponent)
            .ToArray());

    private static TaxComponentResult MapTaxComponent(TaxComponent item) => new(
        item.Id,
        item.TaxSchemeId,
        item.Code,
        item.Name,
        item.CalculationOrder,
        item.IsActive,
        item.VersionNumber,
        item.Rates
            .OrderBy(rate => rate.ScopeType)
            .ThenBy(rate => rate.ScopeId)
            .ThenByDescending(rate => rate.EffectiveFrom)
            .Select(MapTaxRate)
            .ToArray());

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

    private static NotificationTemplateResult MapNotificationTemplate(NotificationTemplate item) => new(
        item.Id,
        item.BranchId,
        item.ScopeType,
        item.ScopeId,
        item.LanguageId,
        item.Language.Code,
        item.Language.Name,
        item.Code,
        item.Channel,
        item.Subject,
        item.BannerImageUrl,
        item.Body,
        item.IsActive,
        item.VersionNumber);

    private static void ValidateBranchSettings(UpdateBranchSettingsOverrideCommand command)
    {
        if (command.BranchId == 0)
        {
            throw Validation("branchId", "A valid branch is required.");
        }
        ValidateVersion(command.VersionNumber);
        ValidateOptional(command.CurrencyCode, "currencyCode", "Currency code", 3);
        ValidateOptional(command.CurrencySymbol, "currencySymbol", "Currency symbol", 12);
        ValidateOptional(command.TimeZoneId, "timeZoneId", "Timezone", 100);
        ValidateOptional(command.DateFormat, "dateFormat", "Date format", 40);
        ValidateOptional(command.TimeFormat, "timeFormat", "Time format", 40);
        ValidateOptional(command.InvoiceRoundingMode, "invoiceRoundingMode", "Rounding mode", 30);
        if (command.CurrencyDecimalDigits is < 0 or > 4)
        {
            throw Validation("currencyDecimalDigits", "Currency decimal digits must be between 0 and 4.");
        }
        if (command.InvoiceRoundingDecimalDigits is < 0 or > 4)
        {
            throw Validation("invoiceRoundingDecimalDigits", "Rounding decimal digits must be between 0 and 4.");
        }
        if (!string.IsNullOrWhiteSpace(command.TimeZoneId))
        {
            ValidateTimeZone(command.TimeZoneId.Trim());
        }
    }

    private static void ValidateTaxScheme(string code, string name)
    {
        ValidateCode(code, "code", "Tax scheme code", 50);
        ValidateRequired(name, "name", "Tax scheme name", 120);
    }

    private static void ValidateTaxComponent(string code, string name, int calculationOrder)
    {
        ValidateCode(code, "code", "Tax component code", 50);
        ValidateRequired(name, "name", "Tax component name", 120);
        ValidateCalculationOrder(calculationOrder);
    }

    private static void ValidateCalculationOrder(int calculationOrder)
    {
        if (calculationOrder is < 0 or > 100)
        {
            throw Validation("calculationOrder", "Calculation order must be between 0 and 100.");
        }
    }

    private static void ValidateTaxRate(
        string scopeType,
        long? branchId,
        decimal percentage,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        long? versionNumber)
    {
        ValidateScope(scopeType, branchId);
        if (percentage is < 0 or > 100)
        {
            throw Validation("percentage", "Tax percentage must be between 0 and 100.");
        }
        if (effectiveTo.HasValue && effectiveTo.Value < effectiveFrom)
        {
            throw Validation("effectiveTo", "Effective-to date cannot be before effective-from date.");
        }
        if (versionNumber.HasValue)
        {
            ValidateVersion(versionNumber.Value);
        }
    }

    private static void ValidateNotification(
        string scopeType,
        long? branchId,
        long languageId,
        string code,
        string channel,
        string? subject,
        string body,
        long? versionNumber)
    {
        ValidateScope(scopeType, branchId);
        if (languageId == 0)
        {
            throw Validation("languageId", "Select an enabled language.");
        }
        ValidateCode(code, "code", "Template code", 100);
        if (!NotificationChannelCodes.All.Contains(channel.Trim()))
        {
            throw Validation("channel", "Channel must be WHATSAPP, SMS or PUSH.");
        }
        ValidateOptional(subject, "subject", "Subject", 250);
        ValidateRequired(body, "body", "Template body", 10000);
        if (versionNumber.HasValue)
        {
            ValidateVersion(versionNumber.Value);
        }
    }

    private static void ValidateScope(string scopeType, long? branchId)
    {
        var normalized = scopeType?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalized == FoundationSettingScopeTypes.Salon && branchId.HasValue)
        {
            throw Validation("branchId", "Salon-scoped settings cannot have a branch.");
        }
        if (normalized == FoundationSettingScopeTypes.Branch && !branchId.HasValue)
        {
            throw Validation("branchId", "Branch-scoped settings require a branch.");
        }
        if (normalized is not FoundationSettingScopeTypes.Salon and not FoundationSettingScopeTypes.Branch)
        {
            throw Validation("scopeType", "Scope must be SALON or BRANCH.");
        }
    }

    private static void ValidateCode(string? value, string field, string display, int max)
    {
        ValidateRequired(value, field, display, max);
        if (!CodePattern().IsMatch(value!.Trim()))
        {
            throw Validation(field, $"{display} can contain letters, digits, hyphens and underscores only.");
        }
    }

    private static void ValidateRequired(string? value, string field, string display, int max)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
        {
            throw Validation(field, $"{display} is required.");
        }
        if (normalized.Length > max)
        {
            throw Validation(field, $"{display} cannot exceed {max} characters.");
        }
    }

    private static void ValidateOptional(string? value, string field, string display, int max)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > max)
        {
            throw Validation(field, $"{display} cannot exceed {max} characters.");
        }
    }

    private static void ValidateVersion(long versionNumber)
    {
        if (versionNumber < 1)
        {
            throw Validation("versionNumber", "A valid record version is required.");
        }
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
            {
                throw Validation("timeZoneId", "The selected timezone is not available on this server.");
            }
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

    private static FoundationSettingsValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private static string NormalizeRequired(string value) => value.Trim();
    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();
    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? NormalizeUpperOptional(string? value) =>
        NormalizeOptional(value)?.ToUpperInvariant();

    [GeneratedRegex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();

    private sealed record FoundationScope(long UserId, long SalonId, long? BranchId);
    private sealed record ResolvedScope(string ScopeType, long ScopeId, long? BranchId);
}
