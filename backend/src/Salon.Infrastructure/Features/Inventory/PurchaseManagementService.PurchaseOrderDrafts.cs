using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public async Task<PurchaseOrderDetailsResult> CreatePurchaseOrderAsync(
        CreatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        if (!await HasStoredCreateRequestAsync(command.IdempotencyKey, cancellationToken))
        {
            await EnsureStockTrackedProductsAsync(
                command.Lines.Select(item => item.ProductId),
                cancellationToken);
        }

        return await ExecuteSerializableAsync(async token =>
        {
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsurePurchaseManageable(access, command.BranchId);
            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.BranchId,
                token);
            InventoryRuntimeResolver.EnsureBusinessDate(
                command.LocalOrderDate,
                runtime,
                "localOrderDate");

            var idempotency = await ResolvePurchaseOrderIdempotencyAsync(
                scope.SalonId,
                command,
                token);
            if (idempotency.Replayed is not null)
                return idempotency.Replayed;

            var supplier = await GetActiveSupplierAsync(scope.SalonId, command.SupplierId, token);
            var lines = await BuildPurchaseOrderLinesAsync(scope, runtime, command.Lines, token);
            var totals = CalculatePurchaseOrderTotals(
                runtime,
                lines,
                command.DiscountAmount,
                command.TaxAmount);
            var order = new PurchaseOrder
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                SupplierId = supplier.Id,
                Status = PurchaseOrderStatuses.Draft,
                SupplierCodeSnapshot = supplier.Code,
                SupplierNameEnglishSnapshot = supplier.NameEnglish,
                SupplierNameArabicSnapshot = supplier.NameArabic,
                SupplierMobileSnapshot = supplier.MobileNormalized,
                SupplierTaxRegistrationSnapshot = supplier.TaxRegistrationNumber,
                CurrencyCodeSnapshot = runtime.CurrencyCode,
                CurrencyDecimalDigitsSnapshot = runtime.CurrencyDecimalDigits,
                TimeZoneIdSnapshot = runtime.TimeZoneId,
                LocalOrderDate = command.LocalOrderDate,
                ExpectedDeliveryDate = command.ExpectedDeliveryDate,
                SubtotalAmount = totals.Subtotal,
                DiscountAmount = command.DiscountAmount,
                TaxAmount = command.TaxAmount,
                TotalAmount = totals.Total,
                Notes = NormalizeOptional(command.Notes),
                CreatedByUserId = scope.UserId
            };
            foreach (var line in lines)
            {
                line.PurchaseOrderId = order.Id;
                order.Lines.Add(line);
            }
            order.StatusHistory.Add(
                NewPurchaseHistory(order, null, PurchaseOrderStatuses.Draft, null, scope.UserId));
            _dbContext.PurchaseOrders.Add(order);
            if (idempotency.Record is not null)
                _dbContext.IdempotencyRecords.Add(idempotency.Record);

            // Audit JSON database-generated identity ko automatically fix up nahi karta.
            // Order graph aur idempotency row ko pehle persist karke real order.Id lo;
            // outer serializable transaction ke andar ye abhi bhi ek atomic create hai.
            await SaveWithWriteHandlingAsync(
                "Purchase order relation or idempotency key already exists.",
                token);
            AddAudit(
                scope,
                runtime.BranchId,
                "PURCHASE_ORDER_CREATED",
                nameof(PurchaseOrder),
                order.Id,
                new
                {
                    Supplier = supplier.Code,
                    order.LocalOrderDate,
                    Lines = lines.Count,
                    order.TotalAmount
                });
            await SaveWithWriteHandlingAsync(
                "Purchase order audit relation conflict occurred.",
                token);

            var result = await ReloadPurchaseOrderAsync(scope.SalonId, order.Id, token);
            if (idempotency.Record is not null)
            {
                idempotency.Record.ResponseStatusCode = 201;
                idempotency.Record.ResponseBodyJson = JsonSerializer.Serialize(result, JsonOptions);
                await SaveWithConcurrencyHandlingAsync(token);
            }
            return result;
        }, cancellationToken);
    }

    public async Task<PurchaseOrderDetailsResult> UpdatePurchaseOrderAsync(
        UpdatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        await EnsureStockTrackedProductsAsync(
            command.Lines.Select(item => item.ProductId),
            cancellationToken);

        return await ExecuteSerializableAsync(async token =>
        {
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var order = await GetPurchaseOrderEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            InventoryAccessService.EnsurePurchaseManageable(access, order.BranchId);
            InventoryAccessService.EnsurePurchaseManageable(access, command.BranchId);
            EnsureVersion(order.VersionNumber, command.VersionNumber);
            if (!PurchaseOrderLifecycle.CanEdit(order.Status))
                throw new InventoryPurchaseConflictException("Only draft purchase orders can be edited.");

            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.BranchId,
                token);
            InventoryRuntimeResolver.EnsureBusinessDate(
                command.LocalOrderDate,
                runtime,
                "localOrderDate");
            var supplier = await GetActiveSupplierAsync(scope.SalonId, command.SupplierId, token);
            var lines = await BuildPurchaseOrderLinesAsync(scope, runtime, command.Lines, token);
            var totals = CalculatePurchaseOrderTotals(
                runtime,
                lines,
                command.DiscountAmount,
                command.TaxAmount);

            SetOriginalVersion(order, command.VersionNumber);
            _dbContext.PurchaseOrderLines.RemoveRange(order.Lines);
            order.Lines.Clear();
            foreach (var line in lines)
            {
                line.PurchaseOrderId = order.Id;
                order.Lines.Add(line);
            }
            order.BranchId = runtime.BranchId;
            order.SupplierId = supplier.Id;
            order.SupplierCodeSnapshot = supplier.Code;
            order.SupplierNameEnglishSnapshot = supplier.NameEnglish;
            order.SupplierNameArabicSnapshot = supplier.NameArabic;
            order.SupplierMobileSnapshot = supplier.MobileNormalized;
            order.SupplierTaxRegistrationSnapshot = supplier.TaxRegistrationNumber;
            order.CurrencyCodeSnapshot = runtime.CurrencyCode;
            order.CurrencyDecimalDigitsSnapshot = runtime.CurrencyDecimalDigits;
            order.TimeZoneIdSnapshot = runtime.TimeZoneId;
            order.LocalOrderDate = command.LocalOrderDate;
            order.ExpectedDeliveryDate = command.ExpectedDeliveryDate;
            order.SubtotalAmount = totals.Subtotal;
            order.DiscountAmount = command.DiscountAmount;
            order.TaxAmount = command.TaxAmount;
            order.TotalAmount = totals.Total;
            order.Notes = NormalizeOptional(command.Notes);
            order.UpdatedByUserId = scope.UserId;
            AddAudit(
                scope,
                runtime.BranchId,
                "PURCHASE_ORDER_UPDATED",
                nameof(PurchaseOrder),
                order.Id,
                new
                {
                    Supplier = supplier.Code,
                    order.LocalOrderDate,
                    Lines = lines.Count,
                    order.TotalAmount
                });
            await SaveWithWriteHandlingAsync(
                "Purchase order line relation already exists.",
                token);
            return await ReloadPurchaseOrderAsync(scope.SalonId, order.Id, token);
        }, cancellationToken);
    }
}
