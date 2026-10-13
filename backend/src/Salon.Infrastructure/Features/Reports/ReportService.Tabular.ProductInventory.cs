using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    private async Task<TabularCaseResult?> GetTabularProductInventoryAsync(TabularReportContext context)
    {
        var reportKey = context.ReportKey;
        var from = context.From;
        var to = context.To;
        var asOfUtc = context.AsOfUtc;
        var page = context.Page;
        var pageSize = context.PageSize;
        var token = context.Token;
        var branchFilterId = context.BranchFilterId;
        var filters = context.Filters;
        var branch = context.Branch;
        var skip = context.Skip;
        var hasActiveSalesFilters = context.HasActiveSalesFilters;
        var matchingSalesInvoiceIds = context.MatchingSalesInvoiceIds;
        var serviceFilterId = context.ServiceFilterId;
        var employeeFilterId = context.EmployeeFilterId;
        var productFilterId = context.ProductFilterId;
        var appointments = context.Appointments;
        var resultBranchId = branch.BranchId;
        var resultCurrencyCode = branch.CurrencyCode;
        var resultCurrencyDigits = branch.CurrencyDigits;
        TabularReportRowResult[] rows;
        int totalCount;
        switch (reportKey)
        {
            case "top-selling-products-report":
            case "slow-moving-products":
                {
                    var branchProducts = await _dbContext.BranchProductSettings
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.IsActive &&
                            item.DeletedAtUtc == null &&
                            item.Product.IsActive &&
                            item.Product.DeletedAtUtc == null)
                        .Select(item => new
                        {
                            item.ProductId,
                            item.Product.Code,
                            item.Product.NameEnglish
                        })
                        .OrderBy(item => item.NameEnglish)
                        .ToArrayAsync(token);

                    if (branchProducts.Length == 0)
                    {
                        branchProducts = await _dbContext.Products
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.IsActive &&
                                item.DeletedAtUtc == null)
                            .Select(item => new
                            {
                                ProductId = item.Id,
                                item.Code,
                                item.NameEnglish
                            })
                            .OrderBy(item => item.NameEnglish)
                            .ToArrayAsync(token);
                    }

                    var productIds = branchProducts
                        .Select(item => item.ProductId)
                        .ToArray();

                    var sales = await _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.ProductId != null &&
                            productIds.Contains(item.ProductId.Value) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => item.ProductId!.Value)
                        .Select(group => new
                        {
                            ProductId = group.Key,
                            SoldQuantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount),
                            Cost = group.Sum(item =>
                                item.ProductTotalCostSnapshot ?? 0m)
                        })
                        .ToArrayAsync(token);

                    var salesByProduct = sales
                        .ToDictionary(item => item.ProductId);

                    var stockByProduct = await _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            productIds.Contains(item.ProductId))
                        .ToDictionaryAsync(
                            item => item.ProductId,
                            item => item.QuantityOnHand,
                            token);

                    var rankedProducts = branchProducts
                        .Select(item =>
                        {
                            salesByProduct.TryGetValue(
                                item.ProductId,
                                out var sale);

                            return new
                            {
                                item.ProductId,
                                item.Code,
                                item.NameEnglish,
                                SoldQuantity = sale?.SoldQuantity ?? 0m,
                                NetSales = sale?.NetSales ?? 0m,
                                Cost = sale?.Cost ?? 0m,
                                StockOnHand =
                                    stockByProduct.TryGetValue(
                                        item.ProductId,
                                        out var stock)
                                        ? stock
                                        : 0m
                            };
                        });

                    rankedProducts = reportKey == "top-selling-products-report"
                        ? rankedProducts
                            .OrderByDescending(item => item.SoldQuantity)
                            .ThenByDescending(item => item.NetSales)
                            .ThenBy(item => item.NameEnglish)
                        : rankedProducts
                            .OrderBy(item => item.SoldQuantity)
                            .ThenBy(item => item.NetSales)
                            .ThenBy(item => item.NameEnglish);

                    var rankedProductArray = rankedProducts.ToArray();

                    totalCount = rankedProductArray.Length;

                    rows = rankedProductArray
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            reportKey == "top-selling-products-report"
                                ? item.Code
                                : item.ProductId.ToString(),
                            item.NameEnglish,
                            item.SoldQuantity == 0m
                                ? $"{item.Code} · No sales in selected period"
                                : item.Code,
                            (int)item.SoldQuantity,
                            item.NetSales,
                            reportKey == "slow-moving-products"
                                ? item.StockOnHand
                                : item.Cost))
                        .ToArray();

                    break;
                }

            case "product-profitability":
                {
                    var profitabilityQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await profitabilityQuery.CountAsync(token);

                    var profitPage = await profitabilityQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            Revenue = group.Sum(item => item.LineTotalAmount),
                            Cost = group.Sum(item =>
                                item.ProductTotalCostSnapshot ?? 0m)
                        })
                        .OrderByDescending(item => item.Revenue - item.Cost)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = profitPage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            $"Revenue {item.Revenue:0.###} · Cost {item.Cost:0.###}",
                            (int)item.Quantity,
                            item.Revenue - item.Cost,
                            item.Revenue))
                        .ToArray();

                    break;
                }

            case "product-discount-report":
                {
                    var productDiscountQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await productDiscountQuery.CountAsync(token);

                    rows = await productDiscountQuery
                        .OrderByDescending(group => group.Sum(item =>
                            item.LineAdjustmentAmount +
                            item.AllocatedInvoiceAdjustmentAmount))
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            "Product discount",
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item =>
                                item.LineAdjustmentAmount +
                                item.AllocatedInvoiceAdjustmentAmount),
                            group.Sum(item => item.LineTotalAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-return-report":
                {
                    var returnQuery = _dbContext.SalesReturnLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Product &&
                            item.SalesReturn.Status == SalesReturnStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.SalesReturn.CreatedAtUtc <= asOfUtc &&
                            item.SalesReturn.LocalBusinessDate >= from &&
                            item.SalesReturn.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.InvoiceLine.ItemCodeSnapshot,
                            item.InvoiceLine.ItemNameEnglishSnapshot
                        });

                    totalCount = await returnQuery.CountAsync(token);

                    rows = await returnQuery
                        .OrderByDescending(group => group.Sum(item => item.ReturnTotalAmount))
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            "Posted product returns",
                            (int)group.Sum(item => item.ReturnedQuantity),
                            group.Sum(item => item.ReturnTotalAmount),
                            group.Sum(item => item.TaxAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-tax-report":
                {
                    var productTaxQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await productTaxQuery.CountAsync(token);

                    rows = await productTaxQuery
                        .OrderByDescending(group => group.Sum(item => item.TaxAmount))
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            "Product tax",
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item => item.TaxAmount),
                            group.Sum(item => item.TaxableBaseAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-performance":
                var productQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.LineType == InvoiceLineTypes.Product && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!productFilterId.HasValue || item.ProductId == productFilterId.Value))
                    .GroupBy(item => new { item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await productQuery.CountAsync(token); rows = await productQuery.OrderByDescending(group => group.Sum(item => item.LineTotalAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, "Product sales", (int)group.Sum(item => item.Quantity), group.Sum(item => item.LineTotalAmount), group.Sum(item => item.ProductTotalCostSnapshot ?? 0))).ToArrayAsync(token); break;
            case "current-stock-report":
                {
                    var currentStockQuery = _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Product.TrackStock);

                    totalCount = await currentStockQuery.CountAsync(token);

                    rows = await currentStockQuery
                        .OrderBy(item => item.Product.NameEnglish)
                        .ThenBy(item => item.ProductId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ProductId.ToString(),
                            item.Product.NameEnglish,
                            item.Product.Code,
                            (int)item.QuantityOnHand,
                            item.QuantityOnHand * item.AverageUnitCost,
                            item.QuantityReserved))
                        .ToArrayAsync(token);

                    break;
                }

            case "stock-in-report":
            case "stock-out-report":
                {
                    var isStockIn = reportKey == "stock-in-report";

                    var stockFlowQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to &&
                            (isStockIn
                                ? item.QuantityDelta > 0m
                                : item.QuantityDelta < 0m));

                    totalCount = await stockFlowQuery.CountAsync(token);

                    var stockFlowPage = await stockFlowQuery
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.Product.NameEnglish,
                            item.Product.Code,
                            item.StockTransaction.TransactionType,
                            item.StockTransaction.TransactionNumber,
                            item.StockTransaction.LocalBusinessDate,
                            item.QuantityDelta,
                            item.QuantityAfter,
                            item.UnitCostSnapshot
                        })
                        .ToArrayAsync(token);

                    rows = stockFlowPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.NameEnglish,
                            $"{item.LocalBusinessDate:dd/MM/yyyy} · {item.TransactionType} · {item.TransactionNumber} · {item.Code}",
                            1,
                            Math.Abs(item.QuantityDelta),
                            item.QuantityAfter))
                        .ToArray();

                    break;
                }

            case "stock-transfer-report":
                {
                    var transferQuery = _dbContext.InventoryTransfers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            (item.SourceBranchId == branch.BranchId ||
                             item.DestinationBranchId == branch.BranchId) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalTransferDate >= from &&
                            item.LocalTransferDate <= to);

                    totalCount = await transferQuery.CountAsync(token);

                    var transferPage = await transferQuery
                        .OrderByDescending(item => item.LocalTransferDate)
                        .ThenBy(item => item.TransferNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.TransferNumber,
                            item.LocalTransferDate,
                            item.Status,
                            SourceCode = item.SourceBranch.Code,
                            SourceName = item.SourceBranch.Name,
                            DestinationCode = item.DestinationBranch.Code,
                            DestinationName = item.DestinationBranch.Name,
                            LineCount = item.Lines.Count(),
                            ShippedQuantity = item.Lines.Sum(line => line.ShippedQuantity),
                            ReceivedQuantity = item.Lines.Sum(line => line.ReceivedQuantity)
                        })
                        .ToArrayAsync(token);

                    rows = transferPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.TransferNumber ?? $"Transfer {item.Id}",
                            $"{item.LocalTransferDate:dd/MM/yyyy} · {item.SourceCode} {item.SourceName} → {item.DestinationCode} {item.DestinationName} · {item.Status}",
                            item.LineCount,
                            item.ShippedQuantity,
                            item.ReceivedQuantity))
                        .ToArray();

                    break;
                }

            case "stock-adjustment-report":
                {
                    var adjustmentQuery = _dbContext.StockTransactions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.TransactionType == StockTransactionTypes.ManualAdjustment &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to);

                    totalCount = await adjustmentQuery.CountAsync(token);

                    var adjustmentPage = await adjustmentQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.TransactionNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.TransactionNumber,
                            item.LocalBusinessDate,
                            item.Reason,
                            MovementCount = item.Movements.Count(),
                            QuantityDelta = item.Movements.Sum(movement => movement.QuantityDelta),
                            CostImpact = item.Movements.Sum(movement =>
                                movement.QuantityDelta * movement.UnitCostSnapshot)
                        })
                        .ToArrayAsync(token);

                    rows = adjustmentPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.TransactionNumber,
                            $"{item.LocalBusinessDate:dd/MM/yyyy} · {item.Reason ?? "Manual adjustment"}",
                            item.MovementCount,
                            item.QuantityDelta,
                            item.CostImpact))
                        .ToArray();

                    break;
                }

            case "purchase-receipt-report":
                {
                    var receiptQuery = _dbContext.GoodsReceipts
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalReceiptDate >= from &&
                            item.LocalReceiptDate <= to);

                    totalCount = await receiptQuery.CountAsync(token);

                    rows = await receiptQuery
                        .OrderByDescending(item => item.LocalReceiptDate)
                        .ThenBy(item => item.ReceiptNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.ReceiptNumber ?? item.Id.ToString(),
                            item.LocalReceiptDate.ToString("dd/MM/yyyy") +
                                " · " + item.Supplier.NameEnglish +
                                " · " + item.Status +
                                (item.SupplierInvoiceNumber == null
                                    ? string.Empty
                                    : " · Invoice " + item.SupplierInvoiceNumber),
                            item.Lines.Count(),
                            item.TotalAmount,
                            item.TaxAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "purchase-return-report-inventory":
                {
                    var supplierReturnQuery = _dbContext.StockTransactions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.TransactionType == StockTransactionTypes.SupplierReturn &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to);

                    totalCount = await supplierReturnQuery.CountAsync(token);

                    var supplierReturnPage = await supplierReturnQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.TransactionNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.TransactionNumber,
                            item.LocalBusinessDate,
                            item.SourceReferenceNumber,
                            item.Reason,
                            MovementCount = item.Movements.Count(),
                            Quantity = item.Movements.Sum(movement =>
                                Math.Abs(movement.QuantityDelta)),
                            CostAmount = item.Movements.Sum(movement =>
                                Math.Abs(movement.QuantityDelta) *
                                movement.UnitCostSnapshot)
                        })
                        .ToArrayAsync(token);

                    rows = supplierReturnPage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.TransactionNumber,
                            $"{item.LocalBusinessDate:dd/MM/yyyy} · {item.SourceReferenceNumber ?? "Supplier return"} · {item.Reason ?? string.Empty}",
                            item.MovementCount,
                            item.Quantity,
                            item.CostAmount))
                        .ToArray();

                    break;
                }

            case "out-of-stock-report":
                {
                    var outOfStockQuery = _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Product.TrackStock &&
                            item.QuantityOnHand <= 0m);

                    totalCount = await outOfStockQuery.CountAsync(token);

                    rows = await outOfStockQuery
                        .OrderBy(item => item.Product.NameEnglish)
                        .ThenBy(item => item.ProductId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ProductId.ToString(),
                            item.Product.NameEnglish,
                            item.Product.Code,
                            0,
                            item.AverageUnitCost,
                            item.QuantityReserved))
                        .ToArrayAsync(token);

                    break;
                }

            case "product-consumption-report":
                {
                    var consumptionQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.StockTransaction.TransactionType == StockTransactionTypes.PosSale &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ProductId,
                            item.Product.Code,
                            item.Product.NameEnglish
                        });

                    totalCount = await consumptionQuery.CountAsync(token);

                    var consumptionPage = await consumptionQuery
                        .Select(group => new
                        {
                            group.Key.ProductId,
                            group.Key.Code,
                            group.Key.NameEnglish,
                            Quantity = group.Sum(item =>
                                Math.Abs(item.QuantityDelta)),
                            CostAmount = group.Sum(item =>
                                Math.Abs(item.QuantityDelta) *
                                item.UnitCostSnapshot),
                            MovementCount = group.Count()
                        })
                        .OrderByDescending(item => item.Quantity)
                        .ThenBy(item => item.NameEnglish)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = consumptionPage
                        .Select(item => new TabularReportRowResult(
                            item.ProductId.ToString(),
                            item.NameEnglish,
                            item.Code,
                            item.MovementCount,
                            item.Quantity,
                            item.CostAmount))
                        .ToArray();

                    break;
                }

            case "wastage-report":
                {
                    var wastageQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.StockTransaction.TransactionType == StockTransactionTypes.DamageWastage &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to);

                    totalCount = await wastageQuery.CountAsync(token);

                    rows = await wastageQuery
                        .OrderByDescending(item => item.StockTransaction.LocalBusinessDate)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Product.NameEnglish,
                            item.StockTransaction.LocalBusinessDate.ToString("dd/MM/yyyy") +
                                " · " +
                                (item.StockTransaction.Reason ?? "Damage / wastage"),
                            1,
                            Math.Abs(item.QuantityDelta),
                            Math.Abs(item.QuantityDelta) * item.UnitCostSnapshot))
                        .ToArrayAsync(token);

                    break;
                }

            case "stock-ledger":
                {
                    var ledgerQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to);

                    totalCount = await ledgerQuery.CountAsync(token);

                    rows = await ledgerQuery
                        .OrderBy(item => item.StockTransaction.LocalBusinessDate)
                        .ThenBy(item => item.OccurredAtUtc)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Product.NameEnglish,
                            item.StockTransaction.LocalBusinessDate.ToString("dd/MM/yyyy") +
                                " · " + item.StockTransaction.TransactionNumber +
                                " · " + item.StockTransaction.TransactionType,
                            1,
                            item.QuantityDelta,
                            item.QuantityAfter))
                        .ToArrayAsync(token);

                    break;
                }

            case "stock-valuation":
                var stockValuationQuery = _dbContext.BranchStockBalances.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId).OrderByDescending(item => item.QuantityOnHand * item.AverageUnitCost).ThenBy(item => item.ProductId)
                    .Select(item => new TabularReportRowResult(item.ProductId.ToString(), item.Product.NameEnglish, item.Product.Code, (int)item.QuantityOnHand, item.QuantityOnHand * item.AverageUnitCost, item.AverageUnitCost));
                totalCount = await stockValuationQuery.CountAsync(token); rows = await stockValuationQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "low-stock":
                var lowStockQuery = _dbContext.BranchStockBalances.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.BranchId == branch.BranchId && item.Product.BranchSettings.Any(setting => setting.BranchId == branch.BranchId && setting.DeletedAtUtc == null && item.QuantityOnHand <= setting.ReorderLevel)).OrderBy(item => item.QuantityOnHand).ThenBy(item => item.ProductId)
                    .Select(item => new TabularReportRowResult(item.ProductId.ToString(), item.Product.NameEnglish, item.Product.Code, (int)item.QuantityOnHand, item.AverageUnitCost, 0));
                totalCount = await lowStockQuery.CountAsync(token); rows = await lowStockQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "stock-movement":
                var stockMovementQuery = _dbContext.StockMovements.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.StockTransaction.LocalBusinessDate >= from && item.StockTransaction.LocalBusinessDate <= to).OrderByDescending(item => item.OccurredAtUtc).ThenBy(item => item.Id)
                    .Select(item => new TabularReportRowResult(item.Id.ToString(), item.Product.NameEnglish, item.StockTransaction.TransactionType, 1, item.QuantityDelta, item.QuantityAfter));
                totalCount = await stockMovementQuery.CountAsync(token); rows = await stockMovementQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "purchase-register":
                {
                    var purchaseRegisterQuery = _dbContext.PurchaseOrders
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalOrderDate >= from &&
                            item.LocalOrderDate <= to);

                    totalCount = await purchaseRegisterQuery.CountAsync(token);

                    rows = await purchaseRegisterQuery
                        .OrderByDescending(item => item.LocalOrderDate)
                        .ThenBy(item => item.PurchaseOrderNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.PurchaseOrderNumber ?? item.Id.ToString(),
                            item.SupplierNameEnglishSnapshot,
                            item.LocalOrderDate.ToString("dd/MM/yyyy") +
                                " · " + item.Status,
                            item.Lines.Count,
                            item.TotalAmount,
                            item.TaxAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-purchase":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchPurchaseQuery = _dbContext.GoodsReceipts
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == GoodsReceiptStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalReceiptDate >= from &&
                            item.LocalReceiptDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Branch.Code,
                            item.Branch.Name
                        });

                    totalCount = await branchPurchaseQuery.CountAsync(token);

                    rows = await branchPurchaseQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.TotalAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.BranchId.ToString(),
                            group.Key.Code + " - " + group.Key.Name,
                            "Posted purchase receipts",
                            group.Count(),
                            group.Sum(item => item.TotalAmount),
                            group.Sum(item => item.TaxAmount)))
                        .ToArrayAsync(token);

                    break;
                }
            default: return null;
        }
        return new TabularCaseResult(resultBranchId, resultCurrencyCode, resultCurrencyDigits, totalCount, rows);
    }
}
