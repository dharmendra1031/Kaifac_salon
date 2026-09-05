using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public async Task<GoodsReceiptDetailsResult> CreateGoodsReceiptAsync(
        CreateGoodsReceiptCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        var precheckScope = _accessService.GetScope();
        var replay = await ReplayGoodsReceiptIfPresentAsync(
            precheckScope,
            command,
            cancellationToken);
        if (replay is not null)
            return replay;

        await EnsureReceiptQuantitiesAsync(
            precheckScope.SalonId,
            command.PurchaseOrderId,
            command.Lines,
            cancellationToken);

        return await ExecuteSerializableAsync(async token =>
        {
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var existingKey = NormalizeOptional(command.IdempotencyKey);
            if (existingKey is not null)
            {
                var existing = await _dbContext.GoodsReceipts
                    .AsNoTracking()
                    .Include(item => item.Lines)
                    .SingleOrDefaultAsync(item =>
                        item.SalonId == scope.SalonId &&
                        item.IdempotencyKey == existingKey,
                        token);
                if (existing is not null)
                {
                    if (!MatchesCreateReceipt(existing, command))
                    {
                        throw new InventoryPurchaseConflictException(
                            "The idempotency key was already used with a different goods-receipt request.");
                    }
                    InventoryAccessService.EnsurePurchaseReceivable(access, existing.BranchId);
                    return await ReloadGoodsReceiptAsync(scope.SalonId, existing.Id, token);
                }
            }

            var order = await GetPurchaseOrderEntityAsync(
                scope.SalonId,
                command.PurchaseOrderId,
                tracking: false,
                token);
            InventoryAccessService.EnsurePurchaseReceivable(access, order.BranchId);
            if (!PurchaseOrderLifecycle.CanReceive(order.Status))
            {
                throw new InventoryPurchaseConflictException(
                    "Goods can be received only against an approved or partially received purchase order.");
            }

            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                order.BranchId,
                token);
            InventoryRuntimeResolver.EnsureBusinessDate(
                command.LocalReceiptDate,
                runtime,
                "localReceiptDate");
            var lines = BuildGoodsReceiptLines(scope, runtime, order, command.Lines);
            var receipt = new GoodsReceipt
            {
                SalonId = scope.SalonId,
                BranchId = order.BranchId,
                PurchaseOrderId = order.Id,
                SupplierId = order.SupplierId,
                Status = GoodsReceiptStatuses.Draft,
                SupplierInvoiceNumber = NormalizeOptional(command.SupplierInvoiceNumber),
                SupplierInvoiceDate = command.SupplierInvoiceDate,
                LocalReceiptDate = command.LocalReceiptDate,
                CurrencyCodeSnapshot = runtime.CurrencyCode,
                CurrencyDecimalDigitsSnapshot = runtime.CurrencyDecimalDigits,
                TimeZoneIdSnapshot = runtime.TimeZoneId,
                SubtotalAmount = InventoryRuntimeResolver.RoundMoney(
                    lines.Sum(item => item.AcceptedQuantity * item.UnitCostSnapshot),
                    runtime),
                TaxAmount = InventoryRuntimeResolver.RoundMoney(
                    lines.Sum(item => item.TaxAmount),
                    runtime),
                TotalAmount = InventoryRuntimeResolver.RoundMoney(
                    lines.Sum(item => item.TotalAmount),
                    runtime),
                Notes = NormalizeOptional(command.Notes),
                IdempotencyKey = existingKey,
                CreatedByUserId = scope.UserId
            };
            foreach (var line in lines)
            {
                line.GoodsReceiptId = receipt.Id;
                receipt.Lines.Add(line);
            }
            receipt.StatusHistory.Add(
                NewReceiptHistory(receipt, null, GoodsReceiptStatuses.Draft, null, scope.UserId));
            _dbContext.GoodsReceipts.Add(receipt);

            // Audit metadata relationship fix-up ka part nahi hota. Receipt graph ko
            // pehle persist karke real receipt.Id lo, phir audit ko same transaction me save karo.
            await SaveWithWriteHandlingAsync(
                "Goods receipt supplier invoice, line relation or idempotency key already exists.",
                token);
            AddAudit(
                scope,
                receipt.BranchId,
                "GOODS_RECEIPT_CREATED",
                nameof(GoodsReceipt),
                receipt.Id,
                new
                {
                    receipt.PurchaseOrderId,
                    receipt.SupplierInvoiceNumber,
                    Lines = lines.Count,
                    receipt.TotalAmount
                });
            await SaveWithWriteHandlingAsync(
                "Goods receipt audit relation conflict occurred.",
                token);
            return await ReloadGoodsReceiptAsync(scope.SalonId, receipt.Id, token);
        }, cancellationToken);
    }

    public async Task<GoodsReceiptDetailsResult> UpdateGoodsReceiptAsync(
        UpdateGoodsReceiptCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        var precheckScope = _accessService.GetScope();
        var receiptState = await _dbContext.GoodsReceipts
            .AsNoTracking()
            .Where(item => item.SalonId == precheckScope.SalonId && item.Id == command.Id)
            .Select(item => new { item.PurchaseOrderId, item.Status })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InventoryPurchaseNotFoundException("Goods receipt was not found.");
        if (receiptState.Status != GoodsReceiptStatuses.Draft)
            throw new InventoryPurchaseConflictException("Only draft goods receipts can be edited.");

        await EnsureReceiptQuantitiesAsync(
            precheckScope.SalonId,
            receiptState.PurchaseOrderId,
            command.Lines,
            cancellationToken);

        return await ExecuteSerializableAsync(async token =>
        {
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var receipt = await GetGoodsReceiptEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            InventoryAccessService.EnsurePurchaseReceivable(access, receipt.BranchId);
            EnsureVersion(receipt.VersionNumber, command.VersionNumber);
            if (receipt.Status != GoodsReceiptStatuses.Draft)
                throw new InventoryPurchaseConflictException("Only draft goods receipts can be edited.");

            var order = receipt.PurchaseOrder;
            if (!PurchaseOrderLifecycle.CanReceive(order.Status))
            {
                throw new InventoryPurchaseConflictException(
                    "The purchase order is no longer open for receiving.");
            }
            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                receipt.BranchId,
                token);
            InventoryRuntimeResolver.EnsureBusinessDate(
                command.LocalReceiptDate,
                runtime,
                "localReceiptDate");
            var lines = BuildGoodsReceiptLines(scope, runtime, order, command.Lines);

            SetOriginalVersion(receipt, command.VersionNumber);
            _dbContext.GoodsReceiptLines.RemoveRange(receipt.Lines);
            receipt.Lines.Clear();
            foreach (var line in lines)
            {
                line.GoodsReceiptId = receipt.Id;
                receipt.Lines.Add(line);
            }
            receipt.LocalReceiptDate = command.LocalReceiptDate;
            receipt.SupplierInvoiceNumber = NormalizeOptional(command.SupplierInvoiceNumber);
            receipt.SupplierInvoiceDate = command.SupplierInvoiceDate;
            receipt.SubtotalAmount = InventoryRuntimeResolver.RoundMoney(
                lines.Sum(item => item.AcceptedQuantity * item.UnitCostSnapshot),
                runtime);
            receipt.TaxAmount = InventoryRuntimeResolver.RoundMoney(
                lines.Sum(item => item.TaxAmount),
                runtime);
            receipt.TotalAmount = InventoryRuntimeResolver.RoundMoney(
                lines.Sum(item => item.TotalAmount),
                runtime);
            receipt.Notes = NormalizeOptional(command.Notes);
            receipt.UpdatedByUserId = scope.UserId;
            AddAudit(
                scope,
                receipt.BranchId,
                "GOODS_RECEIPT_UPDATED",
                nameof(GoodsReceipt),
                receipt.Id,
                new
                {
                    receipt.PurchaseOrderId,
                    receipt.SupplierInvoiceNumber,
                    Lines = lines.Count,
                    receipt.TotalAmount
                });
            await SaveWithWriteHandlingAsync(
                "Goods receipt supplier invoice or line relation already exists.",
                token);
            return await ReloadGoodsReceiptAsync(scope.SalonId, receipt.Id, token);
        }, cancellationToken);
    }
}
