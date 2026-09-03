using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private static void CompleteAppointment(
        SalonAppointment? appointment,
        PosScope scope,
        PosBranchRuntime runtime)
    {
        if (appointment is null)
            return;

        var previousStatus = appointment.Status;
        appointment.Status = AppointmentStatuses.Completed;
        appointment.CompletedAtUtc = DateTime.UtcNow;
        appointment.UpdatedByUserId = scope.UserId;
        foreach (var service in appointment.Services.Where(item =>
                     item.Status != AppointmentServiceStatuses.Cancelled))
        {
            service.Status = AppointmentServiceStatuses.Completed;
            service.UpdatedByUserId = scope.UserId;
        }
        appointment.StatusHistory.Add(new AppointmentStatusHistory
        {
            SalonId = scope.SalonId,
            AppointmentId = appointment.Id,
            FromStatus = previousStatus,
            ToStatus = AppointmentStatuses.Completed,
            Reason = "Completed with POS invoice.",
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = scope.UserId,
            BranchIdSnapshot = runtime.BranchId
        });
    }

    private async Task UpdateCustomerVisitAsync(
        PosCustomerSnapshot? snapshot,
        PosScope scope,
        CancellationToken cancellationToken)
    {
        if (snapshot is null)
            return;

        var customer = await _dbContext.Customers.SingleAsync(item =>
            item.Id == snapshot.Id && item.SalonId == scope.SalonId,
            cancellationToken);
        customer.LastVisitAtUtc = DateTime.UtcNow;
        customer.UpdatedByUserId = scope.UserId;
    }

    private void AddAuditAndOutbox(
        SalonInvoice invoice,
        PosScope scope,
        PosBranchRuntime runtime)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = runtime.BranchId,
            UserId = scope.UserId,
            Action = "POS_INVOICE_POSTED",
            EntityName = nameof(SalonInvoice),
            EntityId = invoice.Id.ToString(),
            MetadataJson = JsonSerializer.Serialize(new
            {
                invoice.InvoiceNumber,
                invoice.LocalBusinessDate,
                invoice.CurrencyCodeSnapshot,
                invoice.GrandTotalAmount
            })
        });
        _dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = "POS_INVOICE_POSTED",
            PayloadJson = JsonSerializer.Serialize(new
            {
                invoice.Id,
                invoice.SalonId,
                invoice.BranchId,
                invoice.InvoiceNumber,
                invoice.CustomerId,
                invoice.GrandTotalAmount,
                invoice.CurrencyCodeSnapshot
            })
        });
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
