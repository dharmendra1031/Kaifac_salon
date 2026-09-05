using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class InventoryManagementService
{
    private static StockMovementResult MapMovement(StockMovement item) =>
        MapMovement(item, item.StockTransaction);

    private static StockMovementResult MapMovement(
        StockMovement item,
        StockTransaction transaction) =>
        new(
            item.Id,
            item.StockTransactionId,
            transaction.TransactionNumber,
            transaction.TransactionType,
            item.BranchId,
            transaction.Branch.Code,
            item.ProductId,
            item.Product.Code,
            item.Product.NameEnglish,
            item.QuantityDelta,
            item.QuantityBefore,
            item.QuantityAfter,
            item.UnitCostSnapshot,
            item.AverageCostBefore,
            item.AverageCostAfter,
            transaction.SourceReferenceType,
            transaction.SourceReferenceId,
            transaction.SourceReferenceNumber,
            transaction.Reason,
            item.OccurredAtUtc);

    private static InventoryTransferSummaryResult MapTransferSummary(InventoryTransfer item) =>
        new(
            item.Id,
            item.TransferNumber,
            item.SourceBranchId,
            item.SourceBranch.Name,
            item.DestinationBranchId,
            item.DestinationBranch.Name,
            item.Status,
            item.LocalTransferDate,
            item.Lines.Count,
            item.VersionNumber);

    private static InventoryTransferDetailsResult MapTransferDetails(InventoryTransfer item) =>
        new(
            item.Id,
            item.TransferNumber,
            item.SourceBranchId,
            item.SourceBranch.Code,
            item.SourceBranch.Name,
            item.DestinationBranchId,
            item.DestinationBranch.Code,
            item.DestinationBranch.Name,
            item.Status,
            item.LocalTransferDate,
            item.TimeZoneIdSnapshot,
            item.Notes,
            item.CancellationReason,
            item.ApprovedAtUtc,
            item.ShippedAtUtc,
            item.ReceivedAtUtc,
            item.CancelledAtUtc,
            item.OutboundStockTransactionId,
            item.InboundStockTransactionId,
            item.Lines
                .OrderBy(line => line.DisplayOrder)
                .Select(line => new InventoryTransferLineResult(
                    line.Id,
                    line.ProductId,
                    line.ProductCodeSnapshot,
                    line.ProductNameEnglishSnapshot,
                    line.ProductNameArabicSnapshot,
                    line.UnitOfMeasureSnapshot,
                    line.RequestedQuantity,
                    line.ShippedQuantity,
                    line.ReceivedQuantity,
                    line.UnitCostSnapshot,
                    line.DisplayOrder,
                    line.Notes,
                    line.VersionNumber))
                .ToArray(),
            item.VersionNumber);

    private static InventoryTransferStatusHistory NewTransferHistory(
        InventoryTransfer transfer,
        string? from,
        string to,
        string? reason,
        long userId) =>
        new()
        {
            SalonId = transfer.SalonId,
            InventoryTransferId = transfer.Id,
            FromStatus = from,
            ToStatus = to,
            Reason = reason,
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = userId,
            BranchIdSnapshot = transfer.SourceBranchId
        };
}
