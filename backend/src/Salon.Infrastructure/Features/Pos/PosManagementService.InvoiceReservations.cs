using System.Data;
using System.Text.Json;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private static string InvoiceReservationScope(long salonId) => $"POS_INVOICE_NUMBER:{salonId}";

    public async Task<PosInvoiceNumberReservationResult> ReserveInvoiceNumberAsync(
        ReservePosInvoiceNumberCommand command,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(command);
        var key = command.IdempotencyKey.Trim();
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureSaleCreatable(access, command.BranchId);

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, cancellationToken);

                var posted = await FindIdempotentInvoiceAsync(scope.SalonId, key, cancellationToken);
                if (posted is not null)
                {
                    if (posted.BranchId != command.BranchId || posted.CreatedByUserId != scope.UserId)
                        throw new PosConflictException("This invoice number belongs to another POS draft.");
                    await transaction.CommitAsync(cancellationToken);
                    return new PosInvoiceNumberReservationResult(posted.InvoiceNumber!);
                }

                var existing = await FindInvoiceReservationAsync(scope.SalonId, key, cancellationToken);
                if (existing is not null)
                {
                    var number = ReadReservedInvoiceNumber(existing, scope, command.BranchId);
                    await transaction.CommitAsync(cancellationToken);
                    return new PosInvoiceNumberReservationResult(number);
                }

                var runtime = await _runtimeResolver.ResolveAsync(
                    scope.SalonId, command.BranchId, cancellationToken);
                var invoiceNumber = await _numberService.AllocateAsync(
                    scope, runtime, "INVOICE", "INV", cancellationToken, runtime.PosNo);
                _dbContext.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    Scope = InvoiceReservationScope(scope.SalonId),
                    IdempotencyKey = key,
                    RequestHash = Hash($"{scope.UserId}:{runtime.BranchId}"),
                    ResponseStatusCode = 200,
                    ResponseBodyJson = JsonSerializer.Serialize(invoiceNumber),
                    // The committed number stays bound to this key after a draft is abandoned.
                    ExpiresAtUtc = DateTime.MaxValue
                });
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new PosInvoiceNumberReservationResult(invoiceNumber);
            });
        }
        catch (DbUpdateException)
        {
            _dbContext.ChangeTracker.Clear();
            var existing = await FindInvoiceReservationAsync(scope.SalonId, key, cancellationToken);
            if (existing is null)
                throw new PosConflictException("The invoice number could not be reserved. Please retry.");
            return new PosInvoiceNumberReservationResult(
                ReadReservedInvoiceNumber(existing, scope, command.BranchId));
        }
    }

    private Task<IdempotencyRecord?> FindInvoiceReservationAsync(
        long salonId, string key, CancellationToken cancellationToken) =>
        _dbContext.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Scope == InvoiceReservationScope(salonId) && item.IdempotencyKey == key,
            cancellationToken);

    private static string ReadReservedInvoiceNumber(
        IdempotencyRecord reservation, PosScope scope, long branchId)
    {
        if (reservation.RequestHash != Hash($"{scope.UserId}:{branchId}"))
            throw new PosConflictException("This invoice number belongs to another POS draft.");
        var number = JsonSerializer.Deserialize<string>(reservation.ResponseBodyJson ?? "null");
        if (string.IsNullOrWhiteSpace(number))
            throw new PosConflictException("The reserved invoice number is unavailable.");
        return number;
    }
}
