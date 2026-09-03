using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    private async Task<List<PurchaseOrderLine>> BuildPurchaseOrderLinesAsync(
        InventoryScope scope,
        InventoryBranchRuntime runtime,
        IReadOnlyCollection<PurchaseOrderLineInput> inputs,
        CancellationToken cancellationToken)
    {
        var productIds = inputs.Select(item => item.ProductId).ToArray();
        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                productIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (products.Count != productIds.Length)
        {
            throw new InventoryPurchaseConflictException(
                "Select active products from the current salon.");
        }

        var lines = new List<PurchaseOrderLine>(inputs.Count);
        var order = 0;
        foreach (var input in inputs)
        {
            InventoryRuntimeResolver.EnsureMoneyPrecision(
                input.UnitCost,
                runtime,
                $"lines[{order}].unitCost");
            InventoryRuntimeResolver.EnsureMoneyPrecision(
                input.DiscountAmount,
                runtime,
                $"lines[{order}].discountAmount");
            InventoryRuntimeResolver.EnsureMoneyPrecision(
                input.TaxAmount,
                runtime,
                $"lines[{order}].taxAmount");

            var product = products[input.ProductId];
            var total = InventoryRuntimeResolver.RoundMoney(
                input.OrderedQuantity * input.UnitCost - input.DiscountAmount + input.TaxAmount,
                runtime);
            if (total < 0)
            {
                throw Validation(
                    $"lines[{order}].discountAmount",
                    "Line total cannot be negative.");
            }

            lines.Add(new PurchaseOrderLine
            {
                SalonId = scope.SalonId,
                ProductId = product.Id,
                ProductCodeSnapshot = product.Code,
                ProductNameEnglishSnapshot = product.NameEnglish,
                ProductNameArabicSnapshot = product.NameArabic,
                UnitOfMeasureSnapshot = product.UnitOfMeasure,
                OrderedQuantity = input.OrderedQuantity,
                ReceivedQuantity = 0,
                UnitCostSnapshot = input.UnitCost,
                DiscountAmount = input.DiscountAmount,
                TaxAmount = input.TaxAmount,
                TotalAmount = total,
                DisplayOrder = order,
                Notes = NormalizeOptional(input.Notes),
                CreatedByUserId = scope.UserId
            });
            order++;
        }
        return lines;
    }

    private static PurchaseTotals CalculatePurchaseOrderTotals(
        InventoryBranchRuntime runtime,
        IReadOnlyCollection<PurchaseOrderLine> lines,
        decimal headerDiscount,
        decimal headerTax)
    {
        InventoryRuntimeResolver.EnsureMoneyPrecision(
            headerDiscount,
            runtime,
            "discountAmount");
        InventoryRuntimeResolver.EnsureMoneyPrecision(
            headerTax,
            runtime,
            "taxAmount");
        var subtotal = InventoryRuntimeResolver.RoundMoney(
            lines.Sum(line => line.TotalAmount),
            runtime);
        if (headerDiscount > subtotal)
            throw Validation("discountAmount", "Order discount cannot exceed subtotal.");

        var total = InventoryRuntimeResolver.RoundMoney(
            subtotal - headerDiscount + headerTax,
            runtime);
        return new PurchaseTotals(subtotal, total);
    }

    private async Task<Supplier> GetActiveSupplierAsync(
        long salonId,
        long supplierId,
        CancellationToken token) =>
        await _dbContext.Suppliers.SingleOrDefaultAsync(
            item => item.Id == supplierId &&
                    item.SalonId == salonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null,
            token)
        ?? throw new InventoryPurchaseNotFoundException("Active supplier was not found.");

    private async Task<Supplier> GetSupplierEntityAsync(
        long salonId,
        long id,
        bool tracking,
        CancellationToken token)
    {
        IQueryable<Supplier> query = _dbContext.Suppliers;
        if (!tracking)
            query = query.AsNoTracking();
        return await query.SingleOrDefaultAsync(
            item => item.Id == id &&
                    item.SalonId == salonId &&
                    item.DeletedAtUtc == null,
            token)
            ?? throw new InventoryPurchaseNotFoundException("Supplier was not found.");
    }

    private IQueryable<PurchaseOrder> PurchaseOrderQuery(bool tracking)
    {
        IQueryable<PurchaseOrder> query = _dbContext.PurchaseOrders
            .Include(item => item.Branch)
            .Include(item => item.Supplier)
            .Include(item => item.Lines)
                .ThenInclude(item => item.Product)
            .Include(item => item.StatusHistory);
        return tracking ? query : query.AsNoTracking();
    }

    private async Task<PurchaseOrder> GetPurchaseOrderEntityAsync(
        long salonId,
        long id,
        bool tracking,
        CancellationToken token) =>
        await PurchaseOrderQuery(tracking).SingleOrDefaultAsync(
            item => item.Id == id && item.SalonId == salonId,
            token)
        ?? throw new InventoryPurchaseNotFoundException("Purchase order was not found.");

    private async Task<PurchaseOrderDetailsResult> ReloadPurchaseOrderAsync(
        long salonId,
        long id,
        CancellationToken token) =>
        MapPurchaseOrderDetails(await GetPurchaseOrderEntityAsync(
            salonId,
            id,
            tracking: false,
            token));

    private async Task<PurchaseOrderIdempotency> ResolvePurchaseOrderIdempotencyAsync(
        long salonId,
        CreatePurchaseOrderCommand command,
        CancellationToken token)
    {
        var key = NormalizeOptional(command.IdempotencyKey);
        if (key is null)
            return new PurchaseOrderIdempotency(null, null);

        var scope = $"{PurchaseOrderCreateScope}:{salonId}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(command, JsonOptions))));
        var existing = await _dbContext.IdempotencyRecords.SingleOrDefaultAsync(
            item => item.Scope == scope && item.IdempotencyKey == key,
            token);
        if (existing is not null)
        {
            if (existing.RequestHash != hash)
            {
                throw new InventoryPurchaseConflictException(
                    "The idempotency key was already used with a different purchase-order request.");
            }
            if (string.IsNullOrWhiteSpace(existing.ResponseBodyJson))
            {
                throw new InventoryPurchaseConflictException(
                    "The purchase-order request is still being processed.");
            }

            try
            {
                return new PurchaseOrderIdempotency(
                    null,
                    JsonSerializer.Deserialize<PurchaseOrderDetailsResult>(
                        existing.ResponseBodyJson,
                        JsonOptions)
                    ?? throw new JsonException("Stored response is empty."));
            }
            catch (JsonException exception)
            {
                throw new InventoryPurchaseConflictException(
                    $"Stored purchase-order response is invalid: {exception.Message}");
            }
        }

        return new PurchaseOrderIdempotency(
            new IdempotencyRecord
            {
                Scope = scope,
                IdempotencyKey = key,
                RequestHash = hash,
                ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
            },
            null);
    }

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

    private async Task SaveWithConcurrencyHandlingAsync(CancellationToken token)
    {
        try
        {
            await _dbContext.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InventoryPurchaseConcurrencyException();
        }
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

    private sealed record PurchaseTotals(decimal Subtotal, decimal Total);
    private sealed record PurchaseOrderIdempotency(
        IdempotencyRecord? Record,
        PurchaseOrderDetailsResult? Replayed);

    private enum PurchasePermission
    {
        Manage,
        Approve
    }
}
