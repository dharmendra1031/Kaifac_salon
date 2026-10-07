using System.Data;
using System.Text.RegularExpressions;
using Salon.Application.Abstractions;
using Salon.Application.Features.Administration;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class FoundationSettingsIntegrityService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    SafeFoundationSettingsManagementService innerService)
    : IFoundationSettingsManagementService
{
    private static readonly IReadOnlySet<string> RoundingModes = new HashSet<string>(
        ["HALF_UP", "HALF_EVEN", "DOWN", "UP"],
        StringComparer.OrdinalIgnoreCase);

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly SafeFoundationSettingsManagementService _innerService = innerService;

    public Task<FoundationSettingsOverviewResult> GetOverviewAsync(
        bool includeTax,
        bool includeNotifications,
        CancellationToken cancellationToken = default) =>
        _innerService.GetOverviewAsync(includeTax, includeNotifications, cancellationToken);

    public Task<BranchSettingsOverrideResult> UpdateBranchSettingsAsync(
        UpdateBranchSettingsOverrideCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(command.CurrencyCode) &&
            !CurrencyCodePattern().IsMatch(command.CurrencyCode.Trim()))
        {
            throw Validation("currencyCode", "Currency code must contain exactly three letters.");
        }

        if (!string.IsNullOrWhiteSpace(command.InvoiceRoundingMode) &&
            !RoundingModes.Contains(command.InvoiceRoundingMode.Trim()))
        {
            throw Validation(
                "invoiceRoundingMode",
                "Rounding mode must be HALF_UP, HALF_EVEN, DOWN or UP.");
        }

        return _innerService.UpdateBranchSettingsAsync(command, cancellationToken);
    }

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

    public async Task<TaxComponentResult> ChangeTaxComponentStatusAsync(
        ChangeTaxComponentStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.IsActive)
        {
            var scope = GetScope();
            await RequireTaxPermissionAsync(scope, cancellationToken);

            var componentState = await _dbContext.TaxComponents.AsNoTracking()
                .Where(component => component.Id == command.Id &&
                                    component.DeletedAtUtc == null &&
                                    component.TaxScheme.SalonId == scope.SalonId &&
                                    component.TaxScheme.DeletedAtUtc == null)
                .Select(component => new
                {
                    SchemeIsActive = component.TaxScheme.IsActive
                })
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new FoundationSettingsNotFoundException("Tax component was not found.");

            if (!componentState.SchemeIsActive)
            {
                throw new FoundationSettingsConflictException(
                    "Activate the parent tax scheme before activating this component.");
            }
        }

        return await _innerService.ChangeTaxComponentStatusAsync(command, cancellationToken);
    }

    public Task<TaxRateResult> CreateTaxRateAsync(
        CreateTaxRateCommand command,
        CancellationToken cancellationToken = default)
    {
        EnsureEffectiveDate(command.EffectiveFrom);
        return ExecuteSerializableAsync(
            () => _innerService.CreateTaxRateAsync(command, cancellationToken),
            cancellationToken);
    }

    public Task<TaxRateResult> UpdateTaxRateAsync(
        UpdateTaxRateCommand command,
        CancellationToken cancellationToken = default)
    {
        EnsureEffectiveDate(command.EffectiveFrom);
        return ExecuteSerializableAsync(
            () => _innerService.UpdateTaxRateAsync(command, cancellationToken),
            cancellationToken);
    }

    public Task<NotificationTemplateResult> CreateNotificationTemplateAsync(
        CreateNotificationTemplateCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateNotificationTemplateAsync(command, cancellationToken);

    public Task<NotificationTemplateResult> UpdateNotificationTemplateAsync(
        UpdateNotificationTemplateCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateNotificationTemplateAsync(command, cancellationToken);

    public Task<NotificationTemplateResult> ChangeNotificationTemplateStatusAsync(
        ChangeNotificationTemplateStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ChangeNotificationTemplateStatusAsync(command, cancellationToken);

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
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                }

                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private async Task RequireTaxPermissionAsync(
        FoundationScope scope,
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
                  permission.Code == FoundationSettingsPermissionCodes.TaxManage &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select permission.Id)
            .AnyAsync(cancellationToken);

        if (!allowed)
        {
            throw new FoundationSettingsAuthorizationException(
                $"Salon-level permission '{FoundationSettingsPermissionCodes.TaxManage}' is required.");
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

        return new FoundationScope(userId, salonId);
    }

    private static void EnsureEffectiveDate(DateOnly effectiveFrom)
    {
        if (effectiveFrom == default)
        {
            throw Validation("effectiveFrom", "A valid effective-from date is required.");
        }
    }

    private static FoundationSettingsValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    [GeneratedRegex("^[A-Za-z]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex CurrencyCodePattern();

    private sealed record FoundationScope(long UserId, long SalonId);
}
