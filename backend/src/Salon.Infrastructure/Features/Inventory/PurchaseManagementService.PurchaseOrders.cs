using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public async Task<PurchaseOrderPageResult> GetPurchaseOrdersAsync(
        PurchaseOrderListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue)
            InventoryAccessService.EnsurePurchaseReadable(access, query.BranchId.Value);

        var status = NormalizeCodeOptional(query.Status);
        var search = NormalizeOptional(query.Search);
        var orders = PurchaseOrderQuery(tracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.PurchaseReadableBranchIds.Contains(item.BranchId) &&
                item.LocalOrderDate >= query.From &&
                item.LocalOrderDate <= query.To);
        if (query.BranchId.HasValue)
            orders = orders.Where(item => item.BranchId == query.BranchId.Value);
        if (query.SupplierId.HasValue)
            orders = orders.Where(item => item.SupplierId == query.SupplierId.Value);
        if (status is not null)
            orders = orders.Where(item => item.Status == status);
        if (search is not null)
        {
            orders = orders.Where(item =>
                (item.PurchaseOrderNumber != null && item.PurchaseOrderNumber.Contains(search)) ||
                item.SupplierCodeSnapshot.Contains(search) ||
                item.SupplierNameEnglishSnapshot.Contains(search) ||
                item.SupplierNameArabicSnapshot.Contains(search));
        }

        var totalCount = await orders.CountAsync(cancellationToken);
        var entities = await orders
            .OrderByDescending(item => item.LocalOrderDate)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new PurchaseOrderPageResult(
            entities.Select(MapPurchaseOrderSummary).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            Pages(totalCount, query.PageSize));
    }

    public async Task<PurchaseOrderDetailsResult> GetPurchaseOrderAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var order = await GetPurchaseOrderEntityAsync(
            scope.SalonId,
            id,
            tracking: false,
            cancellationToken);
        InventoryAccessService.EnsurePurchaseReadable(access, order.BranchId);
        return MapPurchaseOrderDetails(order);
    }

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
                "Purchase order relation or idempotency key already exists.",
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
            await SaveWithWriteHandlingAsync("Purchase order line relation already exists.", token);
            return await ReloadPurchaseOrderAsync(scope.SalonId, order.Id, token);
        }, cancellationToken);
    }

    public Task<PurchaseOrderDetailsResult> SubmitPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Submitted,
            PurchasePermission.Manage,
            requireReason: false,
            cancellationToken);

    public Task<PurchaseOrderDetailsResult> ApprovePurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Approved,
            PurchasePermission.Approve,
            requireReason: false,
            cancellationToken);

    public Task<PurchaseOrderDetailsResult> RejectPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Rejected,
            PurchasePermission.Approve,
            requireReason: true,
            cancellationToken);

    public async Task<PurchaseOrderDetailsResult> CancelPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default)
    {
        await EnsurePurchaseOrderCanBeCancelledAsync(command.Id, cancellationToken);
        return await ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Cancelled,
            PurchasePermission.Manage,
            requireReason: true,
            cancellationToken);
    }

    public Task<PurchaseOrderDetailsResult> ClosePurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Closed,
            PurchasePermission.Manage,
            requireReason: false,
            cancellationToken);

    private Task<PurchaseOrderDetailsResult> ChangePurchaseOrderStatusAsync(
        PurchaseOrderLifecycleCommand command,
        string targetStatus,
        PurchasePermission permission,
        bool requireReason,
        CancellationToken cancellationToken) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var order = await GetPurchaseOrderEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            if (permission == PurchasePermission.Approve)
                InventoryAccessService.EnsurePurchaseApprovable(access, order.BranchId);
            else
                InventoryAccessService.EnsurePurchaseManageable(access, order.BranchId);

            EnsureVersion(order.VersionNumber, command.VersionNumber);
            if (!PurchaseOrderLifecycle.CanTransition(order.Status, targetStatus))
            {
                throw new InventoryPurchaseConflictException(
                    $"Purchase order cannot transition from {order.Status} to {targetStatus}.");
            }

            var reason = NormalizeOptional(command.Reason);
            if (requireReason && reason is null)
                throw Validation("reason", "A reason is required for this lifecycle action.");
            if (targetStatus == PurchaseOrderStatuses.Closed &&
                order.Lines.Any(line => line.ReceivedQuantity < line.OrderedQuantity))
            {
                throw new InventoryPurchaseConflictException(
                    "Purchase order cannot be closed until all lines are fully received.");
            }

            var previous = order.Status;
            var now = DateTime.UtcNow;
            SetOriginalVersion(order, command.VersionNumber);
            order.Status = targetStatus;
            order.UpdatedByUserId = scope.UserId;
            switch (targetStatus)
            {
                case PurchaseOrderStatuses.Submitted:
                    var runtime = await _runtimeResolver.ResolveBranchAsync(
                        scope.SalonId,
                        order.BranchId,
                        token);
                    order.PurchaseOrderNumber ??= await _stockLedger.AllocateNumberAsync(
                        scope,
                        runtime,
                        PurchaseOrderDocumentType,
                        "PO",
                        token);
                    order.SubmittedAtUtc = now;
                    break;
                case PurchaseOrderStatuses.Approved:
                    order.ApprovedAtUtc = now;
                    break;
                case PurchaseOrderStatuses.Rejected:
                    order.RejectedAtUtc = now;
                    order.RejectionReason = reason;
                    break;
                case PurchaseOrderStatuses.Cancelled:
                    order.CancelledAtUtc = now;
                    order.CancellationReason = reason;
                    break;
                case PurchaseOrderStatuses.Closed:
                    order.ClosedAtUtc = now;
                    order.CloseReason = reason;
                    break;
            }

            _dbContext.PurchaseOrderStatusHistory.Add(
                NewPurchaseHistory(order, previous, targetStatus, reason, scope.UserId));
            AddAudit(
                scope,
                order.BranchId,
                $"PURCHASE_ORDER_{targetStatus}",
                nameof(PurchaseOrder),
                order.Id,
                new
                {
                    order.PurchaseOrderNumber,
                    PreviousStatus = previous,
                    NewStatus = targetStatus,
                    Reason = reason
                });
            AddOutbox("PurchaseOrderStatusChanged", new
            {
                PurchaseOrderId = order.Id,
                order.PurchaseOrderNumber,
                order.SalonId,
                order.BranchId,
                order.SupplierId,
                PreviousStatus = previous,
                NewStatus = targetStatus
            });
            await SaveWithConcurrencyHandlingAsync(token);
            return await ReloadPurchaseOrderAsync(scope.SalonId, order.Id, token);
        }, cancellationToken);
}
