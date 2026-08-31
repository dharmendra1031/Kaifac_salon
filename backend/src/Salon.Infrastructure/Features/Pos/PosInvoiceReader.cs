using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed class PosInvoiceReader(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    public async Task<PosInvoiceResult> GetAsync(
        Guid salonId,
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        var invoice = await _dbContext.SalonInvoices.AsNoTracking()
            .AsSplitQuery()
            .Include(item => item.Lines)
                .ThenInclude(line => line.ReturnLines)
                    .ThenInclude(returnLine => returnLine.SalesReturn)
            .Include(item => item.Payments)
                .ThenInclude(payment => payment.Refunds)
            .SingleOrDefaultAsync(item => item.Id == invoiceId && item.SalonId == salonId, cancellationToken)
            ?? throw new PosNotFoundException("POS invoice was not found.");

        // Reprint par current operator nahi, invoice banane wale user ka naam chahiye.
        var cashierName = invoice.CashierNameSnapshot;
        if (string.IsNullOrWhiteSpace(cashierName))
        {
            cashierName = await _dbContext.AppUsers.AsNoTracking()
                .Where(user => user.Id == invoice.CreatedByUserId && user.SalonId == salonId)
                .Select(user => user.FullName)
                .SingleOrDefaultAsync(cancellationToken);
        }

        return Map(invoice, cashierName);
    }

    public async Task<PosInvoicePageResult> GetPageAsync(
        Guid salonId,
        IReadOnlySet<Guid> readableBranchIds,
        PosInvoiceListQuery query,
        CancellationToken cancellationToken)
    {
        var invoices = _dbContext.SalonInvoices.AsNoTracking()
            .Where(item => item.SalonId == salonId &&
                           item.Status != InvoiceStatuses.Draft &&
                           readableBranchIds.Contains(item.BranchId) &&
                           item.LocalBusinessDate >= query.From &&
                           item.LocalBusinessDate <= query.To);

        if (query.BranchId is Guid branchId) invoices = invoices.Where(item => item.BranchId == branchId);
        var search = NormalizeOptional(query.Search);
        if (search is not null)
        {
            invoices = invoices.Where(item =>
                (item.InvoiceNumber != null && item.InvoiceNumber.Contains(search)) ||
                (item.CustomerCodeSnapshot != null && item.CustomerCodeSnapshot.Contains(search)) ||
                (item.CustomerNameSnapshot != null && item.CustomerNameSnapshot.Contains(search)) ||
                (item.CustomerMobileSnapshot != null && item.CustomerMobileSnapshot.Contains(search)) ||
                (item.GuestName != null && item.GuestName.Contains(search)) ||
                (item.GuestMobileNormalized != null && item.GuestMobileNormalized.Contains(search)));
        }

        var total = await invoices.CountAsync(cancellationToken);
        var items = await invoices
            .OrderByDescending(item => item.LocalBusinessDate)
            .ThenByDescending(item => item.PostedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(item => new PosInvoiceSummaryResult(
                item.Id,
                item.InvoiceNumber!,
                item.BranchId,
                item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in",
                item.LocalBusinessDate,
                item.Status,
                item.SettlementStatus,
                item.GrandTotalAmount,
                item.RefundedAmount,
                item.CurrencyCodeSnapshot,
                item.VersionNumber,
                item.CashierNameSnapshot,
                item.SalonNameSnapshot,
                item.BranchCodeSnapshot,
                item.BranchNameSnapshot,
                item.BranchPhoneSnapshot,
                item.BranchEmailSnapshot,
                item.BranchAddressLine1Snapshot,
                item.BranchAddressLine2Snapshot,
                item.BranchLocalitySnapshot,
                item.BranchAdministrativeAreaSnapshot,
                item.BranchPostalCodeSnapshot))
            .ToArrayAsync(cancellationToken);

        return new PosInvoicePageResult(
            items,
            query.Page,
            query.PageSize,
            total,
            total == 0 ? 0 : (int)Math.Ceiling(total / (double)query.PageSize));
    }

    private static PosInvoiceResult Map(SalonInvoice invoice, string? cashierName)
    {
        var summary = new PosInvoiceSummaryResult(
            invoice.Id,
            invoice.InvoiceNumber ?? string.Empty,
            invoice.BranchId,
            invoice.CustomerNameSnapshot ?? invoice.GuestName ?? "Walk-in",
            invoice.LocalBusinessDate,
            invoice.Status,
            invoice.SettlementStatus,
            invoice.GrandTotalAmount,
            invoice.RefundedAmount,
            invoice.CurrencyCodeSnapshot,
            invoice.VersionNumber,
            cashierName,
            invoice.SalonNameSnapshot,
            invoice.BranchCodeSnapshot,
            invoice.BranchNameSnapshot,
            invoice.BranchPhoneSnapshot,
            invoice.BranchEmailSnapshot,
            invoice.BranchAddressLine1Snapshot,
            invoice.BranchAddressLine2Snapshot,
            invoice.BranchLocalitySnapshot,
            invoice.BranchAdministrativeAreaSnapshot,
            invoice.BranchPostalCodeSnapshot);

        var lines = invoice.Lines.OrderBy(item => item.DisplayOrder).Select(item =>
        {
            var postedReturns = item.ReturnLines
                .Where(returnLine => returnLine.SalesReturn.Status == SalesReturnStatuses.Posted)
                .ToArray();
            var returnedQuantity = postedReturns.Sum(returnLine => returnLine.ReturnedQuantity);
            var returnedAmount = postedReturns.Sum(returnLine => returnLine.ReturnTotalAmount);
            var returnableQuantity = Math.Max(0m, item.Quantity - returnedQuantity);
            var returnableAmount = Math.Max(0m, item.LineTotalAmount - returnedAmount);

            return new PosSaleLineResult(
                item.Id,
                item.DisplayOrder,
                item.LineType,
                ResolveItemId(item),
                item.ItemCodeSnapshot,
                item.ItemNameEnglishSnapshot,
                item.ItemNameArabicSnapshot,
                item.Quantity,
                item.ChargedUnitPriceSnapshot,
                item.GrossAmount,
                item.LineAdjustmentAmount + item.AllocatedInvoiceAdjustmentAmount,
                item.TaxAmount,
                item.LineTotalAmount,
                returnedQuantity,
                returnableQuantity,
                returnedAmount,
                returnableAmount);
        }).ToArray();

        var payments = invoice.Payments
            .Where(item => item.Direction == InvoicePaymentDirections.Payment)
            .OrderBy(item => item.CreatedAtUtc)
            .Select(item =>
            {
                var refundedAmount = item.Refunds
                    .Where(refund => refund.Direction == InvoicePaymentDirections.Refund &&
                                     refund.Status == InvoicePaymentStatuses.Succeeded)
                    .Sum(refund => refund.Amount);
                var refundableAmount = Math.Max(0m, item.Amount - refundedAmount);

                return new PosPaymentResult(
                    item.Id,
                    item.PaymentNumber ?? string.Empty,
                    item.MethodCodeSnapshot,
                    item.MethodNameSnapshot,
                    item.Amount,
                    item.CashTenderedAmount,
                    item.CashChangeReturnedAmount,
                    item.Status,
                    item.SalonPaymentMethodId,
                    refundedAmount,
                    refundableAmount);
            }).ToArray();

        var totals = new PosSaleTotalsResult(
            invoice.GrossAmount,
            invoice.LineAdjustmentAmount + invoice.InvoiceAdjustmentAmount,
            invoice.TaxableAmount,
            invoice.TaxAmount,
            invoice.RoundingAmount,
            invoice.GrandTotalAmount,
            invoice.CurrencyCodeSnapshot,
            invoice.CurrencyDecimalDigitsSnapshot);

        return new PosInvoiceResult(summary, lines, payments, totals);
    }

    private static Guid ResolveItemId(InvoiceLine line) => line.LineType switch
    {
        InvoiceLineTypes.Service => line.ServiceId!.Value,
        InvoiceLineTypes.Product => line.ProductId!.Value,
        InvoiceLineTypes.Membership => line.MembershipPlanId!.Value,
        InvoiceLineTypes.Package => line.ServicePackageId!.Value,
        _ => Guid.Empty
    };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
