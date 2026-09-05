using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class InventoryManagementService
{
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

            // Audit EntityId JSON me serialize hota hai, relationship fix-up se update nahi hota.
            // Transfer graph ko pehle persist karke real identity lo; transaction abhi commit nahi hui hai.
            await SaveWithWriteHandlingAsync(
                "Inventory transfer line or idempotency relation already exists.",
                token);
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
                "Inventory transfer audit relation conflict occurred.",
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
}
