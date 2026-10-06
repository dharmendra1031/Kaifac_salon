using Salon.Application.Features.Pos;
using System.Text.Json;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private static string InvoiceReservationScope(long salonId) => $"POS_INVOICE_NUMBER:{salonId}";

    // Compatibility only: older held bills may already have a committed reservation.
    // New POS sales never create reservations; completion consumes a legacy number when present.
    private Task<IdempotencyRecord?> FindInvoiceReservationAsync(
        long salonId,
        string key,
        CancellationToken cancellationToken) =>
        _dbContext.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Scope == InvoiceReservationScope(salonId) && item.IdempotencyKey == key,
            cancellationToken);

    private static string ReadReservedInvoiceNumber(
        IdempotencyRecord reservation,
        PosScope scope,
        long branchId)
    {
        if (reservation.RequestHash != Hash($"{scope.UserId}:{branchId}"))
            throw new PosConflictException("This invoice number belongs to another POS draft.");

        var number = JsonSerializer.Deserialize<string>(reservation.ResponseBodyJson ?? "null");
        if (string.IsNullOrWhiteSpace(number))
            throw new PosConflictException("The reserved invoice number is unavailable.");

        return number;
    }
}
