using System.Data;
using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class InventoryManagementService
{
    private async Task<List<InventoryTransferLine>> BuildTransferLinesAsync(
        InventoryScope scope,
        IReadOnlyCollection<InventoryTransferLineInput> inputs,
        CancellationToken token)
    {
        var ids = inputs.Select(item => item.ProductId).ToArray();
        var products = await _dbContext.Products.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId &&
                           ids.Contains(item.Id) &&
                           item.IsActive &&
                           item.TrackStock &&
                           item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, token);
        if (products.Count != ids.Length)
        {
            throw new InventoryPurchaseConflictException(
                "Select active stock-tracked products from the current salon.");
        }

        var order = 0;
        return inputs.Select(input =>
        {
            var product = products[input.ProductId];
            return new InventoryTransferLine
            {
                SalonId = scope.SalonId,
                ProductId = product.Id,
                ProductCodeSnapshot = product.Code,
                ProductNameEnglishSnapshot = product.NameEnglish,
                ProductNameArabicSnapshot = product.NameArabic,
                UnitOfMeasureSnapshot = product.UnitOfMeasure,
                RequestedQuantity = input.Quantity,
                ShippedQuantity = 0,
                ReceivedQuantity = 0,
                UnitCostSnapshot = 0,
                DisplayOrder = order++,
                Notes = NormalizeOptional(input.Notes),
                CreatedByUserId = scope.UserId
            };
        }).ToList();
    }

    private IQueryable<InventoryTransfer> TransferQuery(bool tracking)
    {
        IQueryable<InventoryTransfer> query = _dbContext.InventoryTransfers
            .Include(item => item.SourceBranch)
            .Include(item => item.DestinationBranch)
            .Include(item => item.Lines)
                .ThenInclude(item => item.Product)
            .Include(item => item.StatusHistory);
        return tracking ? query : query.AsNoTracking();
    }

    private async Task<InventoryTransfer> GetTransferEntityAsync(
        long salonId,
        long id,
        bool tracking,
        CancellationToken token) =>
        await TransferQuery(tracking).SingleOrDefaultAsync(
            item => item.Id == id && item.SalonId == salonId,
            token)
        ?? throw new InventoryPurchaseNotFoundException("Inventory transfer was not found.");

    private async Task<InventoryTransferDetailsResult> ReloadTransferAsync(
        long salonId,
        long id,
        CancellationToken token) =>
        MapTransferDetails(await GetTransferEntityAsync(salonId, id, tracking: false, token));

    private async Task<StockTransaction> LoadTransactionAsync(
        long salonId,
        long id,
        CancellationToken token) =>
        await _dbContext.StockTransactions.AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Movements)
                .ThenInclude(item => item.Product)
            .SingleAsync(item => item.Id == id && item.SalonId == salonId, token);

    private async Task<StockMovementPageResult> MapTransactionPageAsync(
        long salonId,
        long transactionId,
        CancellationToken token)
    {
        var loaded = await LoadTransactionAsync(salonId, transactionId, token);
        var items = loaded.Movements
            .Select(item => MapMovement(item, loaded))
            .ToArray();
        return new StockMovementPageResult(
            items,
            1,
            items.Length,
            items.Length,
            items.Length == 0 ? 0 : 1);
    }

    private static bool MatchesCreateTransfer(
        InventoryTransfer existing,
        CreateInventoryTransferCommand command)
    {
        if (existing.SourceBranchId != command.SourceBranchId ||
            existing.DestinationBranchId != command.DestinationBranchId ||
            existing.LocalTransferDate != command.LocalTransferDate ||
            existing.Notes != NormalizeOptional(command.Notes) ||
            existing.Lines.Count != command.Lines.Count)
        {
            return false;
        }

        var existingByProduct = existing.Lines.ToDictionary(item => item.ProductId);
        return command.Lines.All(input =>
            existingByProduct.TryGetValue(input.ProductId, out var line) &&
            line.RequestedQuantity == input.Quantity &&
            line.Notes == NormalizeOptional(input.Notes));
    }

    private void AddAudit(
        InventoryScope scope,
        long branchId,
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

    private async Task SaveWithWriteHandlingAsync(
        string duplicateMessage,
        CancellationToken token)
    {
        try
        {
            await _dbContext.SaveChangesAsync(token);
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

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeCodeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static InventoryPurchaseValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });
}
