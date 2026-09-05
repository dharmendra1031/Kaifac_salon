using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Inventory;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private async Task PostStockAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var stockLines = sale.Lines
            .Select((line, index) => (line, index))
            .Where(item => item.line.Type == InvoiceLineTypes.Product && item.line.TrackStock)
            .Select(item => new StockPostingLine(
                item.line.ItemId,
                -item.line.Quantity,
                item.line.ProductUnitCost,
                invoiceLines[item.index].Id))
            .ToArray();
        if (stockLines.Length == 0)
            return;

        await _stockLedgerService.PostAsync(
            new InventoryScope(scope.UserId, scope.SalonId, scope.CurrentBranchId),
            new InventoryBranchRuntime(
                runtime.BranchId,
                runtime.BranchCode,
                runtime.BranchName,
                runtime.CurrencyCode,
                runtime.CurrencyDecimalDigits,
                runtime.TimeZoneId,
                runtime.TimeZone,
                runtime.TodayLocalDate),
            StockTransactionTypes.PosSale,
            sale.LocalBusinessDate,
            StockReferenceTypes.Invoice,
            invoice.Id,
            invoice.InvoiceNumber,
            "POS sale stock deduction.",
            Hash($"{idempotencyKey}|STOCK"),
            null,
            stockLines,
            cancellationToken);
    }
}
