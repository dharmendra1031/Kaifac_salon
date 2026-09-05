using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private async Task<SalonInvoice?> FindIdempotentInvoiceAsync(
        long salonId,
        string key,
        CancellationToken cancellationToken) =>
        await _dbContext.SalonInvoices.AsNoTracking().SingleOrDefaultAsync(item =>
            item.SalonId == salonId && item.CompletionIdempotencyKey == key,
            cancellationToken);

    private async Task<PosInvoiceResult> ReturnIdempotentAsync(
        SalonInvoice existing,
        string requestHash,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(existing.CompletionRequestHash, requestHash, StringComparison.Ordinal))
            throw new PosConflictException("The idempotency key was used for a different POS sale.");
        return await _invoiceReader.GetAsync(existing.SalonId, existing.Id, cancellationToken);
    }

    private async Task<SalonInvoice> CreateInvoiceAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        PosSaleInput input,
        string key,
        string requestHash,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var receiptIdentity = await _dbContext.Branches.AsNoTracking()
            .Where(branch => branch.Id == runtime.BranchId && branch.SalonId == scope.SalonId)
            .Select(branch => new
            {
                SalonName = branch.Salon.Name,
                BranchCode = branch.Code,
                BranchName = branch.Name,
                branch.Phone,
                branch.Email,
                branch.AddressLine1,
                branch.AddressLine2,
                branch.Locality,
                branch.AdministrativeArea,
                branch.PostalCode
            })
            .SingleAsync(cancellationToken);
        var cashierName = await _dbContext.AppUsers.AsNoTracking()
            .Where(user => user.Id == scope.UserId && user.SalonId == scope.SalonId)
            .Select(user => user.FullName)
            .SingleAsync(cancellationToken);

        var invoice = new SalonInvoice
        {
            SalonId = scope.SalonId,
            BranchId = runtime.BranchId,
            PosNo = runtime.PosNo,
            AppointmentId = sale.Appointment?.Id,
            CustomerId = sale.Customer?.Id,
            InvoiceNumber = await _numberService.AllocateAsync(
                scope,
                runtime,
                "INVOICE",
                "INV",
                cancellationToken,
                runtime.PosNo),
            Source = sale.Appointment is null ? InvoiceSources.Pos : InvoiceSources.Appointment,
            CompletionIdempotencyKey = key,
            CompletionRequestHash = requestHash,
            CountryCodeSnapshot = runtime.CountryCode,
            CurrencyCodeSnapshot = runtime.CurrencyCode,
            CurrencyDecimalDigitsSnapshot = runtime.CurrencyDecimalDigits,
            TimeZoneIdSnapshot = runtime.TimeZoneId,
            CashierNameSnapshot = cashierName,
            SalonNameSnapshot = receiptIdentity.SalonName,
            BranchCodeSnapshot = receiptIdentity.BranchCode,
            BranchNameSnapshot = receiptIdentity.BranchName,
            BranchPhoneSnapshot = receiptIdentity.Phone,
            BranchEmailSnapshot = receiptIdentity.Email,
            BranchAddressLine1Snapshot = receiptIdentity.AddressLine1,
            BranchAddressLine2Snapshot = receiptIdentity.AddressLine2,
            BranchLocalitySnapshot = receiptIdentity.Locality,
            BranchAdministrativeAreaSnapshot = receiptIdentity.AdministrativeArea,
            BranchPostalCodeSnapshot = receiptIdentity.PostalCode,
            CustomerCodeSnapshot = sale.Customer?.Code,
            CustomerNameSnapshot = sale.Customer?.Name,
            CustomerMobileSnapshot = sale.Customer?.Mobile,
            GuestName = sale.GuestName,
            GuestMobileNormalized = sale.GuestMobile,
            LocalBusinessDate = sale.LocalBusinessDate,
            Status = InvoiceStatuses.Posted,
            SettlementStatus = InvoiceSettlementStatuses.Paid,
            GrossAmount = sale.GrossAmount,
            LineAdjustmentAmount = sale.LineAdjustmentAmount,
            InvoiceAdjustmentAmount = sale.InvoiceAdjustmentAmount,
            TaxableAmount = sale.TaxableAmount,
            TaxAmount = sale.TaxAmount,
            RoundingAmount = sale.RoundingAmount,
            GrandTotalAmount = sale.GrandTotalAmount,
            PaidAmount = sale.GrandTotalAmount,
            RefundedAmount = 0,
            BalanceDueAmount = 0,
            Notes = NormalizeOptional(input.Notes),
            PostedAtUtc = now,
            CreatedByUserId = scope.UserId
        };
        invoice.StatusHistory.Add(new InvoiceStatusHistory
        {
            SalonId = scope.SalonId,
            BranchId = runtime.BranchId,
            InvoiceId = invoice.Id,
            EventType = InvoiceStatusEventTypes.Commercial,
            FromStatus = null,
            ToStatus = InvoiceStatuses.Posted,
            Reason = "Manual POS sale completed.",
            ChangedAtUtc = now,
            ChangedByUserId = scope.UserId
        });
        invoice.StatusHistory.Add(new InvoiceStatusHistory
        {
            SalonId = scope.SalonId,
            BranchId = runtime.BranchId,
            InvoiceId = invoice.Id,
            EventType = InvoiceStatusEventTypes.Settlement,
            FromStatus = null,
            ToStatus = InvoiceSettlementStatuses.Paid,
            Reason = "POS sale fully settled.",
            ChangedAtUtc = now,
            ChangedByUserId = scope.UserId
        });
        return invoice;
    }
}
