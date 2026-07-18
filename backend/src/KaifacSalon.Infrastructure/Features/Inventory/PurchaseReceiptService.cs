using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public async Task<GoodsReceiptPageResult> GetGoodsReceiptsAsync(
        GoodsReceiptListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue) InventoryAccessService.EnsurePurchaseReadable(access, query.BranchId.Value);
        var status = NormalizeCodeOptional(query.Status);
        var search = NormalizeOptional(query.Search);
        var receipts = _dbContext.GoodsReceipts
            .AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Supplier)
            .Include(item => item.PurchaseOrder)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.PurchaseReadableBranchIds.Contains(item.BranchId) &&
                item.LocalReceiptDate >= query.From && item.LocalReceiptDate <= query.To);
        if (query.BranchId.HasValue) receipts = receipts.Where(item => item.BranchId == query.BranchId.Value);
        if (query.PurchaseOrderId.HasValue) receipts = receipts.Where(item => item.PurchaseOrderId == query.PurchaseOrderId.Value);
        if (query.SupplierId.HasValue) receipts = receipts.Where(item => item.SupplierId == query.SupplierId.Value);
        if (status is not null) receipts = receipts.Where(item => item.Status == status);
        if (search is not null)
            receipts = receipts.Where(item =>
                (item.ReceiptNumber != null && item.ReceiptNumber.Contains(search)) ||
                (item.PurchaseOrder.PurchaseOrderNumber != null && item.PurchaseOrder.PurchaseOrderNumber.Contains(search)) ||
                (item.SupplierInvoiceNumber != null && item.SupplierInvoiceNumber.Contains(search)) ||
                item.PurchaseOrder.SupplierNameEnglishSnapshot.Contains(search));
        var totalCount = await receipts.CountAsync(cancellationToken);
        var entities = await receipts
            .OrderByDescending(item => item.LocalReceiptDate)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new GoodsReceiptPageResult(
            entities.Select(MapGoodsReceiptSummary).ToArray(),
            query.Page, query.PageSize, totalCount, Pages(totalCount, query.PageSize));
    }

    public async Task<GoodsReceiptDetailsResult> GetGoodsReceiptAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var receipt = await GetGoodsReceiptEntityAsync(scope.SalonId, id, false, cancellationToken);
        InventoryAccessService.EnsurePurchaseReadable(access, receipt.BranchId);
        return MapGoodsReceiptDetails(receipt);
    }

    public Task<GoodsReceiptDetailsResult> CreateGoodsReceiptAsync(
        CreateGoodsReceiptCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var existingKey = NormalizeOptional(command.IdempotencyKey);
            if (existingKey is not null)
            {
                var existing = await _dbContext.GoodsReceipts.AsNoTracking()
                    .SingleOrDefaultAsync(item => item.SalonId == scope.SalonId && item.IdempotencyKey == existingKey, token);
                if (existing is not null)
                {
                    if (existing.PurchaseOrderId != command.PurchaseOrderId)
                        throw new InventoryPurchaseConflictException("The idempotency key was already used for a different goods receipt.");
                    InventoryAccessService.EnsurePurchaseReceivable(access, existing.BranchId);
                    return await ReloadGoodsReceiptAsync(scope.SalonId, existing.Id, token);
                }
            }

            var order = await GetPurchaseOrderEntityAsync(scope.SalonId, command.PurchaseOrderId, false, token);
            InventoryAccessService.EnsurePurchaseReceivable(access, order.BranchId);
            if (!PurchaseOrderLifecycle.CanReceive(order.Status))
                throw new InventoryPurchaseConflictException("Goods can be received only against an approved or partially received purchase order.");
            var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, order.BranchId, token);
            InventoryRuntimeResolver.EnsureBusinessDate(command.LocalReceiptDate, runtime, "localReceiptDate");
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
                SubtotalAmount = InventoryRuntimeResolver.RoundMoney(lines.Sum(item => item.AcceptedQuantity * item.UnitCostSnapshot), runtime),
                TaxAmount = InventoryRuntimeResolver.RoundMoney(lines.Sum(item => item.TaxAmount), runtime),
                TotalAmount = InventoryRuntimeResolver.RoundMoney(lines.Sum(item => item.TotalAmount), runtime),
                Notes = NormalizeOptional(command.Notes),
                IdempotencyKey = existingKey,
                CreatedByUserId = scope.UserId
            };
            foreach (var line in lines) { line.GoodsReceiptId = receipt.Id; receipt.Lines.Add(line); }
            receipt.StatusHistory.Add(NewReceiptHistory(receipt, null, GoodsReceiptStatuses.Draft, null, scope.UserId));
            _dbContext.GoodsReceipts.Add(receipt);
            AddAudit(scope, receipt.BranchId, "GOODS_RECEIPT_CREATED", nameof(GoodsReceipt), receipt.Id,
                new { receipt.PurchaseOrderId, receipt.SupplierInvoiceNumber, Lines = lines.Count, receipt.TotalAmount });
            await SaveWithWriteHandlingAsync("Goods receipt supplier invoice, line relation or idempotency key already exists.", token);
            return await ReloadGoodsReceiptAsync(scope.SalonId, receipt.Id, token);
        }, cancellationToken);

    public Task<GoodsReceiptDetailsResult> UpdateGoodsReceiptAsync(
        UpdateGoodsReceiptCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var receipt = await GetGoodsReceiptEntityAsync(scope.SalonId, command.Id, true, token);
            InventoryAccessService.EnsurePurchaseReceivable(access, receipt.BranchId);
            EnsureVersion(receipt.VersionNumber, command.VersionNumber);
            if (receipt.Status != GoodsReceiptStatuses.Draft)
                throw new InventoryPurchaseConflictException("Only draft goods receipts can be edited.");
            var order = receipt.PurchaseOrder;
            if (!PurchaseOrderLifecycle.CanReceive(order.Status))
                throw new InventoryPurchaseConflictException("The purchase order is no longer open for receiving.");
            var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, receipt.BranchId, token);
            InventoryRuntimeResolver.EnsureBusinessDate(command.LocalReceiptDate, runtime, "localReceiptDate");
            var lines = BuildGoodsReceiptLines(scope, runtime, order, command.Lines);
            SetOriginalVersion(receipt, command.VersionNumber);
            _dbContext.GoodsReceiptLines.RemoveRange(receipt.Lines);
            receipt.Lines.Clear();
            foreach (var line in lines) { line.GoodsReceiptId = receipt.Id; receipt.Lines.Add(line); }
            receipt.LocalReceiptDate = command.LocalReceiptDate;
            receipt.SupplierInvoiceNumber = NormalizeOptional(command.SupplierInvoiceNumber);
            receipt.SupplierInvoiceDate = command.SupplierInvoiceDate;
            receipt.SubtotalAmount = InventoryRuntimeResolver.RoundMoney(lines.Sum(item => item.AcceptedQuantity * item.UnitCostSnapshot), runtime);
            receipt.TaxAmount = InventoryRuntimeResolver.RoundMoney(lines.Sum(item => item.TaxAmount), runtime);
            receipt.TotalAmount = InventoryRuntimeResolver.RoundMoney(lines.Sum(item => item.TotalAmount), runtime);
            receipt.Notes = NormalizeOptional(command.Notes);
            receipt.UpdatedByUserId = scope.UserId;
            AddAudit(scope, receipt.BranchId, "GOODS_RECEIPT_UPDATED", nameof(GoodsReceipt), receipt.Id,
                new { receipt.PurchaseOrderId, receipt.SupplierInvoiceNumber, Lines = lines.Count, receipt.TotalAmount });
            await SaveWithWriteHandlingAsync("Goods receipt supplier invoice or line relation already exists.", token);
            return await ReloadGoodsReceiptAsync(scope.SalonId, receipt.Id, token);
        }, cancellationToken);

    public Task<GoodsReceiptDetailsResult> PostGoodsReceiptAsync(
        PostGoodsReceiptCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var receipt = await GetGoodsReceiptEntityAsync(scope.SalonId, command.Id, true, token);
            InventoryAccessService.EnsurePurchaseReceivable(access, receipt.BranchId);
            if (receipt.Status == GoodsReceiptStatuses.Posted) return MapGoodsReceiptDetails(receipt);
            if (receipt.Status != GoodsReceiptStatuses.Draft)
                throw new InventoryPurchaseConflictException("Only a draft goods receipt can be posted.");
            EnsureVersion(receipt.VersionNumber, command.VersionNumber);
            var order = receipt.PurchaseOrder;
            if (!PurchaseOrderLifecycle.CanReceive(order.Status))
                throw new InventoryPurchaseConflictException("The purchase order is no longer open for receiving.");
            var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, receipt.BranchId, token);
            var acceptedLines = receipt.Lines.Where(item => item.AcceptedQuantity > 0).ToArray();
            if (acceptedLines.Length == 0)
                throw new InventoryPurchaseConflictException("At least one accepted quantity is required before posting a goods receipt.");

            foreach (var line in receipt.Lines)
            {
                var orderLine = order.Lines.Single(item => item.Id == line.PurchaseOrderLineId);
                var remaining = orderLine.OrderedQuantity - orderLine.ReceivedQuantity;
                if (line.AcceptedQuantity > remaining)
                    throw new InventoryPurchaseConflictException(
                        $"Receipt quantity for product '{orderLine.ProductCodeSnapshot}' exceeds the remaining ordered quantity.");
            }

            var stockKey = NormalizeOptional(command.IdempotencyKey) ?? $"goods-receipt-post:{receipt.Id:N}";
            var transaction = await _stockLedger.PostAsync(
                scope, runtime, StockTransactionTypes.PurchaseReceipt,
                receipt.LocalReceiptDate, StockReferenceTypes.GoodsReceipt,
                receipt.Id, receipt.ReceiptNumber, "Goods receipt posting", stockKey, null,
                acceptedLines.Select(item => new StockPostingLine(
                    item.ProductId, item.AcceptedQuantity, item.UnitCostSnapshot, item.Id)).ToArray(), token);

            var previousOrderStatus = order.Status;
            foreach (var line in receipt.Lines)
            {
                var orderLine = order.Lines.Single(item => item.Id == line.PurchaseOrderLineId);
                orderLine.ReceivedQuantity += line.AcceptedQuantity;
                orderLine.UpdatedByUserId = scope.UserId;
            }
            order.Status = ResolvePurchaseReceiptStatus(order);
            order.UpdatedByUserId = scope.UserId;
            if (order.Status != previousOrderStatus)
                _dbContext.PurchaseOrderStatusHistory.Add(
                    NewPurchaseHistory(order, previousOrderStatus, order.Status, null, scope.UserId));

            var previous = receipt.Status;
            var now = DateTime.UtcNow;
            receipt.ReceiptNumber ??= await _stockLedger.AllocateNumberAsync(scope, runtime, "GOODS_RECEIPT", "GRN", token);
            transaction.SourceReferenceNumber = receipt.ReceiptNumber;
            receipt.Status = GoodsReceiptStatuses.Posted;
            receipt.PostedAtUtc = now;
            receipt.PostedStockTransactionId = transaction.Id;
            receipt.UpdatedByUserId = scope.UserId;
            _dbContext.GoodsReceiptStatusHistory.Add(
                NewReceiptHistory(receipt, previous, receipt.Status, null, scope.UserId));
            AddAudit(scope, receipt.BranchId, "GOODS_RECEIPT_POSTED", nameof(GoodsReceipt), receipt.Id,
                new { receipt.ReceiptNumber, receipt.PurchaseOrderId, StockTransactionId = transaction.Id, receipt.TotalAmount });
            AddOutbox("GoodsReceiptPosted", new
            {
                GoodsReceiptId = receipt.Id, receipt.ReceiptNumber, receipt.PurchaseOrderId,
                receipt.SalonId, receipt.BranchId, receipt.SupplierId, StockTransactionId = transaction.Id
            });
            await SaveWithWriteHandlingAsync("Goods receipt number, stock transaction or received quantity conflict occurred.", token);
            return await ReloadGoodsReceiptAsync(scope.SalonId, receipt.Id, token);
        }, cancellationToken);

    public Task<GoodsReceiptDetailsResult> VoidGoodsReceiptAsync(
        VoidGoodsReceiptCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var receipt = await GetGoodsReceiptEntityAsync(scope.SalonId, command.Id, true, token);
            InventoryAccessService.EnsurePurchaseReceivable(access, receipt.BranchId);
            if (receipt.Status == GoodsReceiptStatuses.Voided) return MapGoodsReceiptDetails(receipt);
            if (receipt.Status != GoodsReceiptStatuses.Posted || receipt.PostedStockTransactionId is null)
                throw new InventoryPurchaseConflictException("Only a posted goods receipt can be voided.");
            EnsureVersion(receipt.VersionNumber, command.VersionNumber);
            var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, receipt.BranchId, token);
            var original = await _dbContext.StockTransactions
                .Include(item => item.Movements)
                .SingleOrDefaultAsync(item =>
                    item.Id == receipt.PostedStockTransactionId.Value && item.SalonId == scope.SalonId, token)
                ?? throw new InventoryPurchaseConflictException("Posted stock transaction was not found.");
            var reversalKey = NormalizeOptional(command.IdempotencyKey) ?? $"goods-receipt-void:{receipt.Id:N}";
            var reversal = await _stockLedger.ReverseAsync(
                scope, runtime, original, StockTransactionTypes.PurchaseReceiptReversal,
                command.Reason.Trim(), reversalKey, token);

            var order = receipt.PurchaseOrder;
            var previousOrderStatus = order.Status;
            foreach (var line in receipt.Lines)
            {
                var orderLine = order.Lines.Single(item => item.Id == line.PurchaseOrderLineId);
                orderLine.ReceivedQuantity -= line.AcceptedQuantity;
                if (orderLine.ReceivedQuantity < 0)
                    throw new InventoryPurchaseConflictException("Purchase-order received quantity would become negative.");
                orderLine.UpdatedByUserId = scope.UserId;
            }
            order.Status = ResolvePurchaseReceiptStatus(order);
            order.UpdatedByUserId = scope.UserId;
            if (order.Status != previousOrderStatus)
                _dbContext.PurchaseOrderStatusHistory.Add(
                    NewPurchaseHistory(order, previousOrderStatus, order.Status,
                        "Goods receipt voided", scope.UserId));

            var previous = receipt.Status;
            receipt.Status = GoodsReceiptStatuses.Voided;
            receipt.VoidedAtUtc = DateTime.UtcNow;
            receipt.VoidReason = command.Reason.Trim();
            receipt.ReversalStockTransactionId = reversal.Id;
            receipt.UpdatedByUserId = scope.UserId;
            _dbContext.GoodsReceiptStatusHistory.Add(
                NewReceiptHistory(receipt, previous, receipt.Status, receipt.VoidReason, scope.UserId));
            AddAudit(scope, receipt.BranchId, "GOODS_RECEIPT_VOIDED", nameof(GoodsReceipt), receipt.Id,
                new { receipt.ReceiptNumber, OriginalStockTransactionId = original.Id, ReversalStockTransactionId = reversal.Id, receipt.VoidReason });
            AddOutbox("GoodsReceiptVoided", new
            {
                GoodsReceiptId = receipt.Id, receipt.ReceiptNumber, receipt.PurchaseOrderId,
                receipt.SalonId, receipt.BranchId, ReversalStockTransactionId = reversal.Id
            });
            await SaveWithWriteHandlingAsync("Goods receipt reversal conflict occurred.", token);
            return await ReloadGoodsReceiptAsync(scope.SalonId, receipt.Id, token);
        }, cancellationToken);

    private static List<GoodsReceiptLine> BuildGoodsReceiptLines(
        InventoryScope scope,
        InventoryBranchRuntime runtime,
        PurchaseOrder order,
        IReadOnlyCollection<GoodsReceiptLineInput> inputs)
    {
        var orderLines = order.Lines.ToDictionary(item => item.Id);
        var result = new List<GoodsReceiptLine>(inputs.Count);
        var displayOrder = 0;
        foreach (var input in inputs)
        {
            if (!orderLines.TryGetValue(input.PurchaseOrderLineId, out var orderLine))
                throw Validation($"lines[{displayOrder}].purchaseOrderLineId", "Purchase-order line was not found.");
            var remaining = orderLine.OrderedQuantity - orderLine.ReceivedQuantity;
            if (input.AcceptedQuantity > remaining)
                throw Validation($"lines[{displayOrder}].acceptedQuantity", "Accepted quantity exceeds the remaining ordered quantity.");
            InventoryRuntimeResolver.EnsureMoneyPrecision(input.UnitCost, runtime, $"lines[{displayOrder}].unitCost");
            InventoryRuntimeResolver.EnsureMoneyPrecision(input.TaxAmount, runtime, $"lines[{displayOrder}].taxAmount");
            var total = InventoryRuntimeResolver.RoundMoney(input.AcceptedQuantity * input.UnitCost + input.TaxAmount, runtime);
            result.Add(new GoodsReceiptLine
            {
                SalonId = scope.SalonId,
                PurchaseOrderId = order.Id,
                PurchaseOrderLineId = orderLine.Id,
                ProductId = orderLine.ProductId,
                ProductCodeSnapshot = orderLine.ProductCodeSnapshot,
                ProductNameEnglishSnapshot = orderLine.ProductNameEnglishSnapshot,
                ProductNameArabicSnapshot = orderLine.ProductNameArabicSnapshot,
                UnitOfMeasureSnapshot = orderLine.UnitOfMeasureSnapshot,
                AcceptedQuantity = input.AcceptedQuantity,
                RejectedQuantity = input.RejectedQuantity,
                UnitCostSnapshot = input.UnitCost,
                TaxAmount = input.TaxAmount,
                TotalAmount = total,
                DisplayOrder = displayOrder,
                RejectionReason = NormalizeOptional(input.RejectionReason),
                Notes = NormalizeOptional(input.Notes),
                CreatedByUserId = scope.UserId
            });
            displayOrder++;
        }
        return result;
    }

    private IQueryable<GoodsReceipt> GoodsReceiptQuery(bool tracking)
    {
        IQueryable<GoodsReceipt> query = _dbContext.GoodsReceipts
            .Include(item => item.Branch)
            .Include(item => item.Supplier)
            .Include(item => item.PurchaseOrder)
                .ThenInclude(item => item.Branch)
            .Include(item => item.PurchaseOrder)
                .ThenInclude(item => item.Supplier)
            .Include(item => item.PurchaseOrder)
                .ThenInclude(item => item.Lines)
            .Include(item => item.Lines)
                .ThenInclude(item => item.Product)
            .Include(item => item.StatusHistory);
        return tracking ? query : query.AsNoTracking();
    }

    private async Task<GoodsReceipt> GetGoodsReceiptEntityAsync(Guid salonId, Guid id, bool tracking, CancellationToken token) =>
        await GoodsReceiptQuery(tracking).SingleOrDefaultAsync(item => item.Id == id && item.SalonId == salonId, token)
        ?? throw new InventoryPurchaseNotFoundException("Goods receipt was not found.");

    private async Task<GoodsReceiptDetailsResult> ReloadGoodsReceiptAsync(Guid salonId, Guid id, CancellationToken token) =>
        MapGoodsReceiptDetails(await GetGoodsReceiptEntityAsync(salonId, id, false, token));

    private static string ResolvePurchaseReceiptStatus(PurchaseOrder order)
    {
        if (order.Lines.All(item => item.ReceivedQuantity >= item.OrderedQuantity)) return PurchaseOrderStatuses.Received;
        if (order.Lines.Any(item => item.ReceivedQuantity > 0)) return PurchaseOrderStatuses.PartiallyReceived;
        return PurchaseOrderStatuses.Approved;
    }

    private static GoodsReceiptSummaryResult MapGoodsReceiptSummary(GoodsReceipt item) => new(
        item.Id, item.ReceiptNumber, item.BranchId, item.Branch.Code, item.Branch.Name,
        item.PurchaseOrderId, item.PurchaseOrder.PurchaseOrderNumber, item.SupplierId,
        item.PurchaseOrder.SupplierNameEnglishSnapshot, item.Status, item.LocalReceiptDate,
        item.CurrencyCodeSnapshot, item.TotalAmount, item.VersionNumber);

    private static GoodsReceiptDetailsResult MapGoodsReceiptDetails(GoodsReceipt item) => new(
        item.Id, item.ReceiptNumber, item.BranchId, item.Branch.Code, item.Branch.Name,
        item.PurchaseOrderId, item.PurchaseOrder.PurchaseOrderNumber, item.SupplierId,
        item.PurchaseOrder.SupplierNameEnglishSnapshot, item.Status, item.LocalReceiptDate,
        item.SupplierInvoiceNumber, item.SupplierInvoiceDate, item.CurrencyCodeSnapshot,
        item.CurrencyDecimalDigitsSnapshot, item.TimeZoneIdSnapshot,
        item.SubtotalAmount, item.TaxAmount, item.TotalAmount, item.Notes, item.VoidReason,
        item.PostedAtUtc, item.VoidedAtUtc, item.PostedStockTransactionId,
        item.ReversalStockTransactionId,
        item.Lines.OrderBy(line => line.DisplayOrder).Select(line => new GoodsReceiptLineResult(
            line.Id, line.PurchaseOrderLineId, line.ProductId, line.ProductCodeSnapshot,
            line.ProductNameEnglishSnapshot, line.ProductNameArabicSnapshot,
            line.UnitOfMeasureSnapshot, line.AcceptedQuantity, line.RejectedQuantity,
            line.UnitCostSnapshot, line.TaxAmount, line.TotalAmount, line.DisplayOrder,
            line.RejectionReason, line.Notes, line.VersionNumber)).ToArray(),
        item.VersionNumber);

    private static GoodsReceiptStatusHistory NewReceiptHistory(
        GoodsReceipt receipt, string? from, string to, string? reason, Guid userId) => new()
    {
        SalonId = receipt.SalonId,
        GoodsReceiptId = receipt.Id,
        FromStatus = from,
        ToStatus = to,
        Reason = reason,
        ChangedAtUtc = DateTime.UtcNow,
        ChangedByUserId = userId,
        BranchIdSnapshot = receipt.BranchId
    };
}
