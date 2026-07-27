using System.Data;
using System.Text.Json;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Common.Security;
using KaifacSalon.Application.Features.Administration;
using KaifacSalon.Application.Features.Customers;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Administration;

public sealed class AdministrationManagementService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    IPasswordHasher passwordHasher)
    : IAdministrationManagementService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;

    public async Task<AdministrationOverviewResult> GetOverviewAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.UsersView, cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .Select(item => MapBranch(item))
            .ToListAsync(cancellationToken);

        var roles = await _dbContext.Roles
            .AsNoTracking()
            .Include(item => item.Permissions)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);

        var permissions = await _dbContext.Permissions
            .AsNoTracking()
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.ModuleCode)
            .ThenBy(item => item.Code)
            .Select(item => new AdministrationPermissionResult(
                item.Id, item.Code, item.Name, item.ModuleCode, item.Description))
            .ToListAsync(cancellationToken);

        var users = await UserQuery(asTracking: false)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.FullName)
            .ToListAsync(cancellationToken);

        var salonSettings = await _dbContext.SalonSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.SalonId == scope.SalonId, cancellationToken)
            ?? throw new AdministrationConflictException("Salon settings are not configured.");
        var salonLogoUrl = await _dbContext.Salons.AsNoTracking()
            .Where(item => item.Id == scope.SalonId)
            .Select(item => item.LogoUrl)
            .SingleAsync(cancellationToken);

        var languages = await GetLanguagesAsync(scope.SalonId, cancellationToken);
        var paymentMethods = await GetPaymentMethodsAsync(scope.SalonId, cancellationToken);

        return new AdministrationOverviewResult(
            branches,
            roles.Select(MapRole).ToArray(),
            permissions,
            users.Select(item => MapUser(item, scope.UserId)).ToArray(),
            MapSalonSettings(salonSettings, salonLogoUrl),
            languages,
            paymentMethods);
    }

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

    public async Task<AdministrationRoleResult> CreateRoleAsync(
        CreateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.RolesManage, cancellationToken);
        var permissionIds = await ValidatePermissionIdsAsync(command.PermissionIds, cancellationToken);
        var role = new Role
        {
            SalonId = scope.SalonId,
            Code = NormalizeCode(command.Code),
            Name = NormalizeRequired(command.Name),
            Description = NormalizeOptional(command.Description),
            CreatedByUserId = scope.UserId
        };
        _dbContext.Roles.Add(role);
        _dbContext.RolePermissions.AddRange(permissionIds.Select(id => new RolePermission
        {
            RoleId = role.Id,
            PermissionId = id
        }));
        AddAudit(scope, scope.BranchId, "ROLE_CREATED", nameof(Role), role.Id, new { role.Code, PermissionCount = permissionIds.Count });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetRoleResultAsync(scope.SalonId, role.Id, cancellationToken);
    }

    public async Task<AdministrationRoleResult> UpdateRoleAsync(
        UpdateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.RolesManage, cancellationToken);
        var role = await _dbContext.Roles
            .Include(item => item.Permissions)
            .SingleOrDefaultAsync(item => item.Id == command.Id && item.SalonId == scope.SalonId && item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new AdministrationNotFoundException("Role was not found.");
        if (string.Equals(role.Code, "OWNER", StringComparison.OrdinalIgnoreCase))
            throw new AdministrationConflictException("The system OWNER role cannot be edited.");
        EnsureVersion(role.VersionNumber, command.VersionNumber);
        var desired = await ValidatePermissionIdsAsync(command.PermissionIds, cancellationToken);
        SetOriginalVersion(role, command.VersionNumber);
        role.Name = NormalizeRequired(command.Name);
        role.Description = NormalizeOptional(command.Description);
        role.UpdatedByUserId = scope.UserId;

        var existing = role.Permissions.Select(item => item.PermissionId).ToHashSet();
        _dbContext.RolePermissions.RemoveRange(role.Permissions.Where(item => !desired.Contains(item.PermissionId)));
        _dbContext.RolePermissions.AddRange(desired.Where(id => !existing.Contains(id)).Select(id => new RolePermission
        {
            RoleId = role.Id,
            PermissionId = id
        }));
        AddAudit(scope, scope.BranchId, "ROLE_UPDATED", nameof(Role), role.Id,
            new { role.Code, PermissionCount = desired.Count });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetRoleResultAsync(scope.SalonId, role.Id, cancellationToken);
    }

    public async Task<AdministrationRoleResult> ChangeRoleStatusAsync(
        ChangeAdministrationRoleStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.RolesManage, cancellationToken);
        var role = await _dbContext.Roles.SingleOrDefaultAsync(
            item => item.Id == command.Id && item.SalonId == scope.SalonId && item.DeletedAtUtc == null,
            cancellationToken) ?? throw new AdministrationNotFoundException("Role was not found.");
        if (string.Equals(role.Code, "OWNER", StringComparison.OrdinalIgnoreCase))
            throw new AdministrationConflictException("The system OWNER role cannot be deactivated.");
        EnsureVersion(role.VersionNumber, command.VersionNumber);
        if (!command.IsActive && await _dbContext.UserRoleAssignments.AsNoTracking().AnyAsync(
                item => item.RoleId == role.Id && item.IsActive, cancellationToken))
            throw new AdministrationConflictException("Remove active user assignments before deactivating this role.");
        SetOriginalVersion(role, command.VersionNumber);
        role.IsActive = command.IsActive;
        role.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId, command.IsActive ? "ROLE_ACTIVATED" : "ROLE_DEACTIVATED",
            nameof(Role), role.Id, new { role.Code });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetRoleResultAsync(scope.SalonId, role.Id, cancellationToken);
    }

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

    public async Task<AdministrationSalonSettingsResult> UpdateSalonSettingsAsync(
        UpdateAdministrationSalonSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.CurrencyManage, cancellationToken);
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.TaxManage, cancellationToken);
        ValidateTimeZone(command.TimeZoneId);
        var languageEnabled = await _dbContext.SalonLanguages.AsNoTracking().AnyAsync(
            item => item.SalonId == scope.SalonId && item.IsEnabled &&
                    item.Language.Code == command.DefaultLanguageCode.Trim().ToLower(), cancellationToken);
        if (!languageEnabled)
            throw Validation("defaultLanguageCode", "Select an enabled salon language.");
        var settings = await _dbContext.SalonSettings.SingleOrDefaultAsync(
            item => item.SalonId == scope.SalonId, cancellationToken)
            ?? throw new AdministrationConflictException("Salon settings are not configured.");
        var salon = await _dbContext.Salons.SingleAsync(item => item.Id == scope.SalonId, cancellationToken);
        EnsureVersion(settings.VersionNumber, command.VersionNumber);
        SetOriginalVersion(settings, command.VersionNumber);
        salon.LogoUrl = NormalizeOptional(command.LogoUrl);
        settings.CurrencyCode = command.CurrencyCode.Trim().ToUpperInvariant();
        settings.CurrencySymbol = NormalizeRequired(command.CurrencySymbol);
        settings.CurrencyDecimalDigits = command.CurrencyDecimalDigits;
        settings.TimeZoneId = NormalizeRequired(command.TimeZoneId);
        settings.DefaultLanguageCode = command.DefaultLanguageCode.Trim().ToLowerInvariant();
        settings.DateFormat = NormalizeRequired(command.DateFormat);
        settings.TimeFormat = NormalizeRequired(command.TimeFormat);
        settings.WeekStartDay = command.WeekStartDay;
        settings.FiscalYearStartMonth = command.FiscalYearStartMonth;
        settings.FiscalYearStartDay = command.FiscalYearStartDay;
        settings.InvoiceRoundingMode = command.InvoiceRoundingMode.Trim().ToUpperInvariant();
        settings.InvoiceRoundingDecimalDigits = command.InvoiceRoundingDecimalDigits;
        settings.IsTaxEnabled = command.IsTaxEnabled;
        settings.PricesIncludeTax = command.PricesIncludeTax;
        settings.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId, "SALON_SETTINGS_UPDATED", nameof(SalonSettings), settings.Id,
            new { settings.CurrencyCode, settings.TimeZoneId, settings.IsTaxEnabled });
        await SaveWithHandlingAsync(cancellationToken);
        return MapSalonSettings(settings, salon.LogoUrl);
    }

    public async Task<IReadOnlyCollection<AdministrationLanguageResult>> UpdateLanguagesAsync(
        UpdateAdministrationLanguagesCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.LanguagesManage, cancellationToken);
        var enabledCodes = command.EnabledLanguageCodes.Select(item => item.Trim().ToLowerInvariant()).ToHashSet();
        var languages = await _dbContext.Languages
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);
        if (!enabledCodes.IsSubsetOf(languages.Select(item => item.Code).ToHashSet(StringComparer.OrdinalIgnoreCase)))
            throw Validation("enabledLanguageCodes", "One or more selected languages are not available.");
        var existing = await _dbContext.SalonLanguages
            .Where(item => item.SalonId == scope.SalonId)
            .ToListAsync(cancellationToken);
        if (existing.Any(item => item.IsRequired && !enabledCodes.Contains(
                languages.Single(language => language.Id == item.LanguageId).Code)))
            throw new AdministrationConflictException("Required salon languages cannot be disabled.");

        foreach (var language in languages)
        {
            var item = existing.SingleOrDefault(value => value.LanguageId == language.Id);
            if (item is null)
            {
                item = new SalonLanguage { SalonId = scope.SalonId, LanguageId = language.Id };
                _dbContext.SalonLanguages.Add(item);
            }
            item.IsEnabled = enabledCodes.Contains(language.Code);
            item.IsDefault = string.Equals(language.Code, command.DefaultLanguageCode.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        var settings = await _dbContext.SalonSettings.SingleAsync(item => item.SalonId == scope.SalonId, cancellationToken);
        settings.DefaultLanguageCode = command.DefaultLanguageCode.Trim().ToLowerInvariant();
        settings.UpdatedByUserId = scope.UserId;
        AddAudit(scope, scope.BranchId, "SALON_LANGUAGES_UPDATED", nameof(SalonLanguage), scope.SalonId,
            new { DefaultLanguage = settings.DefaultLanguageCode, EnabledLanguages = enabledCodes.Order().ToArray() });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetLanguagesAsync(scope.SalonId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AdministrationPaymentMethodResult>> UpdatePaymentMethodsAsync(
        UpdateAdministrationPaymentMethodsCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.PaymentsManage, cancellationToken);
        var methods = await _dbContext.SalonPaymentMethods
            .Include(item => item.PaymentMethod)
            .Where(item => item.SalonId == scope.SalonId)
            .ToListAsync(cancellationToken);
        var byId = methods.ToDictionary(item => item.PaymentMethodId);
        if (command.PaymentMethods.Any(item => !byId.ContainsKey(item.PaymentMethodId)))
            throw Validation("paymentMethods", "One or more payment methods are not configured for this salon.");
        foreach (var input in command.PaymentMethods)
        {
            var method = byId[input.PaymentMethodId];
            EnsureVersion(method.VersionNumber, input.VersionNumber);
            SetOriginalVersion(method, input.VersionNumber);
            method.DisplayName = NormalizeRequired(input.DisplayName);
            method.DisplayOrder = input.DisplayOrder;
            method.IsEnabled = input.IsEnabled;
            method.ProviderCode = NormalizeOptional(input.ProviderCode);
            method.SecretReference = NormalizeOptional(input.SecretReference);
            method.UpdatedByUserId = scope.UserId;
        }
        AddAudit(scope, scope.BranchId, "PAYMENT_METHODS_UPDATED", nameof(SalonPaymentMethod), scope.SalonId,
            new { Count = command.PaymentMethods.Count, Enabled = command.PaymentMethods.Count(item => item.IsEnabled) });
        await SaveWithHandlingAsync(cancellationToken);
        return await GetPaymentMethodsAsync(scope.SalonId, cancellationToken);
    }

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
        Guid salonId,
        string? email,
        string? phone,
        IReadOnlyCollection<AdministrationUserBranchInput> branchInputs,
        IReadOnlyCollection<AdministrationUserRoleInput> roleInputs,
        Guid? excludedUserId,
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
                    UserId = user.Id, BranchId = input.BranchId, IsDefault = input.IsDefault, IsActive = true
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

    private static UserRoleAssignment CreateRoleAssignment(Guid userId, AdministrationScope scope, PreparedRoleInput input) =>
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
        $"{item.RoleId:N}|{item.ScopeType}|{item.BranchId?.ToString("N") ?? string.Empty}";

    private async Task EnsureUserIdentityAvailableAsync(
        Guid salonId, string? email, string? phone, Guid? excludedUserId, CancellationToken cancellationToken)
    {
        var exists = await _dbContext.AppUsers.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId && item.DeletedAtUtc == null &&
            (!excludedUserId.HasValue || item.Id != excludedUserId.Value) &&
            ((email != null && item.EmailNormalized == email) || (phone != null && item.PhoneNormalized == phone)),
            cancellationToken);
        if (exists)
            throw new AdministrationConflictException("A user with this email address or phone number already exists.");
    }

    private async Task<string?> NormalizePhoneAsync(Guid salonId, string? phone, CancellationToken cancellationToken)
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

    private async Task<HashSet<Guid>> ValidatePermissionIdsAsync(
        IReadOnlyCollection<Guid> permissionIds,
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
        AdministrationScope scope, Guid userId, CancellationToken cancellationToken)
    {
        var user = await UserQuery(asTracking: false).SingleAsync(
            item => item.Id == userId && item.SalonId == scope.SalonId, cancellationToken);
        return MapUser(user, scope.UserId);
    }

    private async Task<AdministrationRoleResult> GetRoleResultAsync(
        Guid salonId, Guid roleId, CancellationToken cancellationToken)
    {
        var role = await _dbContext.Roles.AsNoTracking().Include(item => item.Permissions).SingleAsync(
            item => item.Id == roleId && item.SalonId == salonId, cancellationToken);
        return MapRole(role);
    }

    private async Task<Branch> GetBranchAsync(
        Guid salonId, Guid branchId, bool asTracking, CancellationToken cancellationToken)
    {
        IQueryable<Branch> query = _dbContext.Branches;
        if (!asTracking) query = query.AsNoTracking();
        return await query.SingleOrDefaultAsync(
            item => item.Id == branchId && item.SalonId == salonId && item.DeletedAtUtc == null,
            cancellationToken) ?? throw new AdministrationNotFoundException("Branch was not found.");
    }

    private async Task<IReadOnlyCollection<AdministrationLanguageResult>> GetLanguagesAsync(
        Guid salonId, CancellationToken cancellationToken) =>
        await _dbContext.Languages.AsNoTracking()
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .GroupJoin(_dbContext.SalonLanguages.AsNoTracking().Where(item => item.SalonId == salonId),
                language => language.Id, salonLanguage => salonLanguage.LanguageId,
                (language, selections) => new { language, selection = selections.FirstOrDefault() })
            .OrderBy(item => item.language.Name)
            .Select(item => new AdministrationLanguageResult(
                item.language.Id, item.language.Code, item.language.Name, item.language.NativeName,
                item.language.IsRightToLeft, item.selection != null && item.selection.IsEnabled,
                item.selection != null && item.selection.IsDefault,
                item.selection != null && item.selection.IsRequired))
            .ToListAsync(cancellationToken);

    private async Task<IReadOnlyCollection<AdministrationPaymentMethodResult>> GetPaymentMethodsAsync(
        Guid salonId, CancellationToken cancellationToken) =>
        await _dbContext.SalonPaymentMethods.AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.DisplayName)
            .Select(item => new AdministrationPaymentMethodResult(
                item.PaymentMethodId, item.PaymentMethod.Code, item.PaymentMethod.Name,
                item.DisplayName, item.DisplayOrder, item.IsEnabled, item.ProviderCode,
                item.SecretReference, item.VersionNumber))
            .ToListAsync(cancellationToken);

    private async Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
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
        try { await _dbContext.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { throw new AdministrationConcurrencyException(); }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new AdministrationConflictException("A record with the same code, email, phone or assignment already exists.");
        }
    }

    private AdministrationScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated || _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
            throw new AdministrationAuthenticationException();
        return new AdministrationScope(userId, salonId, _currentUserContext.BranchId);
    }

    private void AddAudit(AdministrationScope scope, Guid? branchId, string action,
        string entityName, Guid entityId, object metadata) =>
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
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId); }
        catch (TimeZoneNotFoundException)
        {
            var converted = OperatingSystem.IsWindows()
                ? TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId) ? windowsId : null
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId) ? ianaId : null;
            if (converted is null) throw Validation("timeZoneId", "The selected timezone is not available on this server.");
            try { _ = TimeZoneInfo.FindSystemTimeZoneById(converted); }
            catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
            { throw Validation("timeZoneId", "The selected timezone is not available on this server."); }
        }
        catch (InvalidTimeZoneException) { throw Validation("timeZoneId", "The selected timezone is invalid."); }
    }

    private static AdministrationValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private static string NormalizeRequired(string value) => value.Trim();
    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? NormalizeEmail(string? value) => NormalizeOptional(value)?.ToLowerInvariant();

    private static AdministrationBranchResult MapBranch(Branch item) => new(
        item.Id, item.Code, item.Name, item.CoverImageUrl, item.GalleryImageUrlsJson, item.Phone, item.Email, item.AddressLine1, item.AddressLine2,
        item.Locality, item.AdministrativeArea, item.PostalCode, item.CountryCode, item.TimeZoneId,
        item.IsActive, item.VersionNumber);

    private static AdministrationRoleResult MapRole(Role item) => new(
        item.Id, item.Code, item.Name, item.Description,
        item.Permissions.Select(value => value.PermissionId).Order().ToArray(),
        string.Equals(item.Code, "OWNER", StringComparison.OrdinalIgnoreCase),
        item.IsActive, item.VersionNumber);

    private static AdministrationUserResult MapUser(AppUser item, Guid currentUserId) => new(
        item.Id, item.FullName, item.AvatarUrl, item.EmailNormalized, item.PhoneNormalized, item.UserType,
        item.Id == currentUserId, item.IsActive, item.VersionNumber,
        item.BranchAccess.OrderByDescending(value => value.IsDefault).ThenBy(value => value.Branch.Name)
            .Select(value => new AdministrationUserBranchResult(
                value.BranchId, value.Branch.Code, value.Branch.Name, value.IsDefault, value.IsActive)).ToArray(),
        item.RoleAssignments.OrderBy(value => value.Role.Name).Select(value => new AdministrationUserRoleResult(
            value.Id, value.RoleId, value.Role.Code, value.Role.Name, value.ScopeType, value.ScopeId,
            value.BranchId, value.Branch?.Name, value.IsActive)).ToArray());

    private static AdministrationSalonSettingsResult MapSalonSettings(SalonSettings item, string? logoUrl) => new(
        logoUrl, item.CountryCode, item.CurrencyCode, item.CurrencySymbol, item.CurrencyDecimalDigits,
        item.TimeZoneId, item.DefaultLanguageCode, item.DateFormat, item.TimeFormat, item.WeekStartDay,
        item.FiscalYearStartMonth, item.FiscalYearStartDay, item.InvoiceRoundingMode,
        item.InvoiceRoundingDecimalDigits, item.IsTaxEnabled, item.PricesIncludeTax, item.VersionNumber);

    private sealed record AdministrationScope(Guid UserId, Guid SalonId, Guid? BranchId);
    private sealed record PhoneRules(string CountryCode, int? MinimumLength, int? MaximumLength);
    private sealed record PreparedRoleInput(Guid RoleId, string ScopeType, Guid? BranchId);
    private sealed record PreparedUserAssignments(
        string? Email,
        string? Phone,
        IReadOnlyCollection<AdministrationUserBranchInput> Branches,
        IReadOnlyCollection<PreparedRoleInput> Roles,
        Guid DefaultBranchId);
}
