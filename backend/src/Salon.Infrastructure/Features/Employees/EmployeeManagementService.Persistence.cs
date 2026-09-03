using System.Data;
using System.Text.Json;
using Salon.Application.Features.Employees;
using Salon.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Employees;

/// <summary>
/// Transaction, concurrency, write-conflict, and audit helpers shared by employee operations.
/// </summary>
public sealed partial class EmployeeManagementService
{
    private async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database
                .BeginTransactionAsync(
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
                    // Preserve the original failure when rollback also fails.
                }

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
            throw new EmployeeManagementConcurrencyException();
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
            throw new EmployeeManagementConcurrencyException();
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
            throw new EmployeeManagementConcurrencyException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new EmployeeManagementConflictException(duplicateMessage);
        }
    }

    private void AddAudit(
        CurrentScope scope,
        long? branchId,
        string action,
        string entityName,
        long entityId,
        object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId ?? scope.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata)
        });

    private static EmployeeManagementValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });
}
