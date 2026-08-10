using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Salon.Infrastructure.Security;

public sealed class AuthVersionSaveChangesInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        IncrementAuthVersionForPasswordChanges(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        IncrementAuthVersionForPasswordChanges(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void IncrementAuthVersionForPasswordChanges(DbContext? dbContext)
    {
        if (dbContext is null)
        {
            return;
        }

        dbContext.ChangeTracker.DetectChanges();

        foreach (var entry in dbContext.ChangeTracker.Entries<AppUser>())
        {
            if (entry.State != EntityState.Modified ||
                !entry.Property(user => user.PasswordHash).IsModified)
            {
                continue;
            }

            var authVersion = entry.Property(user => user.AuthVersion);
            if (authVersion.IsModified)
            {
                continue;
            }

            entry.Entity.AuthVersion = checked(entry.Entity.AuthVersion + 1);
            authVersion.IsModified = true;
        }
    }
}
