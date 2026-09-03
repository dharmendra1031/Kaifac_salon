using System.Text.Json;
using Salon.Application.Features.CustomerBenefits;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.CustomerBenefits;

public sealed class MembershipSubscriptionManagementService(
    SalonDbContext dbContext,
    MembershipPlanAccessService accessService)
    : IMembershipSubscriptionManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly MembershipPlanAccessService _accessService = accessService;

    private DbSet<MembershipSubscription> Subscriptions =>
        _dbContext.Set<MembershipSubscription>();

    public async Task<MembershipSubscriptionOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var (scope, access) = await GetAccessAsync(cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new MembershipSubscriptionBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                item.IsActive,
                access.ManageableBranchIds.Contains(item.Id)))
            .ToArrayAsync(cancellationToken);

        var plans = await _dbContext.MembershipPlans
            .AsNoTracking()
            .Include(item => item.BranchAvailability)
                .ThenInclude(item => item.Branch)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);

        var planOptions = plans
            .Select(plan => new MembershipSubscriptionPlanOptionResult(
                plan.Id,
                plan.Code,
                plan.NameEnglish,
                plan.NameArabic,
                plan.Price,
                plan.ValidityDays,
                plan.DiscountPercentage,
                plan.BranchAvailability
                    .Where(branch =>
                        branch.IsActive &&
                        branch.DeletedAtUtc == null &&
                        branch.Branch.IsActive &&
                        branch.Branch.DeletedAtUtc == null &&
                        access.ReadableBranchIds.Contains(branch.BranchId))
                    .OrderBy(branch => branch.Branch.Name)
                    .Select(branch => new MembershipSubscriptionPlanBranchOptionResult(
                        branch.BranchId,
                        branch.OverridePrice ?? plan.Price))
                    .ToArray()))
            .Where(plan => plan.Branches.Count > 0)
            .ToArray();

        return new MembershipSubscriptionOptionsResult(
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            today,
            branches,
            planOptions);
    }

    public async Task<IReadOnlyCollection<MembershipSubscriptionCustomerOptionResult>> SearchCustomersAsync(
        string search,
        int limit,
        CancellationToken cancellationToken = default)
    {
        MembershipSubscriptionValidators.ValidateCustomerSearchAndThrow(search, limit);
        var (scope, _) = await GetAccessAsync(cancellationToken);
        var normalized = search.Trim();
        var digits = new string(normalized.Where(char.IsDigit).ToArray());

        return await _dbContext.Customers
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                (item.Code.Contains(normalized) ||
                 item.FullName.Contains(normalized) ||
                 (digits.Length > 0 && item.MobileNormalized.Contains(digits))))
            .OrderBy(item => item.FullName)
            .ThenBy(item => item.Code)
            .Take(limit)
            .Select(item => new MembershipSubscriptionCustomerOptionResult(
                item.Id,
                item.Code,
                item.FullName,
                item.MobileNormalized))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<MembershipSubscriptionListResult> GetSubscriptionsAsync(
        int page,
        int pageSize,
        long? branchId,
        long? customerId,
        long? membershipPlanId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        MembershipSubscriptionValidators.ValidateListAndThrow(
            page,
            pageSize,
            status,
            search);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        ValidateReadableBranch(access, branchId);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        var normalizedSearch = NormalizeOptional(search);
        var normalizedStatus = NormalizeOptional(status)?.ToUpperInvariant();

        var query = SubscriptionQuery(asTracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.ReadableBranchIds.Contains(item.PurchaseBranchId));

        if (branchId is long requestedBranchId)
        {
            query = query.Where(item => item.PurchaseBranchId == requestedBranchId);
        }

        if (customerId is long requestedCustomerId)
        {
            query = query.Where(item => item.CustomerId == requestedCustomerId);
        }

        if (membershipPlanId is long requestedPlanId)
        {
            query = query.Where(item => item.MembershipPlanId == requestedPlanId);
        }

        if (normalizedSearch is not null)
        {
            var digits = new string(normalizedSearch.Where(char.IsDigit).ToArray());
            query = query.Where(item =>
                item.Customer.Code.Contains(normalizedSearch) ||
                item.Customer.FullName.Contains(normalizedSearch) ||
                (digits.Length > 0 && item.Customer.MobileNormalized.Contains(digits)) ||
                item.PlanCodeSnapshot.Contains(normalizedSearch) ||
                item.PlanNameEnglishSnapshot.Contains(normalizedSearch) ||
                item.PlanNameArabicSnapshot.Contains(normalizedSearch));
        }

        query = ApplyStatusFilter(query, normalizedStatus, today);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(item => item.PurchaseDate)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);

        return new MembershipSubscriptionListResult(
            page,
            pageSize,
            totalCount,
            totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize),
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            today,
            items.Select(item => MapSubscription(item, today)).ToArray());
    }

    public async Task<MembershipSubscriptionResult> GetSubscriptionAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var (scope, access) = await GetAccessAsync(cancellationToken);
        var subscription = await GetSubscriptionEntityAsync(
            scope.SalonId,
            id,
            asTracking: false,
            cancellationToken);
        ValidateReadableBranch(access, subscription.PurchaseBranchId);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        return MapSubscription(subscription, today);
    }

    public async Task<MembershipSubscriptionResult> CreateSubscriptionAsync(
        CreateMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default)
    {
        MembershipSubscriptionValidators.ValidateAndThrow(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        ValidateManageableBranch(access, command.PurchaseBranchId);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        MembershipSubscriptionValidators.ValidateStartDateAndThrow(
            command.StartDate,
            today);

        var customer = await GetActiveCustomerAsync(
            scope.SalonId,
            command.CustomerId,
            cancellationToken);
        var planSelection = await GetActivePlanSelectionAsync(
            scope.SalonId,
            command.MembershipPlanId,
            command.PurchaseBranchId,
            cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        ValidatePaidAmount(command.PaidAmount, planSelection.EffectivePrice, currency);
        var expiryDate = CalculateExpiryDate(
            command.StartDate,
            planSelection.Plan.ValidityDays);

        await EnsureNoOverlapAsync(
            scope.SalonId,
            customer.Id,
            command.StartDate,
            expiryDate,
            excludedId: null,
            cancellationToken);

        var subscription = CreateSubscriptionEntity(
            scope,
            customer,
            planSelection,
            command.PurchaseBranchId,
            today,
            command.StartDate,
            expiryDate,
            command.PaidAmount,
            renewedFromSubscriptionId: null);

        Subscriptions.Add(subscription);
        await SaveWithWriteHandlingAsync(
            "The membership subscription conflicts with an existing renewal or subscription record.",
            cancellationToken);

        AddAudit(
            scope,
            "MEMBERSHIP_SUBSCRIPTION_CREATED",
            subscription.Id,
            new
            {
                subscription.CustomerId,
                subscription.MembershipPlanId,
                subscription.PurchaseBranchId,
                subscription.PurchasedPrice,
                subscription.StartDate,
                subscription.ExpiryDate
            });

        await SaveWithWriteHandlingAsync(
            "The membership subscription conflicts with an existing renewal or subscription record.",
            cancellationToken);
        return MapSubscription(subscription, today);
    }

    public async Task<MembershipSubscriptionResult> RenewSubscriptionAsync(
        RenewMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default)
    {
        MembershipSubscriptionValidators.ValidateAndThrow(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        ValidateManageableBranch(access, command.PurchaseBranchId);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        MembershipSubscriptionValidators.ValidateStartDateAndThrow(
            command.StartDate,
            today);

        var source = await GetSubscriptionEntityAsync(
            scope.SalonId,
            command.Id,
            asTracking: false,
            cancellationToken);
        ValidateReadableBranch(access, source.PurchaseBranchId);
        EnsureVersion(source.VersionNumber, command.VersionNumber);
        var sourceStatus = GetStatus(source, today);
        if (sourceStatus is MembershipSubscriptionStatusCodes.Cancelled or
            MembershipSubscriptionStatusCodes.Scheduled)
        {
            throw new MembershipSubscriptionConflictException(
                "Only an active or expired membership subscription can be renewed.");
        }

        if (source.Renewals.Any())
        {
            throw new MembershipSubscriptionConflictException(
                "This membership subscription has already been renewed.");
        }

        if (command.StartDate <= source.ExpiryDate)
        {
            throw new MembershipSubscriptionValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["startDate"] =
                    ["Renewal start date must be after the current subscription expiry date."]
                });
        }

        var customer = await GetActiveCustomerAsync(
            scope.SalonId,
            source.CustomerId,
            cancellationToken);
        var planSelection = await GetActivePlanSelectionAsync(
            scope.SalonId,
            source.MembershipPlanId,
            command.PurchaseBranchId,
            cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        ValidatePaidAmount(command.PaidAmount, planSelection.EffectivePrice, currency);
        var expiryDate = CalculateExpiryDate(
            command.StartDate,
            planSelection.Plan.ValidityDays);

        await EnsureNoOverlapAsync(
            scope.SalonId,
            source.CustomerId,
            command.StartDate,
            expiryDate,
            excludedId: source.Id,
            cancellationToken);

        var renewal = CreateSubscriptionEntity(
            scope,
            customer,
            planSelection,
            command.PurchaseBranchId,
            today,
            command.StartDate,
            expiryDate,
            command.PaidAmount,
            source.Id);

        Subscriptions.Add(renewal);
        await SaveWithWriteHandlingAsync(
            "This membership subscription has already been renewed or conflicts with another subscription.",
            cancellationToken);

        AddAudit(
            scope,
            "MEMBERSHIP_SUBSCRIPTION_RENEWED",
            renewal.Id,
            new
            {
                RenewedFromSubscriptionId = source.Id,
                renewal.CustomerId,
                renewal.MembershipPlanId,
                renewal.PurchaseBranchId,
                renewal.PurchasedPrice,
                renewal.StartDate,
                renewal.ExpiryDate
            });

        await SaveWithWriteHandlingAsync(
            "This membership subscription has already been renewed or conflicts with another subscription.",
            cancellationToken);
        return MapSubscription(renewal, today);
    }

    public async Task<MembershipSubscriptionResult> CancelSubscriptionAsync(
        CancelMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default)
    {
        MembershipSubscriptionValidators.ValidateAndThrow(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        var subscription = await GetSubscriptionEntityAsync(
            scope.SalonId,
            command.Id,
            asTracking: true,
            cancellationToken);
        ValidateManageableBranch(access, subscription.PurchaseBranchId);
        EnsureVersion(subscription.VersionNumber, command.VersionNumber);
        var today = await GetSalonTodayAsync(scope.SalonId, cancellationToken);
        var status = GetStatus(subscription, today);

        if (status == MembershipSubscriptionStatusCodes.Cancelled)
        {
            return MapSubscription(subscription, today);
        }

        if (status == MembershipSubscriptionStatusCodes.Expired)
        {
            throw new MembershipSubscriptionConflictException(
                "An expired membership subscription cannot be cancelled.");
        }

        SetOriginalVersion(subscription, command.VersionNumber);
        subscription.CancelledAtUtc = DateTime.UtcNow;
        subscription.CancellationReason = command.Reason.Trim();
        subscription.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "MEMBERSHIP_SUBSCRIPTION_CANCELLED",
            subscription.Id,
            new
            {
                subscription.CustomerId,
                subscription.PurchaseBranchId,
                subscription.CancelledAtUtc,
                subscription.CancellationReason
            });

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return MapSubscription(subscription, today);
    }

    private IQueryable<MembershipSubscription> SubscriptionQuery(bool asTracking)
    {
        IQueryable<MembershipSubscription> query = Subscriptions
            .Include(item => item.Customer)
            .Include(item => item.MembershipPlan)
            .Include(item => item.PurchaseBranch)
            .Include(item => item.Renewals);

        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<MembershipSubscription> GetSubscriptionEntityAsync(
        long salonId,
        long id,
        bool asTracking,
        CancellationToken cancellationToken) =>
        await SubscriptionQuery(asTracking).SingleOrDefaultAsync(item =>
            item.Id == id && item.SalonId == salonId,
            cancellationToken)
        ?? throw new MembershipSubscriptionNotFoundException(
            "Membership subscription was not found.");

    private async Task<Customer> GetActiveCustomerAsync(
        long salonId,
        long customerId,
        CancellationToken cancellationToken) =>
        await _dbContext.Customers.SingleOrDefaultAsync(item =>
            item.Id == customerId &&
            item.SalonId == salonId &&
            item.IsActive &&
            item.DeletedAtUtc == null,
            cancellationToken)
        ?? throw new MembershipSubscriptionConflictException(
            "Select an active customer from this salon.");

    private async Task<PlanSelection> GetActivePlanSelectionAsync(
        long salonId,
        long membershipPlanId,
        long branchId,
        CancellationToken cancellationToken)
    {
        var plan = await _dbContext.MembershipPlans
            .Include(item => item.BranchAvailability)
                .ThenInclude(item => item.Branch)
            .SingleOrDefaultAsync(item =>
                item.Id == membershipPlanId &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new MembershipSubscriptionConflictException(
                "Select an active membership plan from this salon.");

        var availability = plan.BranchAvailability.SingleOrDefault(item =>
            item.BranchId == branchId &&
            item.IsActive &&
            item.DeletedAtUtc == null &&
            item.Branch.IsActive &&
            item.Branch.DeletedAtUtc == null)
            ?? throw new MembershipSubscriptionConflictException(
                "The selected membership plan is not available in this active branch.");

        return new PlanSelection(
            plan,
            availability.Branch,
            availability.OverridePrice ?? plan.Price);
    }

    private async Task EnsureNoOverlapAsync(
        long salonId,
        long customerId,
        DateOnly startDate,
        DateOnly expiryDate,
        long? excludedId,
        CancellationToken cancellationToken)
    {
        var overlaps = await Subscriptions.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId &&
            item.CustomerId == customerId &&
            item.CancelledAtUtc == null &&
            item.StartDate <= expiryDate &&
            item.ExpiryDate >= startDate &&
            (!excludedId.HasValue || item.Id != excludedId.Value),
            cancellationToken);

        if (overlaps)
        {
            throw new MembershipSubscriptionConflictException(
                "The customer already has a non-cancelled membership subscription in this date range.");
        }
    }

    private static MembershipSubscription CreateSubscriptionEntity(
        MembershipPlanScope scope,
        Customer customer,
        PlanSelection selection,
        long purchaseBranchId,
        DateOnly purchaseDate,
        DateOnly startDate,
        DateOnly expiryDate,
        decimal paidAmount,
        long? renewedFromSubscriptionId) =>
        new()
        {
            SalonId = scope.SalonId,
            CustomerId = customer.Id,
            Customer = customer,
            MembershipPlanId = selection.Plan.Id,
            MembershipPlan = selection.Plan,
            PurchaseBranchId = purchaseBranchId,
            PurchaseBranch = selection.Branch,
            RenewedFromSubscriptionId = renewedFromSubscriptionId,
            PlanCodeSnapshot = selection.Plan.Code,
            PlanNameEnglishSnapshot = selection.Plan.NameEnglish,
            PlanNameArabicSnapshot = selection.Plan.NameArabic,
            PlanPriceSnapshot = selection.Plan.Price,
            PurchasedPrice = selection.EffectivePrice,
            PaidAmount = paidAmount,
            ValidityDaysSnapshot = selection.Plan.ValidityDays,
            DiscountPercentageSnapshot = selection.Plan.DiscountPercentage,
            PurchaseDate = purchaseDate,
            StartDate = startDate,
            ExpiryDate = expiryDate,
            CreatedByUserId = scope.UserId
        };

    private static IQueryable<MembershipSubscription> ApplyStatusFilter(
        IQueryable<MembershipSubscription> query,
        string? status,
        DateOnly today)
    {
        return status switch
        {
            MembershipSubscriptionStatusCodes.Scheduled => query.Where(item =>
                item.CancelledAtUtc == null && item.StartDate > today),
            MembershipSubscriptionStatusCodes.Active => query.Where(item =>
                item.CancelledAtUtc == null &&
                item.StartDate <= today &&
                item.ExpiryDate >= today),
            MembershipSubscriptionStatusCodes.Expired => query.Where(item =>
                item.CancelledAtUtc == null && item.ExpiryDate < today),
            MembershipSubscriptionStatusCodes.Cancelled => query.Where(item =>
                item.CancelledAtUtc != null),
            _ => query
        };
    }

    private static MembershipSubscriptionResult MapSubscription(
        MembershipSubscription item,
        DateOnly today) =>
        new(
            item.Id,
            item.CustomerId,
            item.Customer.Code,
            item.Customer.FullName,
            item.Customer.MobileNormalized,
            item.MembershipPlanId,
            item.PlanCodeSnapshot,
            item.PlanNameEnglishSnapshot,
            item.PlanNameArabicSnapshot,
            item.PurchaseBranchId,
            item.PurchaseBranch.Code,
            item.PurchaseBranch.Name,
            item.PlanPriceSnapshot,
            item.PurchasedPrice,
            item.PaidAmount,
            item.ValidityDaysSnapshot,
            item.DiscountPercentageSnapshot,
            item.PurchaseDate,
            item.StartDate,
            item.ExpiryDate,
            GetStatus(item, today),
            item.CancelledAtUtc,
            item.CancellationReason,
            item.RenewedFromSubscriptionId,
            item.Renewals.Select(renewal => (long?)renewal.Id).SingleOrDefault(),
            item.VersionNumber);

    private static string GetStatus(
        MembershipSubscription item,
        DateOnly today)
    {
        if (item.CancelledAtUtc.HasValue)
        {
            return MembershipSubscriptionStatusCodes.Cancelled;
        }

        if (item.StartDate > today)
        {
            return MembershipSubscriptionStatusCodes.Scheduled;
        }

        return item.ExpiryDate < today
            ? MembershipSubscriptionStatusCodes.Expired
            : MembershipSubscriptionStatusCodes.Active;
    }

    private async Task<(MembershipPlanScope Scope, MembershipPlanAccess Access)> GetAccessAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, cancellationToken);
            return (scope, access);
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

    private static void ValidateReadableBranch(
        MembershipPlanAccess access,
        long? branchId)
    {
        if (branchId is long requestedBranchId &&
            !access.ReadableBranchIds.Contains(requestedBranchId))
        {
            throw new MembershipSubscriptionNotFoundException("Branch was not found.");
        }
    }

    private static void ValidateManageableBranch(
        MembershipPlanAccess access,
        long branchId)
    {
        if (!access.ManageableBranchIds.Contains(branchId))
        {
            throw new MembershipSubscriptionNotFoundException(
                "Branch was not found or cannot be managed.");
        }
    }

    private static DateOnly CalculateExpiryDate(DateOnly startDate, int validityDays)
    {
        try
        {
            return startDate.AddDays(validityDays - 1);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new MembershipSubscriptionValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["startDate"] = ["Membership dates exceed the supported calendar range."]
                });
        }
    }

    private static void ValidatePaidAmount(
        decimal paidAmount,
        decimal purchasedPrice,
        CurrencySettings currency)
    {
        if (decimal.Round(paidAmount, currency.DecimalDigits) != paidAmount)
        {
            throw new MembershipSubscriptionValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["paidAmount"] =
                    [
                        $"Paid amount can contain a maximum of {currency.DecimalDigits} decimal place" +
                        $"{(currency.DecimalDigits == 1 ? string.Empty : "s")} for {currency.CurrencyCode}."
                    ]
                });
        }

        if (paidAmount != purchasedPrice)
        {
            throw new MembershipSubscriptionValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["paidAmount"] =
                    ["Paid amount must equal the current branch membership price until POS payment integration is available."]
                });
        }
    }

    private async Task<CurrencySettings> GetCurrencySettingsAsync(
        long salonId,
        CancellationToken cancellationToken)
    {
        var settings = await _dbContext.SalonSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => new CurrencySettings(
                item.CurrencyCode,
                item.CurrencySymbol,
                item.CurrencyDecimalDigits))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new MembershipSubscriptionConflictException(
                "Salon currency settings are not configured.");

        if (settings.DecimalDigits is < 0 or > 4)
        {
            throw new MembershipSubscriptionConflictException(
                "Salon currency decimal digits must be between 0 and 4.");
        }

        return settings;
    }

    private async Task<DateOnly> GetSalonTodayAsync(
        long salonId,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await _dbContext.SalonSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => item.TimeZoneId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new MembershipSubscriptionConflictException(
                "Salon timezone is not configured.");

        var timeZone = ResolveTimeZone(timeZoneId);
        return DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone));
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            var convertedId = OperatingSystem.IsWindows()
                ? TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId)
                    ? windowsId
                    : null
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId)
                    ? ianaId
                    : null;

            if (convertedId is not null)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(convertedId);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            throw new MembershipSubscriptionConflictException(
                $"Salon timezone '{timeZoneId}' is not available on this server.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new MembershipSubscriptionConflictException(
                $"Salon timezone '{timeZoneId}' is invalid.");
        }
    }

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private static void EnsureVersion(long currentVersion, long requestedVersion)
    {
        if (currentVersion != requestedVersion)
        {
            throw new MembershipSubscriptionConcurrencyException();
        }
    }

    private async Task SaveWithConcurrencyHandlingAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new MembershipSubscriptionConcurrencyException();
        }
    }

    private async Task SaveWithWriteHandlingAsync(
        string duplicateMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new MembershipSubscriptionConcurrencyException();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new MembershipSubscriptionConflictException(duplicateMessage);
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private void AddAudit(
        MembershipPlanScope scope,
        string action,
        long entityId,
        object metadata)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = null,
            UserId = scope.UserId,
            Action = action,
            EntityName = nameof(MembershipSubscription),
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata)
        });
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record PlanSelection(
        MembershipPlan Plan,
        Branch Branch,
        decimal EffectivePrice);

    private sealed record CurrencySettings(
        string CurrencyCode,
        string CurrencySymbol,
        int DecimalDigits);
}
