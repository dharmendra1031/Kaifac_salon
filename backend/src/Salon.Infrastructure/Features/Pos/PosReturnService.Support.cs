using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosReturnService
{
    private async Task<SalonInvoice> LoadInvoiceAsync(
        long salonId,
        long invoiceId,
        CancellationToken cancellationToken) =>
        await _dbContext.SalonInvoices
            .AsSplitQuery()
            .Include(item => item.Lines)
            .Include(item => item.Payments)
                .ThenInclude(payment => payment.Refunds)
            .Include(item => item.Returns)
                .ThenInclude(item => item.Lines)
            .Include(item => item.Adjustments)
            .SingleOrDefaultAsync(
                item => item.Id == invoiceId && item.SalonId == salonId,
                cancellationToken)
            ?? throw new PosNotFoundException("POS invoice was not found.");

    private static void EnsureReturnable(SalonInvoice invoice)
    {
        if (invoice.Status != InvoiceStatuses.Posted)
            throw new PosConflictException("Only a posted POS invoice can be returned.");
        if (invoice.GrandTotalAmount <= 0 || invoice.RefundedAmount >= invoice.PaidAmount)
            throw new PosConflictException("The POS invoice has no refundable value.");
        if (invoice.Adjustments.Any(item => item.AdjustmentType != InvoiceAdjustmentTypes.ManualDiscount))
        {
            throw new PosConflictException(
                "This invoice uses benefits that require a dedicated benefit-return policy.");
        }
    }

    private void UpdateInvoiceForRefund(
        SalonInvoice invoice,
        SalesReturn postedReturn,
        PosScope scope)
    {
        var previous = invoice.SettlementStatus;
        invoice.RefundedAmount += postedReturn.ReturnTotalAmount;
        invoice.SettlementStatus = invoice.RefundedAmount == invoice.PaidAmount
            ? InvoiceSettlementStatuses.Refunded
            : InvoiceSettlementStatuses.PartiallyRefunded;
        invoice.UpdatedByUserId = scope.UserId;
        if (previous != invoice.SettlementStatus)
        {
            AppendInvoiceStatusHistory(
                invoice,
                scope,
                InvoiceStatusEventTypes.Settlement,
                previous,
                invoice.SettlementStatus,
                postedReturn.Reason);
        }
    }

    private async Task RecalculateLastVisitAsync(
        SalonInvoice invoice,
        PosScope scope,
        CancellationToken cancellationToken)
    {
        if (invoice.CustomerId is null ||
            (invoice.Status != InvoiceStatuses.Voided &&
             invoice.RefundedAmount != invoice.PaidAmount))
        {
            return;
        }

        var customer = await _dbContext.Customers.SingleAsync(item =>
            item.Id == invoice.CustomerId && item.SalonId == scope.SalonId,
            cancellationToken);
        customer.LastVisitAtUtc = await _dbContext.SalonInvoices.AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.CustomerId == invoice.CustomerId &&
                item.Id != invoice.Id &&
                item.Status == InvoiceStatuses.Posted &&
                item.SettlementStatus != InvoiceSettlementStatuses.Refunded)
            .MaxAsync(item => (DateTime?)item.PostedAtUtc, cancellationToken);
        customer.UpdatedByUserId = scope.UserId;
    }

    private void AddAuditAndOutbox(
        string action,
        SalonInvoice invoice,
        long entityId,
        PosScope scope)
    {
        var payload = JsonSerializer.Serialize(new
        {
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.Status,
            invoice.SettlementStatus,
            invoice.RefundedAmount
        });
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = invoice.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = nameof(SalonInvoice),
            EntityId = entityId.ToString(),
            MetadataJson = payload
        });
        _dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = action,
            PayloadJson = payload
        });
    }

    private async Task<PosInvoiceResult> ReturnIdempotentAsync(
        SalesReturn existing,
        string requestHash,
        PosAccessSnapshot access,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            throw new PosConflictException("The idempotency key was used for a different POS return.");
        PosAccessService.EnsureRefundable(access, existing.BranchId);
        return await _invoiceReader.GetAsync(existing.SalonId, existing.InvoiceId, cancellationToken);
    }

    private async Task<PosInvoiceResult> VoidIdempotentAsync(
        IdempotencyRecord existing,
        string requestHash,
        PosScope scope,
        PosAccessSnapshot access,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            throw new PosConflictException("The idempotency key was used for a different POS void.");
        if (string.IsNullOrWhiteSpace(existing.ResponseBodyJson))
            throw new PosConflictException("The stored POS void response is unavailable.");

        long invoiceId;
        try
        {
            invoiceId = JsonSerializer.Deserialize<long>(existing.ResponseBodyJson);
        }
        catch (JsonException)
        {
            throw new PosConflictException("The stored POS void response is invalid.");
        }

        var result = await _invoiceReader.GetAsync(scope.SalonId, invoiceId, cancellationToken);
        PosAccessService.EnsureVoidable(access, result.Invoice.BranchId);
        return result;
    }

    private void AppendInvoiceStatusHistory(
        SalonInvoice invoice,
        PosScope scope,
        string eventType,
        string from,
        string to,
        string reason)
    {
        var history = new InvoiceStatusHistory
        {
            SalonId = scope.SalonId,
            BranchId = invoice.BranchId,
            InvoiceId = invoice.Id,
            EventType = eventType,
            FromStatus = from,
            ToStatus = to,
            Reason = reason.Trim(),
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = scope.UserId
        };
        _dbContext.InvoiceStatusHistory.Add(history);
        invoice.StatusHistory.Add(history);
    }

    private static string Hash<T>(T value)
    {
        var json = value is string text ? text : JsonSerializer.Serialize(value);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PosValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });
}
