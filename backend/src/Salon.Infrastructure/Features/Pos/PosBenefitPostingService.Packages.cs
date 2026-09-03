using System.Security.Cryptography;
using System.Text;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosBenefitPostingService
{
    private async Task PostPackagesAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        IReadOnlyCollection<(PricedPosLine line, int index)> packageLines,
        CancellationToken cancellationToken)
    {
        if (packageLines.Count == 0)
            return;

        var customer = sale.Customer!;
        var packageIds = packageLines
            .Select(item => item.line.ItemId)
            .Distinct()
            .ToArray();
        var packages = await _dbContext.ServicePackages
            .Include(item => item.Items.Where(packageItem =>
                packageItem.IsActive && packageItem.DeletedAtUtc == null))
            .Where(item =>
                item.SalonId == scope.SalonId &&
                packageIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        var stagedPackages = new List<(CustomerPackage Purchased, ServicePackage Definition, InvoiceLine InvoiceLine)>();

        foreach (var (pricedLine, index) in packageLines)
        {
            if (!packages.TryGetValue(pricedLine.ItemId, out var package) || package.Items.Count == 0)
            {
                throw new PosConflictException(
                    "Service package changed while the sale was being completed.");
            }

            var invoiceLine = invoiceLines[index];
            var purchasedPackage = new CustomerPackage
            {
                SalonId = scope.SalonId,
                CustomerId = customer.Id,
                ServicePackageId = package.Id,
                PurchaseBranchId = runtime.BranchId,
                PurchaseInvoiceId = invoice.Id,
                PurchaseInvoiceLineId = invoiceLine.Id,
                PurchaseInvoiceLineType = InvoiceLineTypes.Package,
                PackageCodeSnapshot = package.Code,
                PackageNameEnglishSnapshot = package.NameEnglish,
                PackageNameArabicSnapshot = package.NameArabic,
                PackagePriceSnapshot = pricedLine.CatalogUnitPrice,
                PurchasedPrice = pricedLine.TotalAmount,
                PurchaseDate = sale.LocalBusinessDate,
                StartDate = sale.LocalBusinessDate,
                ExpiryDate = sale.LocalBusinessDate.AddDays(package.ValidityDays - 1),
                Status = CustomerPackageStatuses.Active,
                CreatedByUserId = scope.UserId
            };

            foreach (var item in package.Items.OrderBy(item => item.DisplayOrder))
            {
                var allowed = (decimal)item.AllowedQuantity;
                purchasedPackage.Balances.Add(new CustomerPackageBalance
                {
                    SalonId = scope.SalonId,
                    CustomerPackageId = purchasedPackage.Id,
                    ServicePackageId = package.Id,
                    ServicePackageItemId = item.Id,
                    ServiceId = item.ServiceId,
                    AllowedQuantitySnapshot = allowed,
                    ConsumedQuantity = 0,
                    ExpiredQuantity = 0,
                    CancelledQuantity = 0,
                    RemainingQuantity = allowed,
                    LastTransactionAtUtc = DateTime.UtcNow,
                    CreatedByUserId = scope.UserId
                });
            }

            _dbContext.CustomerPackages.Add(purchasedPackage);
            stagedPackages.Add((purchasedPackage, package, invoiceLine));
        }

        // Usage transaction CustomerPackageId aur CustomerPackageBalanceId dono generated
        // BIGINT FKs hain. Package + balances ko pehle save kiye bina scalar IDs 0 rehte hain.
        await _dbContext.SaveChangesAsync(cancellationToken);

        foreach (var staged in stagedPackages)
        {
            foreach (var item in staged.Definition.Items.OrderBy(item => item.DisplayOrder))
            {
                var balance = staged.Purchased.Balances.Single(current =>
                    current.ServicePackageItemId == item.Id);
                var allowed = balance.AllowedQuantitySnapshot;
                staged.Purchased.UsageTransactions.Add(new CustomerPackageUsageTransaction
                {
                    SalonId = scope.SalonId,
                    CustomerPackageId = staged.Purchased.Id,
                    CustomerPackageBalanceId = balance.Id,
                    BranchId = runtime.BranchId,
                    CustomerId = customer.Id,
                    ServiceId = item.ServiceId,
                    InvoiceId = invoice.Id,
                    InvoiceLineId = staged.InvoiceLine.Id,
                    InvoiceLineType = InvoiceLineTypes.Package,
                    InvoiceLineItemReferenceId = staged.Purchased.ServicePackageId,
                    TransactionType = CustomerPackageUsageTypes.Opening,
                    QuantityDelta = allowed,
                    BalanceBefore = 0,
                    BalanceAfter = allowed,
                    IdempotencyKey = HashBenefit(
                        $"{invoice.CompletionIdempotencyKey}|PACKAGE|{item.Id}"),
                    RequestHash = HashBenefit(
                        $"{invoice.Id}|{staged.InvoiceLine.Id}|{item.Id}|{allowed}"),
                    OccurredAtUtc = DateTime.UtcNow,
                    Reason = "Package purchased through POS.",
                    CreatedByUserId = scope.UserId
                });
            }
        }
    }

    private static string HashBenefit(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
