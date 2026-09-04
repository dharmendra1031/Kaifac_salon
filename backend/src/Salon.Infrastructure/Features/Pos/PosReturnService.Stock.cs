using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosReturnService
{
    private async Task PostReturnStockAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        SalonInvoice invoice,
        SalesReturn postedReturn,
        string key,
        CancellationToken cancellationToken)
    {
        var restockLines = postedReturn.Lines
            .Where(item => item.RestockQuantity > 0)
            .ToArray();
        if (restockLines.Length == 0)
            return;

        // Return ke waqt current Product.TrackStock flag historical sale ko redefine nahi kar sakta.
        // Original POS stock movement hi authoritative proof hai ki invoice line ne stock reduce kiya tha.
        var originalSaleStock = await _dbContext.StockTransactions
            .AsNoTracking()
            .Include(item => item.Movements)
            .SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == invoice.BranchId &&
                item.TransactionType == StockTransactionTypes.PosSale &&
                item.SourceReferenceType == StockReferenceTypes.Invoice &&
                item.SourceReferenceId == invoice.Id,
                cancellationToken);

        if (originalSaleStock is null)
        {
            throw new PosConflictException(
                "This invoice has no historical POS stock movement to restock.");
        }

        var originalById = invoice.Lines.ToDictionary(item => item.Id);
        var movementBySourceLineId = originalSaleStock.Movements
            .Where(item => item.SourceLineId.HasValue)
            .ToDictionary(item => item.SourceLineId!.Value);

        var lines = restockLines.Select(item =>
        {
            var original = originalById[item.InvoiceLineId];
            if (original.ProductId is null ||
                !movementBySourceLineId.TryGetValue(original.Id, out var movement) ||
                movement.ProductId != original.ProductId.Value)
            {
                throw new PosConflictException(
                    "Only product lines that reduced stock on the original sale can be restocked.");
            }

            return new StockPostingLine(
                movement.ProductId,
                item.RestockQuantity,
                movement.UnitCostSnapshot,
                item.Id);
        }).ToArray();

        await _stockLedgerService.PostAsync(
            InventoryScope(scope),
            InventoryRuntime(runtime),
            StockTransactionTypes.CustomerReturn,
            runtime.TodayLocalDate,
            StockReferenceTypes.Invoice,
            invoice.Id,
            invoice.InvoiceNumber,
            postedReturn.Reason,
            Hash($"{key}|RETURN_STOCK"),
            null,
            lines,
            cancellationToken);
    }

    private async Task ReverseSaleStockAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        SalonInvoice invoice,
        string key,
        string reason,
        CancellationToken cancellationToken)
    {
        var original = await _dbContext.StockTransactions
            .Include(item => item.Movements)
            .SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == invoice.BranchId &&
                item.TransactionType == StockTransactionTypes.PosSale &&
                item.SourceReferenceType == StockReferenceTypes.Invoice &&
                item.SourceReferenceId == invoice.Id,
                cancellationToken);
        if (original is null)
            return;

        await _stockLedgerService.ReverseAsync(
            InventoryScope(scope),
            InventoryRuntime(runtime),
            original,
            StockTransactionTypes.PosVoid,
            reason,
            Hash($"{key}|VOID_STOCK"),
            cancellationToken);
    }

    private static InventoryScope InventoryScope(PosScope scope) =>
        new(scope.UserId, scope.SalonId, scope.CurrentBranchId);

    private static InventoryBranchRuntime InventoryRuntime(PosBranchRuntime runtime) =>
        new(
            runtime.BranchId,
            runtime.BranchCode,
            runtime.BranchName,
            runtime.CurrencyCode,
            runtime.CurrencyDecimalDigits,
            runtime.TimeZoneId,
            runtime.TimeZone,
            runtime.TodayLocalDate);
}
