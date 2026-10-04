using System.Text.Json;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Persistence.Seeding;

public sealed class MultiBranchSmokeSeeder(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    public Task<MultiBranchSmokeSeedResult> SeedAsync(CancellationToken token = default)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(() => SeedWithTransactionAsync(token));
    }

    private async Task<MultiBranchSmokeSeedResult> SeedWithTransactionAsync(CancellationToken token)
    {
        var owner = await _dbContext.AppUsers
            .Include(item => item.Salon).ThenInclude(item => item.Settings)
            .Where(item => item.UserType == "OWNER" && item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(token)
            ?? throw new InvalidOperationException("An active owner is required before seeding multi-branch smoke data.");

        var branches = await _dbContext.Branches
            .Where(item => item.SalonId == owner.SalonId && item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.Code)
            .ToListAsync(token);
        if (branches.Count == 0)
            throw new InvalidOperationException("An active primary branch is required before seeding multi-branch smoke data.");

        var smokeBranch = branches.FirstOrDefault(item => item.Code == "SMOKE2");
        var created = false;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(token);
        if (smokeBranch is null)
        {
            smokeBranch = new Branch
            {
                SalonId = owner.SalonId,
                Code = "SMOKE2",
                Name = "Multi-branch Smoke Branch",
                CountryCode = owner.Salon.Settings.CountryCode,
                TimeZoneId = owner.Salon.Settings.TimeZoneId,
                CreatedByUserId = owner.Id
            };
            _dbContext.Branches.Add(smokeBranch);
            await _dbContext.SaveChangesAsync(token);
            _dbContext.BranchSettings.Add(new BranchSettings
            {
                BranchId = smokeBranch.Id,
                CreatedByUserId = owner.Id
            });
            _dbContext.AuditLogs.Add(new AuditLog
            {
                SalonId = owner.SalonId,
                BranchId = smokeBranch.Id,
                UserId = owner.Id,
                Action = "MULTI_BRANCH_SMOKE_SEEDED",
                EntityName = nameof(Branch),
                EntityId = smokeBranch.Id.ToString(),
                MetadataJson = JsonSerializer.Serialize(new { smokeBranch.Code, smokeBranch.Name })
            });
            created = true;
        }

        var access = await _dbContext.UserBranchAccess.SingleOrDefaultAsync(
            item => item.UserId == owner.Id && item.BranchId == smokeBranch.Id, token);
        if (access is null)
        {
            _dbContext.UserBranchAccess.Add(new UserBranchAccess
            {
                UserId = owner.Id,
                BranchId = smokeBranch.Id,
                IsDefault = false,
                IsActive = true
            });
        }
        else
        {
            access.IsActive = true;
            access.IsDefault = false;
        }

        await _dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        var primaryBranchId = branches.FirstOrDefault(item => item.Code != "SMOKE2")?.Id ?? branches[0].Id;
        return new MultiBranchSmokeSeedResult(owner.Id, primaryBranchId, smokeBranch.Id, created);
    }
}

public sealed record MultiBranchSmokeSeedResult(
    long OwnerUserId,
    long PrimaryBranchId,
    long SmokeBranchId,
    bool BranchCreated);
