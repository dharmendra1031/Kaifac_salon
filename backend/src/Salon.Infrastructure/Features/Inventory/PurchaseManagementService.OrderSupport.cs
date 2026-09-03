using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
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
        CancellationToken cancellationToken) =>
        await _dbContext.Suppliers.SingleOrDefaultAsync(
            item => item.Id == supplierId &&
                    item.SalonId == salonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null,
            cancellationToken)
        ?? throw new InventoryPurchaseNotFoundException("Active supplier was not found.");

    private async Task<Supplier> GetSupplierEntityAsync(
        long salonId,
        long id,
        bool tracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Supplier> query = _dbContext.Suppliers;
        if (!tracking)
            query = query.AsNoTracking();
        return await query.SingleOrDefaultAsync(
            item => item.Id == id &&
                    item.SalonId == salonId &&
                    item.DeletedAtUtc == null,
            cancellationToken)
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
        CancellationToken cancellationToken) =>
        await PurchaseOrderQuery(tracking).SingleOrDefaultAsync(
            item => item.Id == id && item.SalonId == salonId,
            cancellationToken)
        ?? throw new InventoryPurchaseNotFoundException("Purchase order was not found.");

    private async Task<PurchaseOrderDetailsResult> ReloadPurchaseOrderAsync(
        long salonId,
        long id,
        CancellationToken cancellationToken) =>
        MapPurchaseOrderDetails(await GetPurchaseOrderEntityAsync(
            salonId,
            id,
            tracking: false,
            cancellationToken));

    private async Task<PurchaseOrderIdempotency> ResolvePurchaseOrderIdempotencyAsync(
        long salonId,
        CreatePurchaseOrderCommand command,
        CancellationToken cancellationToken)
    {
        var key = NormalizeOptional(command.IdempotencyKey);
        if (key is null)
            return new PurchaseOrderIdempotency(null, null);

        var scope = $"{PurchaseOrderCreateScope}:{salonId}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(command, JsonOptions))));
        var existing = await _dbContext.IdempotencyRecords.SingleOrDefaultAsync(
            item => item.Scope == scope && item.IdempotencyKey == key,
            cancellationToken);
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

    private sealed record PurchaseTotals(decimal Subtotal, decimal Total);

    private sealed record PurchaseOrderIdempotency(
        IdempotencyRecord? Record,
        PurchaseOrderDetailsResult? Replayed);
}
