using System.Data;
using System.Text.Json;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private const string HeldBillCreateIdempotencyScope = "POS_HELD_BILL_CREATE";

    public async Task<int> DiscardActiveBranchHeldBillsAsync(long branchId, CancellationToken cancellationToken = default)
    {
        var (scope, access) = await GetAccessAsync(cancellationToken);
        if (scope.CurrentBranchId != branchId)
            throw new PosNotFoundException("The selected branch is not the active POS branch.");
        PosAccessService.EnsureVoidable(access, branchId);
        PosAccessService.EnsureSaleCreatable(access, branchId);

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var activeBills = await _dbContext.Set<PosHeldBill>()
                .Where(item => item.SalonId == scope.SalonId &&
                               item.BranchId == branchId &&
                               item.Status == PosHeldBillStatuses.Active)
                .ToArrayAsync(cancellationToken);

            foreach (var bill in activeBills)
            {
                bill.Status = PosHeldBillStatuses.Discarded;
                bill.DiscardedAtUtc = DateTime.UtcNow;
                bill.DiscardedByUserId = scope.UserId;
                bill.UpdatedByUserId = scope.UserId;
                AddHeldBillAudit("POS_HELD_BILL_DISCARDED", bill, scope);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return activeBills.Length;
        });
    }

    public async Task<IReadOnlyCollection<PosHeldBillSummaryResult>> GetHeldBillsAsync(
        long branchId,
        CancellationToken cancellationToken = default)
    {
        if (branchId <= 0)
            throw Validation("branchId", "A valid branch ID is required.");

        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureReadable(access, branchId);

        var heldBills = await _dbContext.Set<PosHeldBill>()
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == branchId &&
                item.Status == PosHeldBillStatuses.Active)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .Take(25)
            .ToArrayAsync(cancellationToken);
        var previews = await BuildHeldBillPreviewsAsync(scope.SalonId, branchId, heldBills, cancellationToken);
        return heldBills.Select(item => new PosHeldBillSummaryResult(
                item.Id,
                item.BranchId,
                item.Label,
                item.ItemCount,
                item.GuestNameSnapshot,
                item.GuestMobileSnapshot,
                item.CreatedAtUtc,
                item.CreatedByUserId,
                item.VersionNumber,
                previews[item.Id])).ToArray();
    }

    public async Task<PosHeldBillResult> CreateHeldBillAsync(
        CreatePosHeldBillCommand command,
        CancellationToken cancellationToken = default)
    {
        var metadata = PosHeldBillValidators.ValidateAndThrow(command);
        var key = command.IdempotencyKey.Trim();
        var requestHash = Hash(new
        {
            command.BranchId,
            Label = command.Label.Trim(),
            command.SchemaVersion,
            Draft = command.Draft.GetRawText(),
            Context = JsonOrNull(command.Context)
        });
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureSaleCreatable(access, command.BranchId);
        var idempotencyScope = $"{HeldBillCreateIdempotencyScope}:{scope.SalonId}";

        var replay = await TryReplayHeldBillCreateAsync(
            idempotencyScope,
            key,
            requestHash,
            cancellationToken);
        if (replay is not null) return replay;

        try
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

                var existing = await _dbContext.IdempotencyRecords.SingleOrDefaultAsync(item =>
                    item.Scope == idempotencyScope &&
                    item.IdempotencyKey == key,
                    cancellationToken);
                if (existing is not null)
                {
                    var existingResult = ReplayHeldBillCreate(existing, requestHash);
                    await transaction.CommitAsync(cancellationToken);
                    return existingResult;
                }

                var activeCount = await _dbContext.Set<PosHeldBill>().CountAsync(item =>
                    item.SalonId == scope.SalonId &&
                    item.BranchId == command.BranchId &&
                    item.Status == PosHeldBillStatuses.Active,
                    cancellationToken);
                if (activeCount >= 25)
                    throw new PosConflictException("A maximum of 25 active held bills is allowed per branch.");

                var heldBill = new PosHeldBill
                {
                    SalonId = scope.SalonId,
                    BranchId = command.BranchId,
                    Label = command.Label.Trim(),
                    SchemaVersion = command.SchemaVersion,
                    DraftJson = command.Draft.GetRawText(),
                    ContextJson = JsonOrNull(command.Context),
                    ItemCount = metadata.ItemCount,
                    GuestNameSnapshot = metadata.GuestName,
                    GuestMobileSnapshot = metadata.GuestMobile,
                    Status = PosHeldBillStatuses.Active,
                    CreatedByUserId = scope.UserId
                };
                var idempotency = new IdempotencyRecord
                {
                    Scope = idempotencyScope,
                    IdempotencyKey = key,
                    RequestHash = requestHash,
                    ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                };

                _dbContext.Set<PosHeldBill>().Add(heldBill);
                _dbContext.IdempotencyRecords.Add(idempotency);
                await _dbContext.SaveChangesAsync(cancellationToken);

                AddHeldBillAudit("POS_HELD_BILL_CREATED", heldBill, scope);
                var previews = await BuildHeldBillPreviewsAsync(scope.SalonId, command.BranchId, [heldBill], cancellationToken);
                var result = MapHeldBill(heldBill, previews[heldBill.Id]);
                idempotency.ResponseStatusCode = 201;
                idempotency.ResponseBodyJson = JsonSerializer.Serialize(result);
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            });
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            _dbContext.ChangeTracker.Clear();
            replay = await TryReplayHeldBillCreateAsync(
                idempotencyScope,
                key,
                requestHash,
                cancellationToken);
            if (replay is not null) return replay;
            throw new PosConflictException("The held bill create request is already being processed.");
        }
    }

    public async Task<PosHeldBillResult> UpdateHeldBillAsync(
        UpdatePosHeldBillCommand command,
        CancellationToken cancellationToken = default)
    {
        var metadata = PosHeldBillValidators.ValidateAndThrow(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureSaleCreatable(access, command.BranchId);

        var heldBill = await _dbContext.Set<PosHeldBill>().SingleOrDefaultAsync(item =>
            item.Id == command.Id &&
            item.SalonId == scope.SalonId &&
            item.BranchId == command.BranchId,
            cancellationToken)
            ?? throw new PosNotFoundException("POS held bill was not found.");

        if (heldBill.Status != PosHeldBillStatuses.Active)
            throw new PosConflictException("Only an active held bill can be updated.");
        if (heldBill.VersionNumber != command.VersionNumber)
            throw new PosConcurrencyException();

        heldBill.Label = command.Label.Trim();
        heldBill.SchemaVersion = command.SchemaVersion;
        heldBill.DraftJson = command.Draft.GetRawText();
        heldBill.ContextJson = JsonOrNull(command.Context);
        heldBill.ItemCount = metadata.ItemCount;
        heldBill.GuestNameSnapshot = metadata.GuestName;
        heldBill.GuestMobileSnapshot = metadata.GuestMobile;
        heldBill.UpdatedByUserId = scope.UserId;
        AddHeldBillAudit("POS_HELD_BILL_UPDATED", heldBill, scope);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PosConcurrencyException();
        }
        var previews = await BuildHeldBillPreviewsAsync(scope.SalonId, command.BranchId, [heldBill], cancellationToken);
        return MapHeldBill(heldBill, previews[heldBill.Id]);
    }

    public async Task<PosHeldBillResult> RestoreHeldBillAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw Validation("id", "A valid held bill ID is required.");

        var (scope, access) = await GetAccessAsync(cancellationToken);
        var heldBill = await _dbContext.Set<PosHeldBill>()
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.SalonId == scope.SalonId, cancellationToken)
            ?? throw new PosNotFoundException("POS held bill was not found.");

        PosAccessService.EnsureSaleCreatable(access, heldBill.BranchId);
        if (heldBill.Status != PosHeldBillStatuses.Active)
            throw new PosConflictException("This held bill is no longer active.");
        if (heldBill.SchemaVersion != PosHeldBillValidators.CurrentSchemaVersion)
            throw new PosConflictException("This held bill uses an unsupported checkout schema.");

        var previews = await BuildHeldBillPreviewsAsync(scope.SalonId, heldBill.BranchId, [heldBill], cancellationToken);
        var result = MapHeldBill(heldBill, previews[heldBill.Id]);
        PosHeldBillValidators.ValidateAndThrow(new UpdatePosHeldBillCommand(
            heldBill.Id,
            heldBill.BranchId,
            Math.Max(heldBill.VersionNumber, 1),
            heldBill.Label,
            heldBill.SchemaVersion,
            result.Draft,
            result.Context));

        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = heldBill.BranchId,
            UserId = scope.UserId,
            Action = "POS_HELD_BILL_RESTORED",
            EntityName = nameof(PosHeldBill),
            EntityId = heldBill.Id.ToString(),
            MetadataJson = JsonSerializer.Serialize(new { heldBill.Label, heldBill.ItemCount })
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task DiscardHeldBillAsync(
        DiscardPosHeldBillCommand command,
        CancellationToken cancellationToken = default)
    {
        PosHeldBillValidators.ValidateAndThrow(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        var heldBill = await _dbContext.Set<PosHeldBill>().SingleOrDefaultAsync(item =>
            item.Id == command.Id && item.SalonId == scope.SalonId,
            cancellationToken)
            ?? throw new PosNotFoundException("POS held bill was not found.");

        PosAccessService.EnsureSaleCreatable(access, heldBill.BranchId);
        if (heldBill.Status != PosHeldBillStatuses.Active)
            throw new PosConflictException("This held bill is no longer active.");
        if (heldBill.VersionNumber != command.VersionNumber)
            throw new PosConcurrencyException();

        heldBill.Status = PosHeldBillStatuses.Discarded;
        heldBill.DiscardedAtUtc = DateTime.UtcNow;
        heldBill.DiscardedByUserId = scope.UserId;
        heldBill.UpdatedByUserId = scope.UserId;
        AddHeldBillAudit("POS_HELD_BILL_DISCARDED", heldBill, scope);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PosConcurrencyException();
        }
    }

    private async Task<PosHeldBill?> LoadHeldBillForCompletionAsync(
        PosScope scope,
        long branchId,
        long? heldBillId,
        long? heldBillVersionNumber,
        CancellationToken cancellationToken)
    {
        if (heldBillId is null && heldBillVersionNumber is null)
            return null;
        if (heldBillId is null || heldBillId <= 0 || heldBillVersionNumber is null || heldBillVersionNumber < 1)
            throw Validation("heldBillId", "Held bill ID and version must be supplied together.");

        var heldBill = await _dbContext.Set<PosHeldBill>().SingleOrDefaultAsync(item =>
            item.Id == heldBillId.Value &&
            item.SalonId == scope.SalonId,
            cancellationToken)
            ?? throw new PosNotFoundException("POS held bill was not found.");

        if (heldBill.BranchId != branchId)
            throw new PosConflictException("The held bill belongs to a different POS branch.");
        if (heldBill.Status != PosHeldBillStatuses.Active)
            throw new PosConflictException("This held bill has already been consumed or discarded.");
        if (heldBill.SchemaVersion != PosHeldBillValidators.CurrentSchemaVersion)
            throw new PosConflictException("This held bill uses an unsupported checkout schema.");
        if (heldBill.VersionNumber != heldBillVersionNumber.Value)
            throw new PosConcurrencyException();
        return heldBill;
    }

    private void ConsumeHeldBill(PosHeldBill? heldBill, SalonInvoice invoice, PosScope scope)
    {
        if (heldBill is null) return;

        heldBill.Status = PosHeldBillStatuses.Consumed;
        heldBill.ConsumedAtUtc = DateTime.UtcNow;
        heldBill.ConsumedInvoiceId = invoice.Id;
        heldBill.UpdatedByUserId = scope.UserId;
        AddHeldBillAudit("POS_HELD_BILL_CONSUMED", heldBill, scope, invoice.Id);
    }

    private async Task<PosHeldBillResult?> TryReplayHeldBillCreateAsync(
        string idempotencyScope,
        string key,
        string requestHash,
        CancellationToken cancellationToken)
    {
        var existing = await _dbContext.IdempotencyRecords
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.Scope == idempotencyScope &&
                item.IdempotencyKey == key,
                cancellationToken);
        return existing is null ? null : ReplayHeldBillCreate(existing, requestHash);
    }

    private static PosHeldBillResult ReplayHeldBillCreate(
        IdempotencyRecord record,
        string requestHash)
    {
        if (!string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal))
            throw new PosConflictException("The idempotency key was used for a different held bill.");
        if (string.IsNullOrWhiteSpace(record.ResponseBodyJson))
            throw new PosConflictException("The held bill create request is still being processed.");

        try
        {
            return JsonSerializer.Deserialize<PosHeldBillResult>(record.ResponseBodyJson)
                ?? throw new JsonException("Stored held bill response was empty.");
        }
        catch (JsonException)
        {
            throw new PosConflictException("The stored held bill create response is invalid.");
        }
    }

    private void AddHeldBillAudit(
        string action,
        PosHeldBill heldBill,
        PosScope scope,
        long? invoiceId = null)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = heldBill.BranchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = nameof(PosHeldBill),
            EntityId = heldBill.Id.ToString(),
            MetadataJson = JsonSerializer.Serialize(new
            {
                heldBill.Label,
                heldBill.ItemCount,
                heldBill.Status,
                InvoiceId = invoiceId
            })
        });
    }

    private static PosHeldBillResult MapHeldBill(
        PosHeldBill heldBill,
        IReadOnlyCollection<PosHeldBillServicePreviewResult>? servicePreviews = null)
    {
        try
        {
            using var draftDocument = JsonDocument.Parse(heldBill.DraftJson);
            JsonElement? context = null;
            if (!string.IsNullOrWhiteSpace(heldBill.ContextJson))
            {
                using var contextDocument = JsonDocument.Parse(heldBill.ContextJson);
                context = contextDocument.RootElement.Clone();
            }

            return new PosHeldBillResult(
                new PosHeldBillSummaryResult(
                    heldBill.Id,
                    heldBill.BranchId,
                    heldBill.Label,
                    heldBill.ItemCount,
                    heldBill.GuestNameSnapshot,
                    heldBill.GuestMobileSnapshot,
                    heldBill.CreatedAtUtc,
                    heldBill.CreatedByUserId,
                    heldBill.VersionNumber,
                    servicePreviews),
                heldBill.SchemaVersion,
                draftDocument.RootElement.Clone(),
                context);
        }
        catch (JsonException)
        {
            throw new PosConflictException("The stored held bill payload is invalid.");
        }
    }

    private static string? JsonOrNull(JsonElement? value) =>
        value is null || value.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
            ? null
            : value.Value.GetRawText();
}
