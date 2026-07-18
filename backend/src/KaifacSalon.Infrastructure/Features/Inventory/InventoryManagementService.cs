using System.Data;
using System.Text.Json;
using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed class InventoryManagementService(
    KaifacSalonDbContext dbContext,
    InventoryAccessService accessService,
    InventoryRuntimeResolver runtimeResolver,
    StockLedgerService stockLedger)
    : IInventoryManagementService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly InventoryAccessService _accessService = accessService;
    private readonly InventoryRuntimeResolver _runtimeResolver = runtimeResolver;
    private readonly StockLedgerService _stockLedger = stockLedger;

    public async Task<InventoryBalancePageResult> GetBalancesAsync(
        InventoryBalanceQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureInventoryReadable(access, query.BranchId);
        var search = NormalizeOptional(query.Search);
        var products = _dbContext.Products
            .AsNoTracking()
            .Include(item => item.Barcodes)
            .Include(item => item.BranchSettings)
            .Include(item => item.StockBalances)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null);
        if (query.ActiveOnly) products = products.Where(item => item.IsActive);
        if (search is not null)
            products = products.Where(item =>
                item.Code.Contains(search) || item.NameEnglish.Contains(search) ||
                item.NameArabic.Contains(search) ||
                item.Barcodes.Any(barcode => barcode.DeletedAtUtc == null && barcode.Barcode.Contains(search)));

        var entities = await products
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);
        var projected = entities.Select(product =>
        {
            var setting = product.BranchSettings.SingleOrDefault(item =>
                item.BranchId == query.BranchId && item.DeletedAtUtc == null && item.IsActive);
            var balance = product.StockBalances.SingleOrDefault(item => item.BranchId == query.BranchId);
            var onHand = balance?.QuantityOnHand ?? 0;
            var reserved = balance?.QuantityReserved ?? 0;
            var available = onHand - reserved;
            var reorder = setting?.ReorderLevel ?? 0;
            return new InventoryBalanceResult(
                query.BranchId, product.Id, product.Code, product.NameEnglish,
                product.NameArabic, product.UnitOfMeasure,
                product.Barcodes.Where(item => item.DeletedAtUtc == null && item.IsActive)
                    .OrderByDescending(item => item.IsPrimary).ThenBy(item => item.Barcode)
                    .Select(item => item.Barcode).FirstOrDefault(),
                onHand, reserved, available, reorder,
                balance?.AverageUnitCost ?? product.CostPrice,
                onHand * (balance?.AverageUnitCost ?? product.CostPrice),
                product.TrackStock && reorder > 0 && available <= reorder,
                balance?.LastMovementAtUtc,
                balance?.VersionNumber ?? 0);
        });
        if (query.LowStockOnly) projected = projected.Where(item => item.IsLowStock);
        var rows = projected.ToArray();
        var totalCount = rows.Length;
        var items = rows.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToArray();
        return new InventoryBalancePageResult(items, query.Page, query.PageSize,
            totalCount, Pages(totalCount, query.PageSize));
    }

    public async Task<StockMovementPageResult> GetMovementsAsync(
        StockMovementQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue) InventoryAccessService.EnsureInventoryReadable(access, query.BranchId.Value);
        var type = NormalizeCodeOptional(query.TransactionType);
        var search = NormalizeOptional(query.Search);
        var movements = _dbContext.StockMovements
            .AsNoTracking()
            .Include(item => item.StockTransaction)
            .Include(item => item.Branch)
            .Include(item => item.Product)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.InventoryReadableBranchIds.Contains(item.BranchId) &&
                item.StockTransaction.LocalBusinessDate >= query.From &&
                item.StockTransaction.LocalBusinessDate <= query.To);
        if (query.BranchId.HasValue) movements = movements.Where(item => item.BranchId == query.BranchId.Value);
        if (query.ProductId.HasValue) movements = movements.Where(item => item.ProductId == query.ProductId.Value);
        if (type is not null) movements = movements.Where(item => item.StockTransaction.TransactionType == type);
        if (search is not null)
            movements = movements.Where(item =>
                item.StockTransaction.TransactionNumber.Contains(search) ||
                item.Product.Code.Contains(search) || item.Product.NameEnglish.Contains(search) ||
                (item.StockTransaction.SourceReferenceNumber != null && item.StockTransaction.SourceReferenceNumber.Contains(search)));
        var totalCount = await movements.CountAsync(cancellationToken);
        var entities = await movements.OrderByDescending(item => item.OccurredAtUtc)
            .ThenBy(item => item.Product.Code)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new StockMovementPageResult(entities.Select(MapMovement).ToArray(), query.Page,
            query.PageSize, totalCount, Pages(totalCount, query.PageSize));
    }

    public Task<StockMovementPageResult> PostAdjustmentAsync(
        PostInventoryAdjustmentCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureAdjustable(access, command.BranchId);
            var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, command.BranchId, token);
            InventoryRuntimeResolver.EnsureBusinessDate(command.LocalBusinessDate, runtime, "localBusinessDate");
            var transactionType = command.TransactionType.Trim().ToUpperInvariant();
            if (transactionType == StockTransactionTypes.DamageWastage && command.Lines.Any(item => item.QuantityDelta > 0))
                throw new InventoryPurchaseConflictException("Damage/wastage lines must reduce stock.");
            var key = NormalizeOptional(command.IdempotencyKey) ?? $"inventory-adjustment:{Guid.NewGuid():N}";
            var replay = await _stockLedger.FindIdempotentAsync(scope.SalonId, key, token);
            if (replay is not null)
            {
                if (replay.BranchId != runtime.BranchId ||
                    replay.TransactionType != transactionType ||
                    replay.SourceReferenceType != StockReferenceTypes.InventoryAdjustment)
                    throw new InventoryPurchaseConflictException(
                        "The idempotency key was already used for a different inventory transaction.");
                return await MapTransactionPageAsync(scope.SalonId, replay.Id, token);
            }

            var transaction = await _stockLedger.PostAsync(
                scope, runtime, transactionType, command.LocalBusinessDate,
                StockReferenceTypes.InventoryAdjustment, null, null,
                command.Reason.Trim(), key, null,
                command.Lines.Select(item => new StockPostingLine(
                    item.ProductId, item.QuantityDelta, item.UnitCost, null)).ToArray(), token);
            AddAudit(scope, runtime.BranchId, "INVENTORY_ADJUSTMENT_POSTED", nameof(StockTransaction), transaction.Id,
                new { transaction.TransactionNumber, transaction.TransactionType, Lines = transaction.Movements.Count, command.Reason });
            AddOutbox("InventoryAdjustmentPosted", new
            {
                StockTransactionId = transaction.Id, transaction.TransactionNumber,
                transaction.SalonId, transaction.BranchId, transaction.TransactionType
            });
            await SaveWithWriteHandlingAsync("Inventory adjustment idempotency or stock relation conflict occurred.", token);
            return await MapTransactionPageAsync(scope.SalonId, transaction.Id, token);
        }, cancellationToken);

    public async Task<InventoryTransferPageResult> GetTransfersAsync(
        InventoryTransferListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue) InventoryAccessService.EnsureInventoryReadable(access, query.BranchId.Value);
        var status = NormalizeCodeOptional(query.Status);
        var search = NormalizeOptional(query.Search);
        var transfers = _dbContext.InventoryTransfers
            .AsNoTracking()
            .Include(item => item.SourceBranch)
            .Include(item => item.DestinationBranch)
            .Include(item => item.Lines)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                (access.InventoryReadableBranchIds.Contains(item.SourceBranchId) ||
                 access.InventoryReadableBranchIds.Contains(item.DestinationBranchId)) &&
                item.LocalTransferDate >= query.From && item.LocalTransferDate <= query.To);
        if (query.BranchId.HasValue)
            transfers = transfers.Where(item => item.SourceBranchId == query.BranchId.Value || item.DestinationBranchId == query.BranchId.Value);
        if (status is not null) transfers = transfers.Where(item => item.Status == status);
        if (search is not null)
            transfers = transfers.Where(item =>
                (item.TransferNumber != null && item.TransferNumber.Contains(search)) ||
                item.SourceBranch.Name.Contains(search) || item.DestinationBranch.Name.Contains(search));
        var totalCount = await transfers.CountAsync(cancellationToken);
        var entities = await transfers.OrderByDescending(item => item.LocalTransferDate)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new InventoryTransferPageResult(entities.Select(MapTransferSummary).ToArray(),
            query.Page, query.PageSize, totalCount, Pages(totalCount, query.PageSize));
    }

    public async Task<InventoryTransferDetailsResult> GetTransferAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var transfer = await GetTransferEntityAsync(scope.SalonId, id, false, cancellationToken);
        if (!access.InventoryReadableBranchIds.Contains(transfer.SourceBranchId) &&
            !access.InventoryReadableBranchIds.Contains(transfer.DestinationBranchId))
            throw new InventoryPurchaseNotFoundException("Inventory transfer was not found.");
        return MapTransferDetails(transfer);
    }

    public Task<InventoryTransferDetailsResult> CreateTransferAsync(
        CreateInventoryTransferCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureTransferable(access, command.SourceBranchId, command.DestinationBranchId);
            var sourceRuntime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, command.SourceBranchId, token);
            _ = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, command.DestinationBranchId, token);
            InventoryRuntimeResolver.EnsureBusinessDate(command.LocalTransferDate, sourceRuntime, "localTransferDate");
            var existingKey = NormalizeOptional(command.IdempotencyKey);
            if (existingKey is not null)
            {
                var existing = await TransferQuery(false).SingleOrDefaultAsync(item =>
                    item.SalonId == scope.SalonId && item.IdempotencyKey == existingKey, token);
                if (existing is not null)
                {
                    if (!MatchesCreateTransfer(existing, command))
                        throw new InventoryPurchaseConflictException(
                            "The idempotency key was already used with a different inventory-transfer request.");
                    return MapTransferDetails(existing);
                }
            }
            var lines = await BuildTransferLinesAsync(scope, command.Lines, token);
            var transfer = new InventoryTransfer
            {
                SalonId = scope.SalonId,
                SourceBranchId = command.SourceBranchId,
                DestinationBranchId = command.DestinationBranchId,
                Status = InventoryTransferStatuses.Draft,
                LocalTransferDate = command.LocalTransferDate,
                TimeZoneIdSnapshot = sourceRuntime.TimeZoneId,
                Notes = NormalizeOptional(command.Notes),
                IdempotencyKey = existingKey,
                CreatedByUserId = scope.UserId
            };
            foreach (var line in lines) { line.InventoryTransferId = transfer.Id; transfer.Lines.Add(line); }
            transfer.StatusHistory.Add(NewTransferHistory(transfer, null, transfer.Status, null, scope.UserId));
            _dbContext.InventoryTransfers.Add(transfer);
            AddAudit(scope, transfer.SourceBranchId, "INVENTORY_TRANSFER_CREATED", nameof(InventoryTransfer), transfer.Id,
                new { transfer.SourceBranchId, transfer.DestinationBranchId, Lines = lines.Count });
            await SaveWithWriteHandlingAsync("Inventory transfer line or idempotency relation already exists.", token);
            return await ReloadTransferAsync(scope.SalonId, transfer.Id, token);
        }, cancellationToken);

    public Task<InventoryTransferDetailsResult> UpdateTransferAsync(
        UpdateInventoryTransferCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var transfer = await GetTransferEntityAsync(scope.SalonId, command.Id, true, token);
            InventoryAccessService.EnsureTransferable(access, transfer.SourceBranchId, transfer.DestinationBranchId);
            InventoryAccessService.EnsureTransferable(access, command.SourceBranchId, command.DestinationBranchId);
            EnsureVersion(transfer.VersionNumber, command.VersionNumber);
            if (transfer.Status != InventoryTransferStatuses.Draft)
                throw new InventoryPurchaseConflictException("Only draft inventory transfers can be edited.");
            var sourceRuntime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, command.SourceBranchId, token);
            _ = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, command.DestinationBranchId, token);
            InventoryRuntimeResolver.EnsureBusinessDate(command.LocalTransferDate, sourceRuntime, "localTransferDate");
            var lines = await BuildTransferLinesAsync(scope, command.Lines, token);
            SetOriginalVersion(transfer, command.VersionNumber);
            _dbContext.InventoryTransferLines.RemoveRange(transfer.Lines);
            transfer.Lines.Clear();
            foreach (var line in lines) { line.InventoryTransferId = transfer.Id; transfer.Lines.Add(line); }
            transfer.SourceBranchId = command.SourceBranchId;
            transfer.DestinationBranchId = command.DestinationBranchId;
            transfer.LocalTransferDate = command.LocalTransferDate;
            transfer.TimeZoneIdSnapshot = sourceRuntime.TimeZoneId;
            transfer.Notes = NormalizeOptional(command.Notes);
            transfer.UpdatedByUserId = scope.UserId;
            AddAudit(scope, transfer.SourceBranchId, "INVENTORY_TRANSFER_UPDATED", nameof(InventoryTransfer), transfer.Id,
                new { transfer.SourceBranchId, transfer.DestinationBranchId, Lines = lines.Count });
            await SaveWithWriteHandlingAsync("Inventory transfer line relation already exists.", token);
            return await ReloadTransferAsync(scope.SalonId, transfer.Id, token);
        }, cancellationToken);

    public Task<InventoryTransferDetailsResult> ApproveTransferAsync(InventoryTransferLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Approved, cancellationToken);

    public Task<InventoryTransferDetailsResult> ShipTransferAsync(InventoryTransferLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.InTransit, cancellationToken);

    public Task<InventoryTransferDetailsResult> ReceiveTransferAsync(InventoryTransferLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Received, cancellationToken);

    public Task<InventoryTransferDetailsResult> CancelTransferAsync(InventoryTransferLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Cancelled, cancellationToken);

    private Task<InventoryTransferDetailsResult> ChangeTransferStatusAsync(
        InventoryTransferLifecycleCommand command,
        string targetStatus,
        CancellationToken cancellationToken) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var transfer = await GetTransferEntityAsync(scope.SalonId, command.Id, true, token);
            InventoryAccessService.EnsureTransferable(access, transfer.SourceBranchId, transfer.DestinationBranchId);
            if (transfer.Status == targetStatus) return MapTransferDetails(transfer);
            EnsureVersion(transfer.VersionNumber, command.VersionNumber);
            if (!InventoryTransferLifecycle.CanTransition(transfer.Status, targetStatus))
                throw new InventoryPurchaseConflictException($"Inventory transfer cannot transition from {transfer.Status} to {targetStatus}.");
            var reason = NormalizeOptional(command.Reason);
            if (targetStatus == InventoryTransferStatuses.Cancelled && reason is null)
                throw Validation("reason", "Cancellation reason is required.");
            var previous = transfer.Status;
            var now = DateTime.UtcNow;
            SetOriginalVersion(transfer, command.VersionNumber);
            var sourceRuntime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, transfer.SourceBranchId, token);
            var destinationRuntime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, transfer.DestinationBranchId, token);

            if (targetStatus == InventoryTransferStatuses.Approved)
            {
                transfer.TransferNumber ??= await _stockLedger.AllocateNumberAsync(scope, sourceRuntime, "INVENTORY_TRANSFER", "TRF", token);
                transfer.ApprovedAtUtc = now;
            }
            else if (targetStatus == InventoryTransferStatuses.InTransit)
            {
                var key = NormalizeOptional(command.IdempotencyKey) ?? $"transfer-out:{transfer.Id:N}";
                var outbound = await _stockLedger.PostAsync(scope, sourceRuntime,
                    StockTransactionTypes.TransferOut, transfer.LocalTransferDate,
                    StockReferenceTypes.InventoryTransfer, transfer.Id, transfer.TransferNumber,
                    "Inventory transfer shipment", key, null,
                    transfer.Lines.Select(line => new StockPostingLine(
                        line.ProductId, -line.RequestedQuantity, null, line.Id)).ToArray(), token);
                foreach (var line in transfer.Lines)
                {
                    var movement = outbound.Movements.Single(item => item.ProductId == line.ProductId);
                    line.ShippedQuantity = line.RequestedQuantity;
                    line.UnitCostSnapshot = movement.UnitCostSnapshot;
                    line.UpdatedByUserId = scope.UserId;
                }
                transfer.OutboundStockTransactionId = outbound.Id;
                transfer.ShippedAtUtc = now;
            }
            else if (targetStatus == InventoryTransferStatuses.Received)
            {
                var key = NormalizeOptional(command.IdempotencyKey) ?? $"transfer-in:{transfer.Id:N}";
                var inbound = await _stockLedger.PostAsync(scope, destinationRuntime,
                    StockTransactionTypes.TransferIn, transfer.LocalTransferDate,
                    StockReferenceTypes.InventoryTransfer, transfer.Id, transfer.TransferNumber,
                    "Inventory transfer receipt", key, null,
                    transfer.Lines.Select(line => new StockPostingLine(
                        line.ProductId, line.ShippedQuantity, line.UnitCostSnapshot, line.Id)).ToArray(), token);
                foreach (var line in transfer.Lines)
                {
                    line.ReceivedQuantity = line.ShippedQuantity;
                    line.UpdatedByUserId = scope.UserId;
                }
                transfer.InboundStockTransactionId = inbound.Id;
                transfer.ReceivedAtUtc = now;
            }
            else if (targetStatus == InventoryTransferStatuses.Cancelled)
            {
                transfer.CancelledAtUtc = now;
                transfer.CancellationReason = reason;
            }

            transfer.Status = targetStatus;
            transfer.UpdatedByUserId = scope.UserId;
            _dbContext.InventoryTransferStatusHistory.Add(
                NewTransferHistory(transfer, previous, targetStatus, reason, scope.UserId));
            AddAudit(scope, transfer.SourceBranchId, $"INVENTORY_TRANSFER_{targetStatus}", nameof(InventoryTransfer), transfer.Id,
                new { transfer.TransferNumber, PreviousStatus = previous, NewStatus = targetStatus, Reason = reason,
                    transfer.OutboundStockTransactionId, transfer.InboundStockTransactionId });
            AddOutbox("InventoryTransferStatusChanged", new
            {
                InventoryTransferId = transfer.Id, transfer.TransferNumber, transfer.SalonId,
                transfer.SourceBranchId, transfer.DestinationBranchId,
                PreviousStatus = previous, NewStatus = targetStatus
            });
            await SaveWithWriteHandlingAsync("Inventory transfer number, stock or lifecycle conflict occurred.", token);
            return await ReloadTransferAsync(scope.SalonId, transfer.Id, token);
        }, cancellationToken);

    public async Task<IReadOnlyCollection<BarcodeLabelResult>> GetBarcodeLabelsAsync(
        BarcodeLabelQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureProductsReadable(access, query.BranchId);
        var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, query.BranchId, cancellationToken);
        var products = await _dbContext.Products.AsNoTracking()
            .Include(item => item.Barcodes)
            .Include(item => item.BranchSettings)
            .Where(item => item.SalonId == scope.SalonId && query.ProductIds.Contains(item.Id) &&
                item.IsActive && item.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);
        if (products.Count != query.ProductIds.Count)
            throw new InventoryPurchaseNotFoundException("One or more selected products were not found.");
        var results = new List<BarcodeLabelResult>();
        foreach (var product in products.OrderBy(item => item.Code))
        {
            var barcodes = product.Barcodes.Where(item => item.IsActive && item.DeletedAtUtc == null);
            var barcode = query.UsePrimaryBarcode
                ? barcodes.FirstOrDefault(item => item.IsPrimary)
                : barcodes.OrderByDescending(item => item.IsPrimary).ThenBy(item => item.Barcode).FirstOrDefault();
            if (barcode is null)
                throw new InventoryPurchaseConflictException($"Product '{product.Code}' has no printable active barcode.");
            var setting = product.BranchSettings.SingleOrDefault(item => item.BranchId == query.BranchId && item.IsActive && item.DeletedAtUtc == null);
            results.Add(new BarcodeLabelResult(product.Id, product.Code, product.NameEnglish,
                product.NameArabic, barcode.Barcode, barcode.BarcodeType,
                setting?.OverridePrice ?? product.RetailPrice, runtime.CurrencyCode,
                runtime.BranchName, query.CopiesPerProduct));
        }
        return results;
    }

    private async Task<List<InventoryTransferLine>> BuildTransferLinesAsync(
        InventoryScope scope,
        IReadOnlyCollection<InventoryTransferLineInput> inputs,
        CancellationToken token)
    {
        var ids = inputs.Select(item => item.ProductId).ToArray();
        var products = await _dbContext.Products.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && ids.Contains(item.Id) &&
                item.IsActive && item.TrackStock && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, token);
        if (products.Count != ids.Length)
            throw new InventoryPurchaseConflictException("Select active stock-tracked products from the current salon.");
        var order = 0;
        return inputs.Select(input =>
        {
            var product = products[input.ProductId];
            return new InventoryTransferLine
            {
                SalonId = scope.SalonId,
                ProductId = product.Id,
                ProductCodeSnapshot = product.Code,
                ProductNameEnglishSnapshot = product.NameEnglish,
                ProductNameArabicSnapshot = product.NameArabic,
                UnitOfMeasureSnapshot = product.UnitOfMeasure,
                RequestedQuantity = input.Quantity,
                ShippedQuantity = 0,
                ReceivedQuantity = 0,
                UnitCostSnapshot = 0,
                DisplayOrder = order++,
                Notes = NormalizeOptional(input.Notes),
                CreatedByUserId = scope.UserId
            };
        }).ToList();
    }

    private IQueryable<InventoryTransfer> TransferQuery(bool tracking)
    {
        IQueryable<InventoryTransfer> query = _dbContext.InventoryTransfers
            .Include(item => item.SourceBranch)
            .Include(item => item.DestinationBranch)
            .Include(item => item.Lines)
                .ThenInclude(item => item.Product)
            .Include(item => item.StatusHistory);
        return tracking ? query : query.AsNoTracking();
    }

    private async Task<InventoryTransfer> GetTransferEntityAsync(Guid salonId, Guid id, bool tracking, CancellationToken token) =>
        await TransferQuery(tracking).SingleOrDefaultAsync(item => item.Id == id && item.SalonId == salonId, token)
        ?? throw new InventoryPurchaseNotFoundException("Inventory transfer was not found.");

    private async Task<InventoryTransferDetailsResult> ReloadTransferAsync(Guid salonId, Guid id, CancellationToken token) =>
        MapTransferDetails(await GetTransferEntityAsync(salonId, id, false, token));

    private async Task<StockTransaction> LoadTransactionAsync(Guid salonId, Guid id, CancellationToken token) =>
        await _dbContext.StockTransactions.AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Movements).ThenInclude(item => item.Product)
            .SingleAsync(item => item.Id == id && item.SalonId == salonId, token);

    private async Task<StockMovementPageResult> MapTransactionPageAsync(
        Guid salonId,
        Guid transactionId,
        CancellationToken token)
    {
        var loaded = await LoadTransactionAsync(salonId, transactionId, token);
        var items = loaded.Movements.Select(item => MapMovement(item, loaded)).ToArray();
        return new StockMovementPageResult(items, 1, items.Length, items.Length, items.Length == 0 ? 0 : 1);
    }

    private static bool MatchesCreateTransfer(
        InventoryTransfer existing,
        CreateInventoryTransferCommand command)
    {
        if (existing.SourceBranchId != command.SourceBranchId ||
            existing.DestinationBranchId != command.DestinationBranchId ||
            existing.LocalTransferDate != command.LocalTransferDate ||
            existing.Notes != NormalizeOptional(command.Notes) ||
            existing.Lines.Count != command.Lines.Count)
            return false;

        var existingByProduct = existing.Lines.ToDictionary(item => item.ProductId);
        return command.Lines.All(input =>
            existingByProduct.TryGetValue(input.ProductId, out var line) &&
            line.RequestedQuantity == input.Quantity &&
            line.Notes == NormalizeOptional(input.Notes));
    }

    private static StockMovementResult MapMovement(StockMovement item) => MapMovement(item, item.StockTransaction);

    private static StockMovementResult MapMovement(StockMovement item, StockTransaction transaction) => new(
        item.Id, item.StockTransactionId, transaction.TransactionNumber,
        transaction.TransactionType, item.BranchId, transaction.Branch.Code,
        item.ProductId, item.Product.Code, item.Product.NameEnglish,
        item.QuantityDelta, item.QuantityBefore, item.QuantityAfter,
        item.UnitCostSnapshot, item.AverageCostBefore, item.AverageCostAfter,
        transaction.SourceReferenceType, transaction.SourceReferenceId,
        transaction.SourceReferenceNumber, transaction.Reason, item.OccurredAtUtc);

    private static InventoryTransferSummaryResult MapTransferSummary(InventoryTransfer item) => new(
        item.Id, item.TransferNumber, item.SourceBranchId, item.SourceBranch.Name,
        item.DestinationBranchId, item.DestinationBranch.Name, item.Status,
        item.LocalTransferDate, item.Lines.Count, item.VersionNumber);

    private static InventoryTransferDetailsResult MapTransferDetails(InventoryTransfer item) => new(
        item.Id, item.TransferNumber, item.SourceBranchId, item.SourceBranch.Code,
        item.SourceBranch.Name, item.DestinationBranchId, item.DestinationBranch.Code,
        item.DestinationBranch.Name, item.Status, item.LocalTransferDate,
        item.TimeZoneIdSnapshot, item.Notes, item.CancellationReason,
        item.ApprovedAtUtc, item.ShippedAtUtc, item.ReceivedAtUtc,
        item.CancelledAtUtc, item.OutboundStockTransactionId,
        item.InboundStockTransactionId,
        item.Lines.OrderBy(line => line.DisplayOrder).Select(line => new InventoryTransferLineResult(
            line.Id, line.ProductId, line.ProductCodeSnapshot,
            line.ProductNameEnglishSnapshot, line.ProductNameArabicSnapshot,
            line.UnitOfMeasureSnapshot, line.RequestedQuantity,
            line.ShippedQuantity, line.ReceivedQuantity, line.UnitCostSnapshot,
            line.DisplayOrder, line.Notes, line.VersionNumber)).ToArray(),
        item.VersionNumber);

    private static InventoryTransferStatusHistory NewTransferHistory(
        InventoryTransfer transfer, string? from, string to, string? reason, Guid userId) => new()
    {
        SalonId = transfer.SalonId,
        InventoryTransferId = transfer.Id,
        FromStatus = from,
        ToStatus = to,
        Reason = reason,
        ChangedAtUtc = DateTime.UtcNow,
        ChangedByUserId = userId,
        BranchIdSnapshot = transfer.SourceBranchId
    };

    private void AddAudit(InventoryScope scope, Guid branchId, string action, string entity, Guid entityId, object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId, BranchId = branchId, UserId = scope.UserId,
            Action = action, EntityName = entity, EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata, JsonOptions)
        });

    private void AddOutbox(string type, object payload) => _dbContext.OutboxMessages.Add(new OutboxMessage
    {
        MessageType = type, PayloadJson = JsonSerializer.Serialize(payload, JsonOptions),
        OccurredAtUtc = DateTime.UtcNow, AvailableAtUtc = DateTime.UtcNow
    });

    private async Task<T> ExecuteSerializableAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                try { await transaction.RollbackAsync(CancellationToken.None); } catch { }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private async Task SaveWithWriteHandlingAsync(string duplicateMessage, CancellationToken token)
    {
        try { await _dbContext.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException) { throw new InventoryPurchaseConcurrencyException(); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new InventoryPurchaseConflictException(duplicateMessage); }
    }

    private void SetOriginalVersion(Entity entity, long version) =>
        _dbContext.Entry(entity).Property(item => item.VersionNumber).OriginalValue = version;
    private static void EnsureVersion(long current, long requested)
    { if (current != requested) throw new InventoryPurchaseConcurrencyException(); }
    private static int Pages(int total, int size) => total == 0 ? 0 : (int)Math.Ceiling(total / (double)size);
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? NormalizeCodeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    private static InventoryPurchaseValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });
}
