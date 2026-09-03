using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class InventoryManagementService
{
    public async Task<InventoryTransferPageResult> GetTransfersAsync(
        InventoryTransferListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue)
            InventoryAccessService.EnsureInventoryReadable(access, query.BranchId.Value);

        var status = NormalizeCodeOptional(query.Status);
        var search = NormalizeOptional(query.Search);
        var transfers = TransferQuery(tracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                (access.InventoryReadableBranchIds.Contains(item.SourceBranchId) ||
                 access.InventoryReadableBranchIds.Contains(item.DestinationBranchId)) &&
                item.LocalTransferDate >= query.From &&
                item.LocalTransferDate <= query.To);
        if (query.BranchId.HasValue)
        {
            transfers = transfers.Where(item =>
                item.SourceBranchId == query.BranchId.Value ||
                item.DestinationBranchId == query.BranchId.Value);
        }
        if (status is not null)
            transfers = transfers.Where(item => item.Status == status);
        if (search is not null)
        {
            transfers = transfers.Where(item =>
                (item.TransferNumber != null && item.TransferNumber.Contains(search)) ||
                item.SourceBranch.Name.Contains(search) ||
                item.DestinationBranch.Name.Contains(search));
        }

        var totalCount = await transfers.CountAsync(cancellationToken);
        var entities = await transfers
            .OrderByDescending(item => item.LocalTransferDate)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new InventoryTransferPageResult(
            entities.Select(MapTransferSummary).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            Pages(totalCount, query.PageSize));
    }

    public async Task<InventoryTransferDetailsResult> GetTransferAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var transfer = await GetTransferEntityAsync(
            scope.SalonId,
            id,
            tracking: false,
            cancellationToken);
        if (!access.InventoryReadableBranchIds.Contains(transfer.SourceBranchId) &&
            !access.InventoryReadableBranchIds.Contains(transfer.DestinationBranchId))
        {
            throw new InventoryPurchaseNotFoundException("Inventory transfer was not found.");
        }
        return MapTransferDetails(transfer);
    }

    public Task<InventoryTransferDetailsResult> CreateTransferAsync(
        CreateInventoryTransferCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureTransferable(
                access,
                command.SourceBranchId,
                command.DestinationBranchId);
            var sourceRuntime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.SourceBranchId,
                token);
            _ = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.DestinationBranchId,
                token);
            InventoryRuntimeResolver.EnsureBusinessDate(
                command.LocalTransferDate,
                sourceRuntime,
                "localTransferDate");

            var existingKey = NormalizeOptional(command.IdempotencyKey);
            if (existingKey is not null)
            {
                var existing = await TransferQuery(tracking: false).SingleOrDefaultAsync(
                    item => item.SalonId == scope.SalonId && item.IdempotencyKey == existingKey,
                    token);
                if (existing is not null)
                {
                    if (!MatchesCreateTransfer(existing, command))
                    {
                        throw new InventoryPurchaseConflictException(
                            "The idempotency key was already used with a different inventory-transfer request.");
                    }
                    return MapTransferDetails(existing);
                }
            }

            var lines = await BuildTransferLinesAsync(scope, command.Lines, token);
            var transfer = new InventoryTransfer
            {
                SalonId = scope.SalonId,
                SourceBranchId = command.SourceBranchId,
                DestinationBranchId = command.DestinationBranchId,
                Status = InventoryTransferStatuses.Draft,
                LocalTransferDate = command.LocalTransferDate,
                TimeZoneIdSnapshot = sourceRuntime.TimeZoneId,
                Notes = NormalizeOptional(command.Notes),
                IdempotencyKey = existingKey,
                CreatedByUserId = scope.UserId
            };
            foreach (var line in lines)
            {
                line.InventoryTransferId = transfer.Id;
                transfer.Lines.Add(line);
            }
            transfer.StatusHistory.Add(
                NewTransferHistory(transfer, null, transfer.Status, null, scope.UserId));
            _dbContext.InventoryTransfers.Add(transfer);
            AddAudit(
                scope,
                transfer.SourceBranchId,
                "INVENTORY_TRANSFER_CREATED",
                nameof(InventoryTransfer),
                transfer.Id,
                new
                {
                    transfer.SourceBranchId,
                    transfer.DestinationBranchId,
                    Lines = lines.Count
                });
            await SaveWithWriteHandlingAsync(
                "Inventory transfer line or idempotency relation already exists.",
                token);
            return await ReloadTransferAsync(scope.SalonId, transfer.Id, token);
        }, cancellationToken);

    public Task<InventoryTransferDetailsResult> UpdateTransferAsync(
        UpdateInventoryTransferCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var transfer = await GetTransferEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            InventoryAccessService.EnsureTransferable(
                access,
                transfer.SourceBranchId,
                transfer.DestinationBranchId);
            InventoryAccessService.EnsureTransferable(
                access,
                command.SourceBranchId,
                command.DestinationBranchId);
            EnsureVersion(transfer.VersionNumber, command.VersionNumber);
            if (transfer.Status != InventoryTransferStatuses.Draft)
            {
                throw new InventoryPurchaseConflictException(
                    "Only draft inventory transfers can be edited.");
            }

            var sourceRuntime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.SourceBranchId,
                token);
            _ = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.DestinationBranchId,
                token);
            InventoryRuntimeResolver.EnsureBusinessDate(
                command.LocalTransferDate,
                sourceRuntime,
                "localTransferDate");
            var lines = await BuildTransferLinesAsync(scope, command.Lines, token);

            SetOriginalVersion(transfer, command.VersionNumber);
            _dbContext.InventoryTransferLines.RemoveRange(transfer.Lines);
            transfer.Lines.Clear();
            foreach (var line in lines)
            {
                line.InventoryTransferId = transfer.Id;
                transfer.Lines.Add(line);
            }
            transfer.SourceBranchId = command.SourceBranchId;
            transfer.DestinationBranchId = command.DestinationBranchId;
            transfer.LocalTransferDate = command.LocalTransferDate;
            transfer.TimeZoneIdSnapshot = sourceRuntime.TimeZoneId;
            transfer.Notes = NormalizeOptional(command.Notes);
            transfer.UpdatedByUserId = scope.UserId;
            AddAudit(
                scope,
                transfer.SourceBranchId,
                "INVENTORY_TRANSFER_UPDATED",
                nameof(InventoryTransfer),
                transfer.Id,
                new
                {
                    transfer.SourceBranchId,
                    transfer.DestinationBranchId,
                    Lines = lines.Count
                });
            await SaveWithWriteHandlingAsync(
                "Inventory transfer line relation already exists.",
                token);
            return await ReloadTransferAsync(scope.SalonId, transfer.Id, token);
        }, cancellationToken);

    public Task<InventoryTransferDetailsResult> ApproveTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Approved, cancellationToken);

    public Task<InventoryTransferDetailsResult> ShipTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.InTransit, cancellationToken);

    public Task<InventoryTransferDetailsResult> ReceiveTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Received, cancellationToken);

    public Task<InventoryTransferDetailsResult> CancelTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Cancelled, cancellationToken);

    private Task<InventoryTransferDetailsResult> ChangeTransferStatusAsync(
        InventoryTransferLifecycleCommand command,
        string targetStatus,
        CancellationToken cancellationToken) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var transfer = await GetTransferEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            InventoryAccessService.EnsureTransferable(
                access,
                transfer.SourceBranchId,
                transfer.DestinationBranchId);
            if (transfer.Status == targetStatus)
                return MapTransferDetails(transfer);

            EnsureVersion(transfer.VersionNumber, command.VersionNumber);
            if (!InventoryTransferLifecycle.CanTransition(transfer.Status, targetStatus))
            {
                throw new InventoryPurchaseConflictException(
                    $"Inventory transfer cannot transition from {transfer.Status} to {targetStatus}.");
            }

            var reason = NormalizeOptional(command.Reason);
            if (targetStatus == InventoryTransferStatuses.Cancelled && reason is null)
                throw Validation("reason", "Cancellation reason is required.");

            var previous = transfer.Status;
            var now = DateTime.UtcNow;
            SetOriginalVersion(transfer, command.VersionNumber);
            var sourceRuntime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                transfer.SourceBranchId,
                token);
            var destinationRuntime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                transfer.DestinationBranchId,
                token);

            if (targetStatus == InventoryTransferStatuses.Approved)
            {
                transfer.TransferNumber ??= await _stockLedger.AllocateNumberAsync(
                    scope,
                    sourceRuntime,
                    "INVENTORY_TRANSFER",
                    "TRF",
                    token);
                transfer.ApprovedAtUtc = now;
            }
            else if (targetStatus == InventoryTransferStatuses.InTransit)
            {
                var key = NormalizeOptional(command.IdempotencyKey) ?? $"transfer-out:{transfer.Id}";
                var outbound = await _stockLedger.PostAsync(
                    scope,
                    sourceRuntime,
                    StockTransactionTypes.TransferOut,
                    transfer.LocalTransferDate,
                    StockReferenceTypes.InventoryTransfer,
                    transfer.Id,
                    transfer.TransferNumber,
                    "Inventory transfer shipment",
                    key,
                    null,
                    transfer.Lines.Select(line => new StockPostingLine(
                        line.ProductId,
                        -line.RequestedQuantity,
                        null,
                        line.Id)).ToArray(),
                    token);
                foreach (var line in transfer.Lines)
                {
                    var movement = outbound.Movements.Single(item => item.ProductId == line.ProductId);
                    line.ShippedQuantity = line.RequestedQuantity;
                    line.UnitCostSnapshot = movement.UnitCostSnapshot;
                    line.UpdatedByUserId = scope.UserId;
                }
                transfer.OutboundStockTransactionId = outbound.Id;
                transfer.ShippedAtUtc = now;
            }
            else if (targetStatus == InventoryTransferStatuses.Received)
            {
                var key = NormalizeOptional(command.IdempotencyKey) ?? $"transfer-in:{transfer.Id}";
                var inbound = await _stockLedger.PostAsync(
                    scope,
                    destinationRuntime,
                    StockTransactionTypes.TransferIn,
                    transfer.LocalTransferDate,
                    StockReferenceTypes.InventoryTransfer,
                    transfer.Id,
                    transfer.TransferNumber,
                    "Inventory transfer receipt",
                    key,
                    null,
                    transfer.Lines.Select(line => new StockPostingLine(
                        line.ProductId,
                        line.ShippedQuantity,
                        line.UnitCostSnapshot,
                        line.Id)).ToArray(),
                    token);
                foreach (var line in transfer.Lines)
                {
                    line.ReceivedQuantity = line.ShippedQuantity;
                    line.UpdatedByUserId = scope.UserId;
                }
                transfer.InboundStockTransactionId = inbound.Id;
                transfer.ReceivedAtUtc = now;
            }
            else if (targetStatus == InventoryTransferStatuses.Cancelled)
            {
                transfer.CancelledAtUtc = now;
                transfer.CancellationReason = reason;
            }

            transfer.Status = targetStatus;
            transfer.UpdatedByUserId = scope.UserId;
            _dbContext.InventoryTransferStatusHistory.Add(
                NewTransferHistory(transfer, previous, targetStatus, reason, scope.UserId));
            AddAudit(
                scope,
                transfer.SourceBranchId,
                $"INVENTORY_TRANSFER_{targetStatus}",
                nameof(InventoryTransfer),
                transfer.Id,
                new
                {
                    transfer.TransferNumber,
                    PreviousStatus = previous,
                    NewStatus = targetStatus,
                    Reason = reason,
                    transfer.OutboundStockTransactionId,
                    transfer.InboundStockTransactionId
                });
            AddOutbox("InventoryTransferStatusChanged", new
            {
                InventoryTransferId = transfer.Id,
                transfer.TransferNumber,
                transfer.SalonId,
                transfer.SourceBranchId,
                transfer.DestinationBranchId,
                PreviousStatus = previous,
                NewStatus = targetStatus
            });
            await SaveWithWriteHandlingAsync(
                "Inventory transfer number, stock or lifecycle conflict occurred.",
                token);
            return await ReloadTransferAsync(scope.SalonId, transfer.Id, token);
        }, cancellationToken);
}
