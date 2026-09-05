using System.Data;
using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    private void AddAudit(
        InventoryScope scope,
        long? branchId,
        string action,
        string entity,
        long entityId,
        object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = entity,
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata, JsonOptions)
        });

    private void AddOutbox(string type, object payload) =>
        _dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = type,
            PayloadJson = JsonSerializer.Serialize(payload, JsonOptions),
            OccurredAtUtc = DateTime.UtcNow,
            AvailableAtUtc = DateTime.UtcNow
        });

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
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
                var result = await operation(cancellationToken);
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
                    // Preserve the original failure.
                }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private async Task SaveWithConcurrencyHandlingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InventoryPurchaseConcurrencyException();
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
            throw new InventoryPurchaseConcurrencyException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new InventoryPurchaseConflictException(duplicateMessage);
        }
    }

    private void SetOriginalVersion(Entity entity, long version) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = version;

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested)
            throw new InventoryPurchaseConcurrencyException();
    }

    private static int Pages(int total, int size) =>
        total == 0 ? 0 : (int)Math.Ceiling(total / (double)size);

    private static string NormalizeCode(string value) =>
        value.Trim().ToUpperInvariant();

    private static string? NormalizeCodeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeEmail(string? value) =>
        NormalizeOptional(value)?.ToLowerInvariant();

    private static InventoryPurchaseValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    private enum PurchasePermission
    {
        Manage,
        Approve
    }
}
