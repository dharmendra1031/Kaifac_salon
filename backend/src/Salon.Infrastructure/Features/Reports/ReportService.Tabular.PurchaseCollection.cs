using System.Globalization;
using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    private async Task<TabularCaseResult?> GetTabularPurchaseCollectionAsync(TabularReportContext context)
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
            case "product-wise-purchase":
                {
                    var productPurchaseQuery = _dbContext.GoodsReceiptLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.GoodsReceipt.BranchId == branch.BranchId &&
                            item.GoodsReceipt.Status == GoodsReceiptStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.GoodsReceipt.CreatedAtUtc <= asOfUtc &&
                            item.GoodsReceipt.LocalReceiptDate >= from &&
                            item.GoodsReceipt.LocalReceiptDate <= to)
                        .GroupBy(item => new
                        {
                            item.ProductId,
                            item.ProductCodeSnapshot,
                            item.ProductNameEnglishSnapshot
                        });

                    totalCount = await productPurchaseQuery.CountAsync(token);

                    rows = await productPurchaseQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.TotalAmount))
                        .ThenBy(group => group.Key.ProductNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ProductCodeSnapshot,
                            group.Key.ProductNameEnglishSnapshot,
                            "Posted purchase receipt lines",
                            (int)group.Sum(item => item.AcceptedQuantity),
                            group.Sum(item => item.TotalAmount),
                            group.Sum(item => item.TaxAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "purchase-cost-report":
                {
                    var purchaseCostQuery = _dbContext.GoodsReceiptLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.GoodsReceipt.BranchId == branch.BranchId &&
                            item.GoodsReceipt.Status == GoodsReceiptStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.GoodsReceipt.CreatedAtUtc <= asOfUtc &&
                            item.GoodsReceipt.LocalReceiptDate >= from &&
                            item.GoodsReceipt.LocalReceiptDate <= to)
                        .GroupBy(item => new
                        {
                            item.ProductCodeSnapshot,
                            item.ProductNameEnglishSnapshot
                        });

                    totalCount = await purchaseCostQuery.CountAsync(token);

                    var purchaseCostPage = await purchaseCostQuery
                        .Select(group => new
                        {
                            group.Key.ProductCodeSnapshot,
                            group.Key.ProductNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.AcceptedQuantity),
                            CostAmount = group.Sum(item =>
                                item.AcceptedQuantity *
                                item.UnitCostSnapshot)
                        })
                        .OrderByDescending(item => item.CostAmount)
                        .ThenBy(item => item.ProductNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = purchaseCostPage
                        .Select(item =>
                        {
                            var averageCost = item.Quantity == 0m
                                ? 0m
                                : item.CostAmount / item.Quantity;

                            return new TabularReportRowResult(
                                item.ProductCodeSnapshot,
                                item.ProductNameEnglishSnapshot,
                                "Weighted purchase cost",
                                (int)item.Quantity,
                                item.CostAmount,
                                averageCost);
                        })
                        .ToArray();

                    break;
                }

            case "purchase-tax-report":
                {
                    var purchaseTaxQuery = _dbContext.GoodsReceipts
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == GoodsReceiptStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalReceiptDate >= from &&
                            item.LocalReceiptDate <= to);

                    totalCount = await purchaseTaxQuery.CountAsync(token);

                    rows = await purchaseTaxQuery
                        .OrderByDescending(item => item.LocalReceiptDate)
                        .ThenBy(item => item.ReceiptNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ReceiptNumber ?? item.Id.ToString(),
                            item.Supplier.NameEnglish,
                            item.LocalReceiptDate.ToString("dd/MM/yyyy"),
                            item.Lines.Count,
                            item.TaxAmount,
                            item.SubtotalAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "purchase-performance":
                var purchaseQuery = _dbContext.PurchaseOrders.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.LocalOrderDate >= from && item.LocalOrderDate <= to)
                    .GroupBy(item => new { item.SupplierCodeSnapshot, item.SupplierNameEnglishSnapshot });
                totalCount = await purchaseQuery.CountAsync(token); rows = await purchaseQuery.OrderByDescending(group => group.Sum(item => item.TotalAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.SupplierCodeSnapshot, group.Key.SupplierNameEnglishSnapshot, "Purchase orders", group.Count(), group.Sum(item => item.TotalAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;

            case "cash-collection":
            case "knet-collection":
            case "card-collection":
            case "online-payment-collection":
            case "wamd-payment-collection":
            case "bank-transfer-collection":
                {
                    var methodCodes = GetCollectionMethodCodes(reportKey);

                    var paymentQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            methodCodes.Contains(item.MethodCodeSnapshot) &&
                            item.Direction == InvoicePaymentDirections.Payment &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await paymentQuery.CountAsync(token);

                    rows = await paymentQuery
                        .OrderByDescending(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Invoice.LocalBusinessDate.ToString("dd/MM/yyyy") +
                                " · Invoice " +
                                (item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString()),
                            1,
                            item.Amount,
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "staff-wise-daily-collection":
                {
                    // Collection belongs to the original invoice cashier; refund entries reduce net.
                    var dailyPayments = _dbContext.InvoicePayments.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to &&
                            (!employeeFilterId.HasValue || _dbContext.InvoiceLineEmployees.Any(e =>
                                e.InvoiceId == item.InvoiceId && e.EmployeeId == employeeFilterId.Value &&
                                e.CreatedAtUtc <= asOfUtc)))
                        .GroupBy(item => new
                        {
                            item.Invoice.LocalBusinessDate,
                            CashierName = item.Invoice.CashierNameSnapshot ?? "Unknown Cashier"
                        });
                    totalCount = await dailyPayments.CountAsync(token);
                    var dailyPage = await dailyPayments
                        .Select(group => new
                        {
                            group.Key.LocalBusinessDate,
                            group.Key.CashierName,
                            Transactions = group.Count(),
                            Collections = group.Sum(item =>
                                item.Direction == InvoicePaymentDirections.Payment ? item.Amount : 0m),
                            Refunds = group.Sum(item =>
                                item.Direction == InvoicePaymentDirections.Refund ? item.Amount : 0m)
                        })
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.CashierName)
                        .Skip(skip).Take(pageSize).ToArrayAsync(token);
                    rows = dailyPage.Select(item =>
                    {
                        var net = item.Collections - item.Refunds;
                        var date = item.LocalBusinessDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                        string Money(decimal amount) => amount.ToString(
                            "N" + resultCurrencyDigits, CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            date + ":" + item.CashierName, item.CashierName, date,
                            item.Transactions, net, item.Refunds)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Date", "Cashier Name", "Branch Name", "Transactions",
                                 "Collections", "Refunds", "Net Collection"],
                                ["التاريخ", "اسم أمين الصندوق", "اسم الفرع", "المعاملات",
                                 "التحصيلات", "المبالغ المستردة", "صافي التحصيل"],
                                [date, item.CashierName, branch.Code + " - " + branch.Name,
                                 item.Transactions.ToString(CultureInfo.InvariantCulture),
                                 Money(item.Collections), Money(item.Refunds), Money(net)],
                                [null, null, null, item.Transactions,
                                 item.Collections, item.Refunds, net])
                        };
                    }).ToArray();
                    break;
                }

            case "cashier-wise-collection":
                {
                    var cashierQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Direction == InvoicePaymentDirections.Payment &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item =>
                            item.Invoice.CashierNameSnapshot ??
                            "Unknown Cashier");

                    totalCount = await cashierQuery.CountAsync(token);

                    rows = await cashierQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.Amount))
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key,
                            group.Key,
                            "Succeeded collections",
                            group.Count(),
                            group.Sum(item => item.Amount),
                            group.Select(item => item.InvoiceId)
                                .Distinct()
                                .Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "staff-wise-collection":
                {
                    var payments = await _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.Direction,
                            item.Amount,
                            InvoiceTotal = item.Invoice.GrandTotalAmount
                        })
                        .ToArrayAsync(token);

                    var invoiceIds = payments
                        .Select(item => item.InvoiceId)
                        .Distinct()
                        .ToArray();

                    var staffShares = await _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            invoiceIds.Contains(item.InvoiceId) &&
                            item.IsPrimary &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.CreatedAtUtc <= asOfUtc)
                        .GroupBy(item => new
                        {
                            item.InvoiceId,
                            item.EmployeeId,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        })
                        .Select(group => new
                        {
                            group.Key.InvoiceId,
                            group.Key.EmployeeId,
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            ServiceValue = group.Sum(item =>
                                item.InvoiceLine.LineTotalAmount)
                        })
                        .ToArrayAsync(token);

                    var allocations =
                        from payment in payments
                        join staff in staffShares
                            on payment.InvoiceId equals staff.InvoiceId
                        where payment.InvoiceTotal > 0m &&
                              staff.ServiceValue > 0m
                        let share =
                            staff.ServiceValue /
                            payment.InvoiceTotal
                        let allocated =
                            payment.Amount * share
                        select new
                        {
                            staff.EmployeeId,
                            staff.EmployeeCodeSnapshot,
                            staff.EmployeeNameEnglishSnapshot,
                            payment.Id,
                            payment.Direction,
                            Allocated = allocated
                        };

                    var staffRows = allocations
                        .GroupBy(item => new
                        {
                            item.EmployeeId,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        })
                        .Select(group => new
                        {
                            group.Key.EmployeeId,
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            PaymentCount = group
                                .Select(item => item.Id)
                                .Distinct()
                                .Count(),
                            Refunds = group
                                .Where(item =>
                                    item.Direction ==
                                    InvoicePaymentDirections.Refund)
                                .Sum(item => item.Allocated),
                            NetCollection = group.Sum(item =>
                                item.Direction ==
                                InvoicePaymentDirections.Refund
                                    ? -item.Allocated
                                    : item.Allocated)
                        })
                        .OrderByDescending(item => item.NetCollection)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ToArray();

                    totalCount = staffRows.Length;

                    rows = staffRows
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot,
                            "Allocated by primary service share",
                            item.PaymentCount,
                            item.NetCollection,
                            item.Refunds))
                        .ToArray();

                    break;
                }

            case "cash-short-excess-report":
                {
                    var varianceQuery = _dbContext.CashRegisterSessions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.BusinessDate >= from &&
                            item.BusinessDate <= to &&
                            item.Status == CashRegisterStatuses.Closed);

                    totalCount = await varianceQuery.CountAsync(token);

                    var variancePage = await varianceQuery
                        .OrderByDescending(item => item.BusinessDate)
                        .ThenByDescending(item => item.ClosedAtUtc)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.BusinessDate,
                            item.CashierUserId,
                            item.ExpectedCashAmount,
                            item.DeclaredCashAmount,
                            item.VarianceAmount
                        })
                        .ToArrayAsync(token);

                    var cashierIds = variancePage
                        .Select(item => item.CashierUserId)
                        .Distinct()
                        .ToArray();

                    var cashierNames = await _dbContext.AppUsers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            cashierIds.Contains(item.Id))
                        .ToDictionaryAsync(
                            item => item.Id,
                            item => item.FullName,
                            token);

                    rows = variancePage
                        .Select(item =>
                        {
                            var expected = item.ExpectedCashAmount ?? 0m;
                            var declared = item.DeclaredCashAmount ?? 0m;
                            var variance = item.VarianceAmount ?? declared - expected;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                cashierNames.TryGetValue(item.CashierUserId, out var cashier)
                                    ? cashier
                                    : $"User {item.CashierUserId}",
                                item.BusinessDate.ToString("dd/MM/yyyy") +
                                    $" · Expected {expected:0.###} · Declared {declared:0.###}",
                                1,
                                variance,
                                Math.Abs(variance));
                        })
                        .ToArray();

                    break;
                }

            case "refund-report":
                {
                    var refundQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Direction == InvoicePaymentDirections.Refund &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await refundQuery.CountAsync(token);

                    rows = await refundQuery
                        .OrderByDescending(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.PaymentNumber,
                            item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString(),
                            item.Invoice.LocalBusinessDate.ToString("dd/MM/yyyy") +
                                " · " + item.MethodNameSnapshot +
                                " · " + (item.Reason ?? "Refund"),
                            1,
                            item.Amount,
                            item.SalesReturnId ?? 0))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-collection-report":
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

                    var collectionQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Invoice.Branch.Code,
                            item.Invoice.Branch.Name
                        });

                    totalCount = await collectionQuery.CountAsync(token);

                    var collectionPage = await collectionQuery
                        .Select(group => new
                        {
                            group.Key.BranchId,
                            BranchCode = group.Key.Code,
                            BranchName = group.Key.Name,
                            TransactionCount = group.Count(),
                            Refunds = group
                                .Where(item =>
                                    item.Direction == InvoicePaymentDirections.Refund)
                                .Sum(item => (decimal?)item.Amount) ?? 0m,
                            Net = group.Sum(item =>
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount)
                        })
                        .OrderByDescending(item => item.Net)
                        .ThenBy(item => item.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = collectionPage
                        .Select(item => new TabularReportRowResult(
                            item.BranchId.ToString(),
                            $"{item.BranchCode} - {item.BranchName}",
                            "Succeeded collections and refunds",
                            item.TransactionCount,
                            item.Net,
                            item.Refunds))
                        .ToArray();

                    break;
                }

            case "branch-service-performance":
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

                    var branchServiceQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.Invoice.BranchId) &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.Invoice.BranchId,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await branchServiceQuery.CountAsync(token);

                    rows = await branchServiceQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.LineTotalAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.ItemCodeSnapshot}",
                            group.Key.ItemNameEnglishSnapshot,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item => item.LineTotalAmount),
                            group.Sum(item => item.TaxAmount)))
                        .ToArrayAsync(token);

                    break;
                }
            default: return null;
        }
        return new TabularCaseResult(resultBranchId, resultCurrencyCode, resultCurrencyDigits, totalCount, rows);
    }
}
