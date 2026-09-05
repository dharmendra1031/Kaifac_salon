using System.Data;
using System.Text.Json;
using Salon.Application.Features.CustomerBenefits;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.CustomerBenefits;

public sealed class MembershipPlanManagementService(
    SalonDbContext dbContext,
    MembershipPlanAccessService accessService)
    : IMembershipPlanManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly MembershipPlanAccessService _accessService = accessService;

    public async Task<MembershipPlanOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new MembershipPlanBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                item.IsActive))
            .ToListAsync(cancellationToken);

        return new MembershipPlanOptionsResult(
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            branches.Select(item => item with
            {
                CanManage = access.ManageableBranchIds.Contains(item.Id)
            }).ToArray())
        {
            CanManagePlanMaster = access.CanManagePlanMaster
        };
    }

    public async Task<MembershipPlanListResult> GetPlansAsync(
        long? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        MembershipPlanValidators.ValidateSearchAndThrow(search);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        ValidateReadableBranch(access, branchId);
        var normalizedSearch = NormalizeOptional(search);

        var query = PlanQuery(asTracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                (includeInactive || item.IsActive));

        if (branchId is long requestedBranchId)
        {
            query = query.Where(item => item.BranchAvailability.Any(branch =>
                branch.BranchId == requestedBranchId &&
                branch.DeletedAtUtc == null &&
                (includeInactive || branch.IsActive)));
        }

        if (normalizedSearch is not null)
        {
            query = query.Where(item =>
                item.Code.Contains(normalizedSearch) ||
                item.NameEnglish.Contains(normalizedSearch) ||
                item.NameArabic.Contains(normalizedSearch) ||
                (item.DescriptionEnglish != null &&
                 item.DescriptionEnglish.Contains(normalizedSearch)) ||
                (item.DescriptionArabic != null &&
                 item.DescriptionArabic.Contains(normalizedSearch)));
        }

        var plans = await query
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);
        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        var items = plans
            .Select(item => MapPlan(item, access.ReadableBranchIds))
            .Where(item => item.Branches.Count > 0)
            .ToArray();

        return new MembershipPlanListResult(
            currency.CurrencyCode,
            currency.CurrencySymbol,
            currency.DecimalDigits,
            items);
    }

    public async Task<MembershipPlanResult> GetPlanAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var plan = await GetPlanEntityAsync(
            scope.SalonId,
            id,
            asTracking: false,
            cancellationToken);
        var result = MapPlan(plan, access.ReadableBranchIds);

        return result.Branches.Count > 0
            ? result
            : throw new MembershipPlanNotFoundException("Membership plan was not found.");
    }

    public async Task<MembershipPlanResult> CreatePlanAsync(
        CreateMembershipPlanCommand command,
        CancellationToken cancellationToken = default)
    {
        MembershipPlanValidators.ValidateAndThrow(command);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        RequirePlanMasterAccess(access);
        ValidateAllCommandBranches(access, command.Branches.Select(item => item.BranchId));

        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        ValidatePricePrecision(command.Price, "price", currency);
        ValidateBranchPricePrecision(command.Branches, currency);

        var code = NormalizeCode(command.Code);
        if (await PlanCodeExistsAsync(scope.SalonId, code, excludedId: null, cancellationToken))
        {
            throw new MembershipPlanConflictException(
                $"A membership plan with code '{code}' already exists.");
        }

        var branches = await LoadBranchesAsync(
            scope.SalonId,
            command.Branches,
            cancellationToken);
        var plan = new MembershipPlan
        {
            SalonId = scope.SalonId,
            Code = code,
            NameEnglish = NormalizeRequired(command.NameEnglish),
            NameArabic = NormalizeRequired(command.NameArabic),
            ArtworkUrl = NormalizeOptional(command.ArtworkUrl),
            DescriptionEnglish = NormalizeOptional(command.DescriptionEnglish),
            DescriptionArabic = NormalizeOptional(command.DescriptionArabic),
            Price = command.Price,
            ValidityDays = command.ValidityDays,
            DiscountPercentage = command.DiscountPercentage,
            DisplayOrder = command.DisplayOrder,
            CreatedByUserId = scope.UserId
        };

        foreach (var branchInput in command.Branches)
        {
            plan.BranchAvailability.Add(new BranchMembershipPlan
            {
                SalonId = scope.SalonId,
                BranchId = branchInput.BranchId,
                Branch = branches[branchInput.BranchId],
                MembershipPlanId = plan.Id,
                OverridePrice = branchInput.OverridePrice,
                IsActive = branchInput.IsActive,
                CreatedByUserId = scope.UserId
            });
        }

        _dbContext.MembershipPlans.Add(plan);
        await SaveCreatedEntityWithAuditAsync(
            $"A membership plan with code '{code}' or duplicate branch relation already exists.",
            () => AddAudit(
                scope,
                "MEMBERSHIP_PLAN_CREATED",
                plan.Id,
                new
                {
                    plan.Code,
                    plan.NameEnglish,
                    plan.Price,
                    plan.ValidityDays,
                    plan.DiscountPercentage,
                    BranchCount = plan.BranchAvailability.Count
                }),
            cancellationToken);
        return MapPlan(plan, access.ReadableBranchIds);
    }

    public async Task<MembershipPlanResult> UpdatePlanAsync(
        UpdateMembershipPlanCommand command,
        CancellationToken cancellationToken = default)
    {
        MembershipPlanValidators.ValidateAndThrow(command);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        RequirePlanMasterAccess(access);
        ValidateAllCommandBranches(access, command.Branches.Select(item => item.BranchId));

        var currency = await GetCurrencySettingsAsync(scope.SalonId, cancellationToken);
        ValidatePricePrecision(command.Price, "price", currency);
        ValidateBranchPricePrecision(command.Branches, currency);

        var plan = await GetPlanEntityAsync(
            scope.SalonId,
            command.Id,
            asTracking: true,
            cancellationToken);
        EnsureVersion(plan.VersionNumber, command.VersionNumber);

        var code = NormalizeCode(command.Code);
        if (await PlanCodeExistsAsync(scope.SalonId, code, plan.Id, cancellationToken))
        {
            throw new MembershipPlanConflictException(
                $"A membership plan with code '{code}' already exists.");
        }

        var branches = await LoadBranchesAsync(
            scope.SalonId,
            command.Branches,
            cancellationToken);

        SetOriginalVersion(plan, command.VersionNumber);
        plan.Code = code;
        plan.NameEnglish = NormalizeRequired(command.NameEnglish);
        plan.NameArabic = NormalizeRequired(command.NameArabic);
        plan.ArtworkUrl = NormalizeOptional(command.ArtworkUrl);
        plan.DescriptionEnglish = NormalizeOptional(command.DescriptionEnglish);
        plan.DescriptionArabic = NormalizeOptional(command.DescriptionArabic);
        plan.Price = command.Price;
        plan.ValidityDays = command.ValidityDays;
        plan.DiscountPercentage = command.DiscountPercentage;
        plan.DisplayOrder = command.DisplayOrder;
        plan.UpdatedByUserId = scope.UserId;
        Touch(plan);

        SynchronizeBranches(plan, command.Branches, branches, scope.UserId);
        AddAudit(
            scope,
            "MEMBERSHIP_PLAN_UPDATED",
            plan.Id,
            new
            {
                plan.Code,
                plan.NameEnglish,
                plan.Price,
                plan.ValidityDays,
                plan.DiscountPercentage,
                BranchCount = command.Branches.Count
            });

        await SaveWithWriteHandlingAsync(
            $"A membership plan with code '{code}' or duplicate branch relation already exists.",
            cancellationToken);
        return MapPlan(plan, access.ReadableBranchIds);
    }

    public async Task<MembershipPlanResult> ChangePlanStatusAsync(
        ChangeMembershipPlanStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        MembershipPlanValidators.ValidateAndThrow(command);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        RequirePlanMasterAccess(access);

        var plan = await GetPlanEntityAsync(
            scope.SalonId,
            command.Id,
            asTracking: true,
            cancellationToken);
        EnsureVersion(plan.VersionNumber, command.VersionNumber);

        if (plan.IsActive == command.IsActive)
        {
            return MapPlan(plan, access.ReadableBranchIds);
        }

        if (command.IsActive)
        {
            ValidatePlanCanActivate(plan);
        }

        SetOriginalVersion(plan, command.VersionNumber);
        var previousStatus = plan.IsActive;
        plan.IsActive = command.IsActive;
        plan.UpdatedByUserId = scope.UserId;

        AddAudit(
            scope,
            "MEMBERSHIP_PLAN_STATUS_CHANGED",
            plan.Id,
            new { PreviousIsActive = previousStatus, plan.IsActive });

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return MapPlan(plan, access.ReadableBranchIds);
    }

    private IQueryable<MembershipPlan> PlanQuery(bool asTracking)
    {
        IQueryable<MembershipPlan> query = _dbContext.MembershipPlans
            .Include(item => item.BranchAvailability)
                .ThenInclude(item => item.Branch);

        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<MembershipPlan> GetPlanEntityAsync(
        long salonId,
        long planId,
        bool asTracking,
        CancellationToken cancellationToken) =>
        await PlanQuery(asTracking).SingleOrDefaultAsync(item =>
            item.Id == planId &&
            item.SalonId == salonId &&
            item.DeletedAtUtc == null,
            cancellationToken)
        ?? throw new MembershipPlanNotFoundException("Membership plan was not found.");

    private async Task<IReadOnlyDictionary<long, Branch>> LoadBranchesAsync(
        long salonId,
        IReadOnlyCollection<MembershipPlanBranchInput> inputs,
        CancellationToken cancellationToken)
    {
        var ids = inputs.Select(item => item.BranchId).Distinct().ToArray();
        var branches = await _dbContext.Branches
            .Where(item =>
                ids.Contains(item.Id) &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);

        if (branches.Count != ids.Length)
        {
            throw new MembershipPlanConflictException(
                "One or more selected branches do not belong to this salon.");
        }

        var byId = branches.ToDictionary(item => item.Id);
        if (inputs.Any(item => item.IsActive && !byId[item.BranchId].IsActive))
        {
            throw new MembershipPlanConflictException(
                "An inactive branch cannot have active membership availability.");
        }

        return byId;
    }

    private Task<bool> PlanCodeExistsAsync(
        long salonId,
        string code,
        long? excludedId,
        CancellationToken cancellationToken) =>
        _dbContext.MembershipPlans.AsNoTracking().AnyAsync(item =>
            item.SalonId == salonId &&
            item.Code == code &&
            item.DeletedAtUtc == null &&
            (!excludedId.HasValue || item.Id != excludedId.Value),
            cancellationToken);

    private void SynchronizeBranches(
        MembershipPlan plan,
        IReadOnlyCollection<MembershipPlanBranchInput> inputs,
        IReadOnlyDictionary<long, Branch> branches,
        long userId)
    {
        var inputByBranchId = inputs.ToDictionary(item => item.BranchId);
        var currentBranches = plan.BranchAvailability
            .Where(item => item.DeletedAtUtc == null)
            .ToDictionary(item => item.BranchId);
        var now = DateTime.UtcNow;

        foreach (var existing in currentBranches.Values)
        {
            if (!inputByBranchId.TryGetValue(existing.BranchId, out var input))
            {
                existing.IsActive = false;
                existing.DeletedAtUtc = now;
                existing.UpdatedByUserId = userId;
                continue;
            }

            existing.Branch = branches[input.BranchId];
            existing.OverridePrice = input.OverridePrice;
            existing.IsActive = input.IsActive;
            existing.UpdatedByUserId = userId;
        }

        foreach (var input in inputs.Where(item => !currentBranches.ContainsKey(item.BranchId)))
        {
            plan.BranchAvailability.Add(new BranchMembershipPlan
            {
                SalonId = plan.SalonId,
                BranchId = input.BranchId,
                Branch = branches[input.BranchId],
                MembershipPlanId = plan.Id,
                OverridePrice = input.OverridePrice,
                IsActive = input.IsActive,
                CreatedByUserId = userId
            });
        }
    }

    private static void ValidatePlanCanActivate(MembershipPlan plan)
    {
        var activeBranches = plan.BranchAvailability
            .Where(item => item.DeletedAtUtc == null && item.IsActive)
            .ToArray();

        if (activeBranches.Length == 0 || activeBranches.All(item => !item.Branch.IsActive))
        {
            throw new MembershipPlanConflictException(
                "Add at least one active branch before activating the membership plan.");
        }
    }

    private static MembershipPlanResult MapPlan(
        MembershipPlan plan,
        IReadOnlySet<long> readableBranchIds)
    {
        var branches = plan.BranchAvailability
            .Where(item =>
                item.DeletedAtUtc == null &&
                readableBranchIds.Contains(item.BranchId))
            .OrderBy(item => item.Branch.Name)
            .Select(item => new MembershipPlanBranchResult(
                item.Id,
                item.BranchId,
                item.Branch.Code,
                item.Branch.Name,
                item.OverridePrice,
                item.IsActive,
                item.Branch.IsActive,
                item.VersionNumber))
            .ToArray();
        var blockReason = GetOperationalBlockReason(plan, branches);

        return new MembershipPlanResult(
            plan.Id,
            plan.Code,
            plan.NameEnglish,
            plan.NameArabic,
            plan.ArtworkUrl,
            plan.DescriptionEnglish,
            plan.DescriptionArabic,
            plan.Price,
            plan.ValidityDays,
            plan.DiscountPercentage,
            plan.DisplayOrder,
            plan.IsActive,
            blockReason is null,
            blockReason,
            plan.VersionNumber,
            branches);
    }

    private static string? GetOperationalBlockReason(
        MembershipPlan plan,
        IReadOnlyCollection<MembershipPlanBranchResult> branches)
    {
        if (!plan.IsActive)
        {
            return "Membership plan is inactive.";
        }

        return branches.Any(item => item.IsActive && item.IsBranchActive)
            ? null
            : "Membership plan is not available in an active branch.";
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
            ?? throw new MembershipPlanConflictException(
                "Salon currency settings are not configured.");

        if (settings.DecimalDigits is < 0 or > 4)
        {
            throw new MembershipPlanConflictException(
                "Salon currency decimal digits must be between 0 and 4.");
        }

        return settings;
    }

    private static void ValidateBranchPricePrecision(
        IReadOnlyCollection<MembershipPlanBranchInput> branches,
        CurrencySettings currency)
    {
        foreach (var branch in branches.Where(item => item.OverridePrice.HasValue))
        {
            ValidatePricePrecision(branch.OverridePrice!.Value, "branches", currency);
        }
    }

    private static void ValidatePricePrecision(
        decimal price,
        string fieldName,
        CurrencySettings currency)
    {
        if (decimal.Round(price, currency.DecimalDigits) == price)
        {
            return;
        }

        throw new MembershipPlanValidationException(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [fieldName] =
                [
                    $"Price can contain a maximum of {currency.DecimalDigits} decimal place" +
                    $"{(currency.DecimalDigits == 1 ? string.Empty : "s")} for {currency.CurrencyCode}."
                ]
            });
    }

    private static void ValidateReadableBranch(
        MembershipPlanAccess access,
        long? branchId)
    {
        if (branchId is long requestedBranchId &&
            !access.ReadableBranchIds.Contains(requestedBranchId))
        {
            throw new MembershipPlanNotFoundException("Branch was not found.");
        }
    }

    private static void ValidateAllCommandBranches(
        MembershipPlanAccess access,
        IEnumerable<long> branchIds)
    {
        if (branchIds.Any(id => !access.ReadableBranchIds.Contains(id)))
        {
            throw new MembershipPlanNotFoundException(
                "One or more membership branches were not found.");
        }
    }

    private static void RequirePlanMasterAccess(MembershipPlanAccess access)
    {
        if (!access.CanManagePlanMaster)
        {
            throw new MembershipPlanConflictException(
                "Salon-level membership view and manage permissions with access to every salon branch are required to manage membership plans.");
        }
    }

    private void Touch(Entity entity) =>
        _dbContext.Entry(entity)
            .Property(item => item.UpdatedAtUtc)
            .IsModified = true;

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private static void EnsureVersion(long currentVersion, long requestedVersion)
    {
        if (currentVersion != requestedVersion)
        {
            throw new MembershipPlanConcurrencyException();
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
            throw new MembershipPlanConcurrencyException();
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
            throw new MembershipPlanConcurrencyException();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new MembershipPlanConflictException(duplicateMessage);
        }
    }

    private async Task SaveCreatedEntityWithAuditAsync(
        string duplicateMessage,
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
                await SaveWithWriteHandlingAsync(duplicateMessage, cancellationToken);
                addAudit();
                await SaveWithWriteHandlingAsync(duplicateMessage, cancellationToken);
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
            BranchId = scope.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = nameof(MembershipPlan),
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata)
        });
    }

    private static string NormalizeCode(string value) =>
        value.Trim().ToUpperInvariant();

    private static string NormalizeRequired(string value) => value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record CurrencySettings(
        string CurrencyCode,
        string CurrencySymbol,
        int DecimalDigits);
}
