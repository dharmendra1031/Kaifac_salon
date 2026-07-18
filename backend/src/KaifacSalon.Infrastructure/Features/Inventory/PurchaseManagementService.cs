using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService : IPurchaseManagementService
{
    private const string PurchaseOrderDocumentType = "PURCHASE_ORDER";
    private const string PurchaseOrderCreateScope = "PURCHASE_ORDER_CREATE";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly KaifacSalonDbContext _dbContext;
    private readonly InventoryAccessService _accessService;
    private readonly InventoryRuntimeResolver _runtimeResolver;
    private readonly StockLedgerService _stockLedger;

    public PurchaseManagementService(
        KaifacSalonDbContext dbContext,
        InventoryAccessService accessService,
        InventoryRuntimeResolver runtimeResolver,
        StockLedgerService stockLedger)
    {
        _dbContext = dbContext;
        _accessService = accessService;
        _runtimeResolver = runtimeResolver;
        _stockLedger = stockLedger;
    }

    public async Task<InventoryPurchaseOptionsResult> GetOptionsAsync(
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsurePurchaseReadable(access, branchId);
        var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, branchId, cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                access.AvailableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new InventoryBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                item.Settings.CurrencyCode ?? item.Salon.Settings.CurrencyCode,
                item.Settings.CurrencyDecimalDigits ?? item.Salon.Settings.CurrencyDecimalDigits,
                item.Settings.TimeZoneId ?? item.TimeZoneId,
                access.InventoryReadableBranchIds.Contains(item.Id),
                access.AdjustableBranchIds.Contains(item.Id),
                access.TransferableBranchIds.Contains(item.Id),
                access.PurchaseManageableBranchIds.Contains(item.Id),
                access.PurchaseApprovableBranchIds.Contains(item.Id),
                access.PurchaseReceivableBranchIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);

        var products = await _dbContext.Products
            .AsNoTracking()
            .Include(item => item.Barcodes)
            .Include(item => item.BranchSettings)
            .Include(item => item.StockBalances)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);

        var productOptions = products.Select(product =>
        {
            var setting = product.BranchSettings.SingleOrDefault(item =>
                item.BranchId == branchId && item.DeletedAtUtc == null && item.IsActive);
            var balance = product.StockBalances.SingleOrDefault(item => item.BranchId == branchId);
            var barcode = product.Barcodes
                .Where(item => item.DeletedAtUtc == null && item.IsActive)
                .OrderByDescending(item => item.IsPrimary)
                .ThenBy(item => item.Barcode)
                .Select(item => item.Barcode)
                .FirstOrDefault();
            var onHand = balance?.QuantityOnHand ?? 0;
            var reserved = balance?.QuantityReserved ?? 0;
            return new InventoryProductOptionResult(
                product.Id,
                product.Code,
                product.NameEnglish,
                product.NameArabic,
                product.UnitOfMeasure,
                barcode,
                product.RetailPrice,
                setting?.OverridePrice,
                setting?.ReorderLevel ?? 0,
                onHand,
                reserved,
                onHand - reserved,
                balance?.AverageUnitCost ?? product.CostPrice,
                setting?.IsAvailableForSale ?? false,
                product.TrackStock);
        }).ToArray();

        var suppliers = await _dbContext.Suppliers
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null && item.IsActive)
            .OrderBy(item => item.NameEnglish)
            .Select(item => new SupplierOptionResult(
                item.Id, item.Code, item.NameEnglish, item.NameArabic,
                item.MobileNormalized, item.IsActive))
            .ToListAsync(cancellationToken);

        return new InventoryPurchaseOptionsResult(
            runtime.TodayLocalDate,
            branches,
            productOptions,
            suppliers);
    }

    public async Task<SupplierPageResult> GetSuppliersAsync(
        SupplierListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureAnyPurchaseReadable(access);
        var search = NormalizeOptional(query.Search);
        var suppliers = _dbContext.Suppliers
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null);
        if (query.IsActive.HasValue) suppliers = suppliers.Where(item => item.IsActive == query.IsActive.Value);
        if (search is not null)
        {
            suppliers = suppliers.Where(item =>
                item.Code.Contains(search) ||
                item.NameEnglish.Contains(search) ||
                item.NameArabic.Contains(search) ||
                (item.ContactPerson != null && item.ContactPerson.Contains(search)) ||
                (item.MobileNormalized != null && item.MobileNormalized.Contains(search)) ||
                (item.EmailNormalized != null && item.EmailNormalized.Contains(search)));
        }
        var totalCount = await suppliers.CountAsync(cancellationToken);
        var items = await suppliers
            .OrderBy(item => item.NameEnglish)
            .ThenBy(item => item.Code)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(item => new SupplierSummaryResult(
                item.Id, item.Code, item.NameEnglish, item.NameArabic,
                item.ContactPerson, item.MobileNormalized, item.EmailNormalized,
                item.PaymentTermsDays, item.IsActive, item.VersionNumber))
            .ToListAsync(cancellationToken);
        return new SupplierPageResult(items, query.Page, query.PageSize, totalCount, Pages(totalCount, query.PageSize));
    }

    public async Task<SupplierDetailsResult> GetSupplierAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureAnyPurchaseReadable(access);
        return MapSupplier(await GetSupplierEntityAsync(scope.SalonId, id, false, cancellationToken));
    }

    public Task<SupplierDetailsResult> CreateSupplierAsync(
        CreateSupplierCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureSupplierMasterManageable(access);
            var supplier = new Supplier
            {
                SalonId = scope.SalonId,
                Code = NormalizeCode(command.Code),
                NameEnglish = command.NameEnglish.Trim(),
                NameArabic = command.NameArabic.Trim(),
                ContactPerson = NormalizeOptional(command.ContactPerson),
                MobileNormalized = NormalizeOptional(command.Mobile),
                EmailNormalized = NormalizeEmail(command.Email),
                TaxRegistrationNumber = NormalizeOptional(command.TaxRegistrationNumber),
                AddressEnglish = NormalizeOptional(command.AddressEnglish),
                AddressArabic = NormalizeOptional(command.AddressArabic),
                PaymentTermsDays = command.PaymentTermsDays,
                Notes = NormalizeOptional(command.Notes),
                CreatedByUserId = scope.UserId
            };
            _dbContext.Suppliers.Add(supplier);
            AddAudit(scope, null, "SUPPLIER_CREATED", nameof(Supplier), supplier.Id,
                new { supplier.Code, supplier.NameEnglish });
            await SaveWithWriteHandlingAsync("Supplier code or identity already exists.", token);
            return MapSupplier(supplier);
        }, cancellationToken);

    public Task<SupplierDetailsResult> UpdateSupplierAsync(
        UpdateSupplierCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureSupplierMasterManageable(access);
            var supplier = await GetSupplierEntityAsync(scope.SalonId, command.Id, true, token);
            EnsureVersion(supplier.VersionNumber, command.VersionNumber);
            SetOriginalVersion(supplier, command.VersionNumber);
            supplier.Code = NormalizeCode(command.Code);
            supplier.NameEnglish = command.NameEnglish.Trim();
            supplier.NameArabic = command.NameArabic.Trim();
            supplier.ContactPerson = NormalizeOptional(command.ContactPerson);
            supplier.MobileNormalized = NormalizeOptional(command.Mobile);
            supplier.EmailNormalized = NormalizeEmail(command.Email);
            supplier.TaxRegistrationNumber = NormalizeOptional(command.TaxRegistrationNumber);
            supplier.AddressEnglish = NormalizeOptional(command.AddressEnglish);
            supplier.AddressArabic = NormalizeOptional(command.AddressArabic);
            supplier.PaymentTermsDays = command.PaymentTermsDays;
            supplier.Notes = NormalizeOptional(command.Notes);
            supplier.UpdatedByUserId = scope.UserId;
            AddAudit(scope, null, "SUPPLIER_UPDATED", nameof(Supplier), supplier.Id,
                new { supplier.Code, supplier.NameEnglish });
            await SaveWithWriteHandlingAsync("Supplier code or identity already exists.", token);
            return MapSupplier(supplier);
        }, cancellationToken);

    public Task<SupplierDetailsResult> SetSupplierStatusAsync(
        SetSupplierStatusCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureSupplierMasterManageable(access);
            var supplier = await GetSupplierEntityAsync(scope.SalonId, command.Id, true, token);
            EnsureVersion(supplier.VersionNumber, command.VersionNumber);
            if (supplier.IsActive == command.IsActive) return MapSupplier(supplier);
            if (!command.IsActive && await _dbContext.PurchaseOrders.AsNoTracking().AnyAsync(item =>
                    item.SalonId == scope.SalonId && item.SupplierId == supplier.Id &&
                    item.Status != PurchaseOrderStatuses.Closed &&
                    item.Status != PurchaseOrderStatuses.Rejected &&
                    item.Status != PurchaseOrderStatuses.Cancelled, token))
                throw new InventoryPurchaseConflictException("Supplier has active purchase orders and cannot be deactivated.");
            SetOriginalVersion(supplier, command.VersionNumber);
            supplier.IsActive = command.IsActive;
            supplier.UpdatedByUserId = scope.UserId;
            AddAudit(scope, null, "SUPPLIER_STATUS_CHANGED", nameof(Supplier), supplier.Id,
                new { supplier.Code, supplier.IsActive });
            await SaveWithConcurrencyHandlingAsync(token);
            return MapSupplier(supplier);
        }, cancellationToken);

    public async Task<PurchaseOrderPageResult> GetPurchaseOrdersAsync(
        PurchaseOrderListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue) InventoryAccessService.EnsurePurchaseReadable(access, query.BranchId.Value);
        var status = NormalizeCodeOptional(query.Status);
        var search = NormalizeOptional(query.Search);
        var orders = _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Supplier)
            .Include(item => item.Lines)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.PurchaseReadableBranchIds.Contains(item.BranchId) &&
                item.LocalOrderDate >= query.From && item.LocalOrderDate <= query.To);
        if (query.BranchId.HasValue) orders = orders.Where(item => item.BranchId == query.BranchId.Value);
        if (query.SupplierId.HasValue) orders = orders.Where(item => item.SupplierId == query.SupplierId.Value);
        if (status is not null) orders = orders.Where(item => item.Status == status);
        if (search is not null)
            orders = orders.Where(item =>
                (item.PurchaseOrderNumber != null && item.PurchaseOrderNumber.Contains(search)) ||
                item.SupplierCodeSnapshot.Contains(search) ||
                item.SupplierNameEnglishSnapshot.Contains(search) ||
                item.SupplierNameArabicSnapshot.Contains(search));
        var totalCount = await orders.CountAsync(cancellationToken);
        var entities = await orders
            .OrderByDescending(item => item.LocalOrderDate)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new PurchaseOrderPageResult(
            entities.Select(MapPurchaseOrderSummary).ToArray(),
            query.Page, query.PageSize, totalCount, Pages(totalCount, query.PageSize));
    }

    public async Task<PurchaseOrderDetailsResult> GetPurchaseOrderAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var order = await GetPurchaseOrderEntityAsync(scope.SalonId, id, false, cancellationToken);
        InventoryAccessService.EnsurePurchaseReadable(access, order.BranchId);
        return MapPurchaseOrderDetails(order);
    }

    public Task<PurchaseOrderDetailsResult> CreatePurchaseOrderAsync(
        CreatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsurePurchaseManageable(access, command.BranchId);
            var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, command.BranchId, token);
            InventoryRuntimeResolver.EnsureBusinessDate(command.LocalOrderDate, runtime, "localOrderDate");
            var idempotency = await ResolvePurchaseOrderIdempotencyAsync(scope.SalonId, command, token);
            if (idempotency.Replayed is not null) return idempotency.Replayed;
            var supplier = await GetActiveSupplierAsync(scope.SalonId, command.SupplierId, token);
            var lines = await BuildPurchaseOrderLinesAsync(scope, runtime, command.Lines, token);
            var totals = CalculatePurchaseOrderTotals(runtime, lines, command.DiscountAmount, command.TaxAmount);
            var order = new PurchaseOrder
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                SupplierId = supplier.Id,
                Status = PurchaseOrderStatuses.Draft,
                SupplierCodeSnapshot = supplier.Code,
                SupplierNameEnglishSnapshot = supplier.NameEnglish,
                SupplierNameArabicSnapshot = supplier.NameArabic,
                SupplierMobileSnapshot = supplier.MobileNormalized,
                SupplierTaxRegistrationSnapshot = supplier.TaxRegistrationNumber,
                CurrencyCodeSnapshot = runtime.CurrencyCode,
                CurrencyDecimalDigitsSnapshot = runtime.CurrencyDecimalDigits,
                TimeZoneIdSnapshot = runtime.TimeZoneId,
                LocalOrderDate = command.LocalOrderDate,
                ExpectedDeliveryDate = command.ExpectedDeliveryDate,
                SubtotalAmount = totals.Subtotal,
                DiscountAmount = command.DiscountAmount,
                TaxAmount = command.TaxAmount,
                TotalAmount = totals.Total,
                Notes = NormalizeOptional(command.Notes),
                CreatedByUserId = scope.UserId
            };
            foreach (var line in lines) { line.PurchaseOrderId = order.Id; order.Lines.Add(line); }
            order.StatusHistory.Add(NewPurchaseHistory(order, null, PurchaseOrderStatuses.Draft, null, scope.UserId));
            _dbContext.PurchaseOrders.Add(order);
            if (idempotency.Record is not null) _dbContext.IdempotencyRecords.Add(idempotency.Record);
            AddAudit(scope, runtime.BranchId, "PURCHASE_ORDER_CREATED", nameof(PurchaseOrder), order.Id,
                new { Supplier = supplier.Code, order.LocalOrderDate, Lines = lines.Count, order.TotalAmount });
            await SaveWithWriteHandlingAsync("Purchase order relation or idempotency key already exists.", token);
            var result = await ReloadPurchaseOrderAsync(scope.SalonId, order.Id, token);
            if (idempotency.Record is not null)
            {
                idempotency.Record.ResponseStatusCode = 201;
                idempotency.Record.ResponseBodyJson = JsonSerializer.Serialize(result, JsonOptions);
                await SaveWithConcurrencyHandlingAsync(token);
            }
            return result;
        }, cancellationToken);

    public Task<PurchaseOrderDetailsResult> UpdatePurchaseOrderAsync(
        UpdatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var order = await GetPurchaseOrderEntityAsync(scope.SalonId, command.Id, true, token);
            InventoryAccessService.EnsurePurchaseManageable(access, order.BranchId);
            InventoryAccessService.EnsurePurchaseManageable(access, command.BranchId);
            EnsureVersion(order.VersionNumber, command.VersionNumber);
            if (!PurchaseOrderLifecycle.CanEdit(order.Status))
                throw new InventoryPurchaseConflictException("Only draft purchase orders can be edited.");
            var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, command.BranchId, token);
            InventoryRuntimeResolver.EnsureBusinessDate(command.LocalOrderDate, runtime, "localOrderDate");
            var supplier = await GetActiveSupplierAsync(scope.SalonId, command.SupplierId, token);
            var lines = await BuildPurchaseOrderLinesAsync(scope, runtime, command.Lines, token);
            var totals = CalculatePurchaseOrderTotals(runtime, lines, command.DiscountAmount, command.TaxAmount);
            SetOriginalVersion(order, command.VersionNumber);
            _dbContext.PurchaseOrderLines.RemoveRange(order.Lines);
            order.Lines.Clear();
            foreach (var line in lines) { line.PurchaseOrderId = order.Id; order.Lines.Add(line); }
            order.BranchId = runtime.BranchId;
            order.SupplierId = supplier.Id;
            order.SupplierCodeSnapshot = supplier.Code;
            order.SupplierNameEnglishSnapshot = supplier.NameEnglish;
            order.SupplierNameArabicSnapshot = supplier.NameArabic;
            order.SupplierMobileSnapshot = supplier.MobileNormalized;
            order.SupplierTaxRegistrationSnapshot = supplier.TaxRegistrationNumber;
            order.CurrencyCodeSnapshot = runtime.CurrencyCode;
            order.CurrencyDecimalDigitsSnapshot = runtime.CurrencyDecimalDigits;
            order.TimeZoneIdSnapshot = runtime.TimeZoneId;
            order.LocalOrderDate = command.LocalOrderDate;
            order.ExpectedDeliveryDate = command.ExpectedDeliveryDate;
            order.SubtotalAmount = totals.Subtotal;
            order.DiscountAmount = command.DiscountAmount;
            order.TaxAmount = command.TaxAmount;
            order.TotalAmount = totals.Total;
            order.Notes = NormalizeOptional(command.Notes);
            order.UpdatedByUserId = scope.UserId;
            AddAudit(scope, runtime.BranchId, "PURCHASE_ORDER_UPDATED", nameof(PurchaseOrder), order.Id,
                new { Supplier = supplier.Code, order.LocalOrderDate, Lines = lines.Count, order.TotalAmount });
            await SaveWithWriteHandlingAsync("Purchase order line relation already exists.", token);
            return await ReloadPurchaseOrderAsync(scope.SalonId, order.Id, token);
        }, cancellationToken);

    public Task<PurchaseOrderDetailsResult> SubmitPurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(command, PurchaseOrderStatuses.Submitted, PurchasePermission.Manage, false, cancellationToken);

    public Task<PurchaseOrderDetailsResult> ApprovePurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(command, PurchaseOrderStatuses.Approved, PurchasePermission.Approve, false, cancellationToken);

    public Task<PurchaseOrderDetailsResult> RejectPurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(command, PurchaseOrderStatuses.Rejected, PurchasePermission.Approve, true, cancellationToken);

    public Task<PurchaseOrderDetailsResult> CancelPurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(command, PurchaseOrderStatuses.Cancelled, PurchasePermission.Manage, true, cancellationToken);

    public Task<PurchaseOrderDetailsResult> ClosePurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(command, PurchaseOrderStatuses.Closed, PurchasePermission.Manage, false, cancellationToken);

    private Task<PurchaseOrderDetailsResult> ChangePurchaseOrderStatusAsync(
        PurchaseOrderLifecycleCommand command,
        string targetStatus,
        PurchasePermission permission,
        bool requireReason,
        CancellationToken cancellationToken) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var order = await GetPurchaseOrderEntityAsync(scope.SalonId, command.Id, true, token);
            if (permission == PurchasePermission.Approve)
                InventoryAccessService.EnsurePurchaseApprovable(access, order.BranchId);
            else
                InventoryAccessService.EnsurePurchaseManageable(access, order.BranchId);
            EnsureVersion(order.VersionNumber, command.VersionNumber);
            if (!PurchaseOrderLifecycle.CanTransition(order.Status, targetStatus))
                throw new InventoryPurchaseConflictException($"Purchase order cannot transition from {order.Status} to {targetStatus}.");
            var reason = NormalizeOptional(command.Reason);
            if (requireReason && reason is null)
                throw Validation("reason", "A reason is required for this lifecycle action.");
            if (targetStatus == PurchaseOrderStatuses.Closed && order.Lines.Any(line => line.ReceivedQuantity < line.OrderedQuantity))
                throw new InventoryPurchaseConflictException("Purchase order cannot be closed until all lines are fully received.");
            var previous = order.Status;
            var now = DateTime.UtcNow;
            SetOriginalVersion(order, command.VersionNumber);
            order.Status = targetStatus;
            order.UpdatedByUserId = scope.UserId;
            switch (targetStatus)
            {
                case PurchaseOrderStatuses.Submitted:
                    var runtime = await _runtimeResolver.ResolveBranchAsync(scope.SalonId, order.BranchId, token);
                    order.PurchaseOrderNumber ??= await _stockLedger.AllocateNumberAsync(
                        scope, runtime, PurchaseOrderDocumentType, "PO", token);
                    order.SubmittedAtUtc = now;
                    break;
                case PurchaseOrderStatuses.Approved: order.ApprovedAtUtc = now; break;
                case PurchaseOrderStatuses.Rejected: order.RejectedAtUtc = now; order.RejectionReason = reason; break;
                case PurchaseOrderStatuses.Cancelled: order.CancelledAtUtc = now; order.CancellationReason = reason; break;
                case PurchaseOrderStatuses.Closed: order.ClosedAtUtc = now; order.CloseReason = reason; break;
            }
            _dbContext.PurchaseOrderStatusHistory.Add(
                NewPurchaseHistory(order, previous, targetStatus, reason, scope.UserId));
            AddAudit(scope, order.BranchId, $"PURCHASE_ORDER_{targetStatus}", nameof(PurchaseOrder), order.Id,
                new { order.PurchaseOrderNumber, PreviousStatus = previous, NewStatus = targetStatus, Reason = reason });
            AddOutbox("PurchaseOrderStatusChanged", new
            {
                PurchaseOrderId = order.Id,
                order.PurchaseOrderNumber,
                order.SalonId,
                order.BranchId,
                order.SupplierId,
                PreviousStatus = previous,
                NewStatus = targetStatus
            });
            await SaveWithConcurrencyHandlingAsync(token);
            return await ReloadPurchaseOrderAsync(scope.SalonId, order.Id, token);
        }, cancellationToken);

    private async Task<List<PurchaseOrderLine>> BuildPurchaseOrderLinesAsync(
        InventoryScope scope,
        InventoryBranchRuntime runtime,
        IReadOnlyCollection<PurchaseOrderLineInput> inputs,
        CancellationToken cancellationToken)
    {
        var productIds = inputs.Select(item => item.ProductId).ToArray();
        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && productIds.Contains(item.Id) &&
                item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (products.Count != productIds.Length)
            throw new InventoryPurchaseConflictException("Select active products from the current salon.");
        var lines = new List<PurchaseOrderLine>(inputs.Count);
        var order = 0;
        foreach (var input in inputs)
        {
            InventoryRuntimeResolver.EnsureMoneyPrecision(input.UnitCost, runtime, $"lines[{order}].unitCost");
            InventoryRuntimeResolver.EnsureMoneyPrecision(input.DiscountAmount, runtime, $"lines[{order}].discountAmount");
            InventoryRuntimeResolver.EnsureMoneyPrecision(input.TaxAmount, runtime, $"lines[{order}].taxAmount");
            var product = products[input.ProductId];
            var total = InventoryRuntimeResolver.RoundMoney(
                input.OrderedQuantity * input.UnitCost - input.DiscountAmount + input.TaxAmount, runtime);
            if (total < 0) throw Validation($"lines[{order}].discountAmount", "Line total cannot be negative.");
            lines.Add(new PurchaseOrderLine
            {
                SalonId = scope.SalonId,
                ProductId = product.Id,
                ProductCodeSnapshot = product.Code,
                ProductNameEnglishSnapshot = product.NameEnglish,
                ProductNameArabicSnapshot = product.NameArabic,
                UnitOfMeasureSnapshot = product.UnitOfMeasure,
                OrderedQuantity = input.OrderedQuantity,
                ReceivedQuantity = 0,
                UnitCostSnapshot = input.UnitCost,
                DiscountAmount = input.DiscountAmount,
                TaxAmount = input.TaxAmount,
                TotalAmount = total,
                DisplayOrder = order,
                Notes = NormalizeOptional(input.Notes),
                CreatedByUserId = scope.UserId
            });
            order++;
        }
        return lines;
    }

    private static PurchaseTotals CalculatePurchaseOrderTotals(
        InventoryBranchRuntime runtime,
        IReadOnlyCollection<PurchaseOrderLine> lines,
        decimal headerDiscount,
        decimal headerTax)
    {
        InventoryRuntimeResolver.EnsureMoneyPrecision(headerDiscount, runtime, "discountAmount");
        InventoryRuntimeResolver.EnsureMoneyPrecision(headerTax, runtime, "taxAmount");
        var subtotal = InventoryRuntimeResolver.RoundMoney(lines.Sum(line => line.TotalAmount), runtime);
        if (headerDiscount > subtotal) throw Validation("discountAmount", "Order discount cannot exceed subtotal.");
        var total = InventoryRuntimeResolver.RoundMoney(subtotal - headerDiscount + headerTax, runtime);
        return new PurchaseTotals(subtotal, total);
    }

    private async Task<Supplier> GetActiveSupplierAsync(Guid salonId, Guid supplierId, CancellationToken token) =>
        await _dbContext.Suppliers.SingleOrDefaultAsync(item =>
            item.Id == supplierId && item.SalonId == salonId && item.IsActive && item.DeletedAtUtc == null, token)
        ?? throw new InventoryPurchaseNotFoundException("Active supplier was not found.");

    private async Task<Supplier> GetSupplierEntityAsync(Guid salonId, Guid id, bool tracking, CancellationToken token)
    {
        IQueryable<Supplier> query = _dbContext.Suppliers;
        if (!tracking) query = query.AsNoTracking();
        return await query.SingleOrDefaultAsync(item => item.Id == id && item.SalonId == salonId && item.DeletedAtUtc == null, token)
            ?? throw new InventoryPurchaseNotFoundException("Supplier was not found.");
    }

    private IQueryable<PurchaseOrder> PurchaseOrderQuery(bool tracking)
    {
        IQueryable<PurchaseOrder> query = _dbContext.PurchaseOrders
            .Include(item => item.Branch)
            .Include(item => item.Supplier)
            .Include(item => item.Lines)
                .ThenInclude(item => item.Product)
            .Include(item => item.StatusHistory);
        return tracking ? query : query.AsNoTracking();
    }

    private async Task<PurchaseOrder> GetPurchaseOrderEntityAsync(Guid salonId, Guid id, bool tracking, CancellationToken token) =>
        await PurchaseOrderQuery(tracking).SingleOrDefaultAsync(item => item.Id == id && item.SalonId == salonId, token)
        ?? throw new InventoryPurchaseNotFoundException("Purchase order was not found.");

    private async Task<PurchaseOrderDetailsResult> ReloadPurchaseOrderAsync(Guid salonId, Guid id, CancellationToken token) =>
        MapPurchaseOrderDetails(await GetPurchaseOrderEntityAsync(salonId, id, false, token));

    private async Task<PurchaseOrderIdempotency> ResolvePurchaseOrderIdempotencyAsync(
        Guid salonId,
        CreatePurchaseOrderCommand command,
        CancellationToken token)
    {
        var key = NormalizeOptional(command.IdempotencyKey);
        if (key is null) return new PurchaseOrderIdempotency(null, null);
        var scope = $"{PurchaseOrderCreateScope}:{salonId:N}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(command, JsonOptions))));
        var existing = await _dbContext.IdempotencyRecords.SingleOrDefaultAsync(item =>
            item.Scope == scope && item.IdempotencyKey == key, token);
        if (existing is not null)
        {
            if (existing.RequestHash != hash)
                throw new InventoryPurchaseConflictException("The idempotency key was already used with a different purchase-order request.");
            if (string.IsNullOrWhiteSpace(existing.ResponseBodyJson))
                throw new InventoryPurchaseConflictException("The purchase-order request is still being processed.");
            try
            {
                return new PurchaseOrderIdempotency(null,
                    JsonSerializer.Deserialize<PurchaseOrderDetailsResult>(existing.ResponseBodyJson, JsonOptions)
                    ?? throw new JsonException("Stored response is empty."));
            }
            catch (JsonException exception)
            {
                throw new InventoryPurchaseConflictException($"Stored purchase-order response is invalid: {exception.Message}");
            }
        }
        return new PurchaseOrderIdempotency(new IdempotencyRecord
        {
            Scope = scope,
            IdempotencyKey = key,
            RequestHash = hash,
            ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
        }, null);
    }

    private static SupplierDetailsResult MapSupplier(Supplier item) => new(
        item.Id, item.Code, item.NameEnglish, item.NameArabic, item.ContactPerson,
        item.MobileNormalized, item.EmailNormalized, item.TaxRegistrationNumber,
        item.AddressEnglish, item.AddressArabic, item.PaymentTermsDays, item.Notes,
        item.IsActive, item.VersionNumber);

    private static PurchaseOrderSummaryResult MapPurchaseOrderSummary(PurchaseOrder item) => new(
        item.Id, item.PurchaseOrderNumber, item.BranchId, item.Branch.Code, item.Branch.Name,
        item.SupplierId, item.SupplierCodeSnapshot, item.SupplierNameEnglishSnapshot,
        item.Status, item.LocalOrderDate, item.ExpectedDeliveryDate,
        item.CurrencyCodeSnapshot, item.TotalAmount, item.Lines.Count, item.VersionNumber);

    private static PurchaseOrderDetailsResult MapPurchaseOrderDetails(PurchaseOrder item) => new(
        item.Id, item.PurchaseOrderNumber, item.BranchId, item.Branch.Code, item.Branch.Name,
        item.SupplierId, item.SupplierCodeSnapshot, item.SupplierNameEnglishSnapshot,
        item.SupplierNameArabicSnapshot, item.SupplierMobileSnapshot,
        item.SupplierTaxRegistrationSnapshot, item.Status, item.LocalOrderDate,
        item.ExpectedDeliveryDate, item.CurrencyCodeSnapshot,
        item.CurrencyDecimalDigitsSnapshot, item.TimeZoneIdSnapshot,
        item.SubtotalAmount, item.DiscountAmount, item.TaxAmount, item.TotalAmount,
        item.Notes, item.RejectionReason, item.CancellationReason, item.CloseReason,
        item.SubmittedAtUtc, item.ApprovedAtUtc, item.RejectedAtUtc,
        item.CancelledAtUtc, item.ClosedAtUtc,
        item.Lines.OrderBy(line => line.DisplayOrder).Select(line => new PurchaseOrderLineResult(
            line.Id, line.ProductId, line.ProductCodeSnapshot,
            line.ProductNameEnglishSnapshot, line.ProductNameArabicSnapshot,
            line.UnitOfMeasureSnapshot, line.OrderedQuantity, line.ReceivedQuantity,
            line.OrderedQuantity - line.ReceivedQuantity, line.UnitCostSnapshot,
            line.DiscountAmount, line.TaxAmount, line.TotalAmount,
            line.DisplayOrder, line.Notes, line.VersionNumber)).ToArray(),
        item.StatusHistory.OrderBy(history => history.ChangedAtUtc).Select(history =>
            new PurchaseOrderStatusHistoryResult(history.Id, history.FromStatus,
                history.ToStatus, history.Reason, history.ChangedAtUtc,
                history.ChangedByUserId, history.BranchIdSnapshot,
                history.MetadataJson)).ToArray(),
        item.VersionNumber);

    private static PurchaseOrderStatusHistory NewPurchaseHistory(
        PurchaseOrder order, string? from, string to, string? reason, Guid userId) => new()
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

    private void AddAudit(InventoryScope scope, Guid? branchId, string action, string entity, Guid entityId, object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = entity,
            EntityId = entityId.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata, JsonOptions)
        });

    private void AddOutbox(string type, object payload) => _dbContext.OutboxMessages.Add(new OutboxMessage
    {
        MessageType = type,
        PayloadJson = JsonSerializer.Serialize(payload, JsonOptions),
        OccurredAtUtc = DateTime.UtcNow,
        AvailableAtUtc = DateTime.UtcNow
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

    private async Task SaveWithConcurrencyHandlingAsync(CancellationToken token)
    {
        try { await _dbContext.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException) { throw new InventoryPurchaseConcurrencyException(); }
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
    {
        if (current != requested) throw new InventoryPurchaseConcurrencyException();
    }

    private static int Pages(int total, int size) => total == 0 ? 0 : (int)Math.Ceiling(total / (double)size);
    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();
    private static string? NormalizeCodeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? NormalizeEmail(string? value) => NormalizeOptional(value)?.ToLowerInvariant();
    private static InventoryPurchaseValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });

    private sealed record PurchaseTotals(decimal Subtotal, decimal Total);
    private sealed record PurchaseOrderIdempotency(IdempotencyRecord? Record, PurchaseOrderDetailsResult? Replayed);
    private enum PurchasePermission { Manage, Approve }
}
