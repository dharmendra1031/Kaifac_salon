using KaifacSalon.Application.Features.CustomerBenefits;
using KaifacSalon.Application.Features.Customers;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerBenefits;

public sealed class ScopedMembershipSubscriptionManagementService(
    KaifacSalonDbContext dbContext,
    MembershipPlanAccessService accessService,
    MembershipSubscriptionManagementService innerService)
    : IMembershipSubscriptionManagementService
{
    private const string CreatedAction = "MEMBERSHIP_SUBSCRIPTION_CREATED";
    private const string RenewedAction = "MEMBERSHIP_SUBSCRIPTION_RENEWED";
    private const string CancelledAction = "MEMBERSHIP_SUBSCRIPTION_CANCELLED";

    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly MembershipPlanAccessService _accessService = accessService;
    private readonly MembershipSubscriptionManagementService _innerService = innerService;

    public Task<MembershipSubscriptionOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default) =>
        _innerService.GetOptionsAsync(cancellationToken);

    public async Task<IReadOnlyCollection<MembershipSubscriptionCustomerOptionResult>> SearchCustomersAsync(
        string search,
        int limit,
        CancellationToken cancellationToken = default)
    {
        MembershipSubscriptionValidators.ValidateCustomerSearchAndThrow(search, limit);
        var normalizedSearch = await NormalizePhoneLikeSearchAsync(search, cancellationToken)
            ?? search.Trim();

        return await _innerService.SearchCustomersAsync(
            normalizedSearch,
            limit,
            cancellationToken);
    }

    public async Task<MembershipSubscriptionListResult> GetSubscriptionsAsync(
        int page,
        int pageSize,
        Guid? branchId,
        Guid? customerId,
        Guid? membershipPlanId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        MembershipSubscriptionValidators.ValidateListAndThrow(
            page,
            pageSize,
            status,
            search);
        var normalizedSearch = await NormalizePhoneLikeSearchAsync(search, cancellationToken);

        return await _innerService.GetSubscriptionsAsync(
            page,
            pageSize,
            branchId,
            customerId,
            membershipPlanId,
            status,
            normalizedSearch,
            cancellationToken);
    }

    public Task<MembershipSubscriptionResult> GetSubscriptionAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _innerService.GetSubscriptionAsync(id, cancellationToken);

    public async Task<MembershipSubscriptionResult> CreateSubscriptionAsync(
        CreateMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default)
    {
        var result = await _innerService.CreateSubscriptionAsync(command, cancellationToken);
        await AssignAuditBranchAsync(
            CreatedAction,
            result.Id,
            result.PurchaseBranchId,
            cancellationToken);
        return result;
    }

    public async Task<MembershipSubscriptionResult> RenewSubscriptionAsync(
        RenewMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default)
    {
        var result = await _innerService.RenewSubscriptionAsync(command, cancellationToken);
        await AssignAuditBranchAsync(
            RenewedAction,
            result.Id,
            result.PurchaseBranchId,
            cancellationToken);
        return result;
    }

    public async Task<MembershipSubscriptionResult> CancelSubscriptionAsync(
        CancelMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default)
    {
        MembershipSubscriptionValidators.ValidateAndThrow(command);
        var access = await GetAccessAsync(cancellationToken);
        var current = await _innerService.GetSubscriptionAsync(command.Id, cancellationToken);

        if (!access.ManageableBranchIds.Contains(current.PurchaseBranchId))
        {
            throw new MembershipSubscriptionNotFoundException(
                "Membership subscription was not found or cannot be managed.");
        }

        if (current.Status == MembershipSubscriptionStatusCodes.Cancelled)
        {
            return current;
        }

        var result = await _innerService.CancelSubscriptionAsync(command, cancellationToken);
        await AssignAuditBranchAsync(
            CancelledAction,
            result.Id,
            result.PurchaseBranchId,
            cancellationToken);
        return result;
    }

    private async Task<string?> NormalizePhoneLikeSearchAsync(
        string? search,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return null;
        }

        var normalized = search.Trim();
        if (!CustomerPhoneText.IsPhoneLikeSearch(normalized))
        {
            return normalized;
        }

        var scope = GetScope();
        var rules = await GetPhoneSearchRulesAsync(scope.SalonId, cancellationToken);
        var digits = CustomerPhoneText.NormalizeSearchDigits(
            normalized,
            rules.PhoneCountryCode,
            rules.MaximumLocalLength);

        return digits.Length == 0 ? normalized : digits;
    }

    private MembershipPlanScope GetScope()
    {
        try
        {
            return _accessService.GetScope();
        }
        catch (MembershipPlanAuthenticationException)
        {
            throw new MembershipSubscriptionAuthenticationException();
        }
    }

    private async Task<MembershipPlanAccess> GetAccessAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var scope = _accessService.GetScope();
            return await _accessService.GetAccessAsync(scope, cancellationToken);
        }
        catch (MembershipPlanAuthenticationException)
        {
            throw new MembershipSubscriptionAuthenticationException();
        }
        catch (MembershipPlanConflictException exception)
        {
            throw new MembershipSubscriptionConflictException(exception.Message);
        }
    }

    private async Task<PhoneSearchRules> GetPhoneSearchRulesAsync(
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var rules = await _dbContext.Salons
            .AsNoTracking()
            .Where(item =>
                item.Id == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.CountryProfile.IsActive &&
                item.CountryProfile.DeletedAtUtc == null)
            .Select(item => new PhoneSearchRules(
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMaxLength ?? 0))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new MembershipSubscriptionConflictException(
                "Salon country and phone rules are not configured.");

        if (CustomerPhoneText.ExtractAsciiDigits(rules.PhoneCountryCode).Length == 0 ||
            rules.MaximumLocalLength is < 1 or > 30)
        {
            throw new MembershipSubscriptionConflictException(
                "Salon phone rules are invalid. Configure a country prefix and valid phone length.");
        }

        return rules;
    }

    private async Task AssignAuditBranchAsync(
        string action,
        Guid subscriptionId,
        Guid branchId,
        CancellationToken cancellationToken)
    {
        var salonId = GetScope().SalonId;
        var entityId = subscriptionId.ToString();
        var audit = _dbContext.ChangeTracker
            .Entries<AuditLog>()
            .Select(entry => entry.Entity)
            .Where(item =>
                item.SalonId == salonId &&
                item.Action == action &&
                item.EntityName == nameof(MembershipSubscription) &&
                item.EntityId == entityId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .FirstOrDefault();

        audit ??= await _dbContext.AuditLogs
            .Where(item =>
                item.SalonId == salonId &&
                item.Action == action &&
                item.EntityName == nameof(MembershipSubscription) &&
                item.EntityId == entityId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (audit is null)
        {
            throw new MembershipSubscriptionConflictException(
                "The membership subscription audit record could not be completed.");
        }

        if (audit.BranchId == branchId)
        {
            return;
        }

        audit.BranchId = branchId;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed record PhoneSearchRules(
        string PhoneCountryCode,
        int MaximumLocalLength);
}
