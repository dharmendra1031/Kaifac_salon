using Salon.Application.Features.Inventory;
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
}
