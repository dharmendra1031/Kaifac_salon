using KaifacSalon.Application.Features.Pos;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Pos;

internal sealed class PosInvoiceReader(KaifacSalonDbContext dbContext)
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;

    public async Task<PosInvoiceResult> GetAsync(
        Guid salonId,
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        var invoice = await _dbContext.SalonInvoices.AsNoTracking()
            .AsSplitQuery()
            .Include(item => item.Lines)
            .Include(item => item.Payments)
            .SingleOrDefaultAsync(item => item.Id == invoiceId && item.SalonId == salonId, cancellationToken)
            ?? throw new PosNotFoundException("POS invoice was not found.");
        return Map(invoice);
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
                item.VersionNumber))
            .ToArrayAsync(cancellationToken);

        return new PosInvoicePageResult(
            items,
            query.Page,
            query.PageSize,
            total,
            total == 0 ? 0 : (int)Math.Ceiling(total / (double)query.PageSize));
    }

    private static PosInvoiceResult Map(SalonInvoice invoice)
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
            invoice.VersionNumber);

        var lines = invoice.Lines.OrderBy(item => item.DisplayOrder).Select(item =>
            new PosSaleLineResult(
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
                item.LineTotalAmount)).ToArray();

        var payments = invoice.Payments
            .Where(item => item.Direction == InvoicePaymentDirections.Payment)
            .OrderBy(item => item.CreatedAtUtc)
            .Select(item => new PosPaymentResult(
                item.Id,
                item.PaymentNumber ?? string.Empty,
                item.MethodCodeSnapshot,
                item.MethodNameSnapshot,
                item.Amount,
                item.CashTenderedAmount,
                item.CashChangeReturnedAmount,
                item.Status)).ToArray();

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
