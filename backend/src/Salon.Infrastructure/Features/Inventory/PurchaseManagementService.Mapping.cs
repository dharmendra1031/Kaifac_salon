using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    private static SupplierDetailsResult MapSupplier(Supplier item) =>
        new(
            item.Id,
            item.Code,
            item.NameEnglish,
            item.NameArabic,
            item.ContactPerson,
            item.MobileNormalized,
            item.EmailNormalized,
            item.TaxRegistrationNumber,
            item.AddressEnglish,
            item.AddressArabic,
            item.PaymentTermsDays,
            item.Notes,
            item.IsActive,
            item.VersionNumber);

    private static PurchaseOrderSummaryResult MapPurchaseOrderSummary(PurchaseOrder item) =>
        new(
            item.Id,
            item.PurchaseOrderNumber,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.SupplierId,
            item.SupplierCodeSnapshot,
            item.SupplierNameEnglishSnapshot,
            item.Status,
            item.LocalOrderDate,
            item.ExpectedDeliveryDate,
            item.CurrencyCodeSnapshot,
            item.TotalAmount,
            item.Lines.Count,
            item.VersionNumber);

    private static PurchaseOrderDetailsResult MapPurchaseOrderDetails(PurchaseOrder item) =>
        new(
            item.Id,
            item.PurchaseOrderNumber,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.SupplierId,
            item.SupplierCodeSnapshot,
            item.SupplierNameEnglishSnapshot,
            item.SupplierNameArabicSnapshot,
            item.SupplierMobileSnapshot,
            item.SupplierTaxRegistrationSnapshot,
            item.Status,
            item.LocalOrderDate,
            item.ExpectedDeliveryDate,
            item.CurrencyCodeSnapshot,
            item.CurrencyDecimalDigitsSnapshot,
            item.TimeZoneIdSnapshot,
            item.SubtotalAmount,
            item.DiscountAmount,
            item.TaxAmount,
            item.TotalAmount,
            item.Notes,
            item.RejectionReason,
            item.CancellationReason,
            item.CloseReason,
            item.SubmittedAtUtc,
            item.ApprovedAtUtc,
            item.RejectedAtUtc,
            item.CancelledAtUtc,
            item.ClosedAtUtc,
            item.Lines
                .OrderBy(line => line.DisplayOrder)
                .Select(line => new PurchaseOrderLineResult(
                    line.Id,
                    line.ProductId,
                    line.ProductCodeSnapshot,
                    line.ProductNameEnglishSnapshot,
                    line.ProductNameArabicSnapshot,
                    line.UnitOfMeasureSnapshot,
                    line.OrderedQuantity,
                    line.ReceivedQuantity,
                    line.OrderedQuantity - line.ReceivedQuantity,
                    line.UnitCostSnapshot,
                    line.DiscountAmount,
                    line.TaxAmount,
                    line.TotalAmount,
                    line.DisplayOrder,
                    line.Notes,
                    line.VersionNumber))
                .ToArray(),
            item.StatusHistory
                .OrderBy(history => history.ChangedAtUtc)
                .Select(history => new PurchaseOrderStatusHistoryResult(
                    history.Id,
                    history.FromStatus,
                    history.ToStatus,
                    history.Reason,
                    history.ChangedAtUtc,
                    history.ChangedByUserId,
                    history.BranchIdSnapshot,
                    history.MetadataJson))
                .ToArray(),
            item.VersionNumber);

    private static PurchaseOrderStatusHistory NewPurchaseHistory(
        PurchaseOrder order,
        string? from,
        string to,
        string? reason,
        long userId) =>
        new()
        {
            SalonId = order.SalonId,
            PurchaseOrderId = order.Id,
            FromStatus = from,
            ToStatus = to,
            Reason = reason,
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = userId,
            BranchIdSnapshot = order.BranchId
        };
}
