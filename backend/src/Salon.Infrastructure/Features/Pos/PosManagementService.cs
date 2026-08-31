using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Inventory;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed class PosManagementService(
    SalonDbContext dbContext,
    PosAccessService accessService,
    PosBranchRuntimeResolver runtimeResolver,
    PosWorkspaceReader workspaceReader,
    PosSalePricingService pricingService,
    PosDocumentNumberService numberService,
    PosBenefitPostingService benefitPostingService,
    PosInvoiceReader invoiceReader,
    PosReturnService returnService,
    StockLedgerService stockLedgerService)
    : IPosManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly PosAccessService _accessService = accessService;
    private readonly PosBranchRuntimeResolver _runtimeResolver = runtimeResolver;
    private readonly PosWorkspaceReader _workspaceReader = workspaceReader;
    private readonly PosSalePricingService _pricingService = pricingService;
    private readonly PosDocumentNumberService _numberService = numberService;
    private readonly PosBenefitPostingService _benefitPostingService = benefitPostingService;
    private readonly PosInvoiceReader _invoiceReader = invoiceReader;
    private readonly PosReturnService _returnService = returnService;
    private readonly StockLedgerService _stockLedgerService = stockLedgerService;

    public async Task<PosWorkspaceResult> GetWorkspaceAsync(
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty) throw Validation("branchId", "Branch is required.");
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureReadable(access, branchId);
        var runtime = await _runtimeResolver.ResolveAsync(scope.SalonId, branchId, cancellationToken);
        return await _workspaceReader.GetWorkspaceAsync(scope, access, runtime, cancellationToken);
    }

    public async Task<IReadOnlyCollection<PosCatalogItemResult>> GetCatalogAsync(
        PosCatalogQuery query,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(query);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureReadable(access, query.BranchId);
        var runtime = await _runtimeResolver.ResolveAsync(scope.SalonId, query.BranchId, cancellationToken);
        return await _workspaceReader.GetCatalogAsync(scope, runtime, query, cancellationToken);
    }

    public async Task<PosSaleQuoteResult> QuoteAsync(
        QuotePosSaleCommand command,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureSaleCreatable(access, command.Sale.BranchId);
        var runtime = await _runtimeResolver.ResolveAsync(scope.SalonId, command.Sale.BranchId, cancellationToken);
        var priced = await _pricingService.PriceAsync(
            scope,
            runtime,
            command.Sale,
            access.DiscountApplicableBranchIds.Contains(runtime.BranchId),
            cancellationToken);
        return PosSalePricingService.ToQuote(priced, runtime);
    }

    public async Task<PosInvoiceResult> CompleteAsync(
        CompletePosSaleCommand command,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(command);
        var key = command.IdempotencyKey.Trim();
        var requestHash = Hash(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureSaleCreatable(access, command.Sale.BranchId);

        var existing = await FindIdempotentInvoiceAsync(scope.SalonId, key, cancellationToken);
        if (existing is not null)
            return await ReturnIdempotentAsync(existing, requestHash, cancellationToken);

        try
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            var invoiceId = await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, cancellationToken);

                var retry = await _dbContext.SalonInvoices.SingleOrDefaultAsync(item =>
                    item.SalonId == scope.SalonId && item.CompletionIdempotencyKey == key,
                    cancellationToken);
                if (retry is not null)
                {
                    if (!string.Equals(retry.CompletionRequestHash, requestHash, StringComparison.Ordinal))
                        throw new PosConflictException("The idempotency key was used for a different POS sale.");
                    await transaction.CommitAsync(cancellationToken);
                    return retry.Id;
                }

                var runtime = await _runtimeResolver.ResolveAsync(
                    scope.SalonId, command.Sale.BranchId, cancellationToken);
                var priced = await _pricingService.PriceAsync(
                    scope,
                    runtime,
                    command.Sale,
                    access.DiscountApplicableBranchIds.Contains(runtime.BranchId),
                    cancellationToken);
                var paymentMethods = await ValidatePaymentsAsync(
                    scope, runtime, priced.GrandTotalAmount, command.Payments, cancellationToken);

                var invoice = await CreateInvoiceAsync(
                    scope, runtime, priced, command.Sale, key, requestHash, cancellationToken);
                var invoiceLines = AddLines(invoice, priced, scope, runtime);
                AddAdjustments(invoice, invoiceLines, priced, scope);
                await AddPaymentsAsync(
                    invoice, scope, runtime, command.Payments, paymentMethods, cancellationToken);

                _dbContext.SalonInvoices.Add(invoice);
                await PostStockAsync(scope, runtime, priced, invoice, invoiceLines, key, cancellationToken);
                await _benefitPostingService.PostPurchasesAsync(
                    scope, runtime, priced, invoice, invoiceLines, cancellationToken);
                CompleteAppointment(priced.Appointment, scope, runtime);
                await UpdateCustomerVisitAsync(priced.Customer, scope, cancellationToken);
                AddAuditAndOutbox(invoice, scope, runtime);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return invoice.Id;
            });

            return await _invoiceReader.GetAsync(scope.SalonId, invoiceId, cancellationToken);
        }
        catch (InventoryPurchaseConflictException exception)
        {
            throw new PosConflictException(exception.Message);
        }
        catch (InventoryPurchaseNotFoundException exception)
        {
            throw new PosNotFoundException(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PosConcurrencyException();
        }
        catch (DbUpdateException)
        {
            _dbContext.ChangeTracker.Clear();
            existing = await FindIdempotentInvoiceAsync(scope.SalonId, key, cancellationToken);
            if (existing is not null)
                return await ReturnIdempotentAsync(existing, requestHash, cancellationToken);
            throw new PosConflictException("The POS sale could not be completed because related data changed.");
        }
    }

    public async Task<PosInvoicePageResult> GetInvoicesAsync(
        PosInvoiceListQuery query,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(query);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        if (query.BranchId is Guid branchId) PosAccessService.EnsureReadable(access, branchId);
        if (access.ReadableBranchIds.Count == 0)
            throw new PosNotFoundException("No readable POS branch is available.");
        return await _invoiceReader.GetPageAsync(
            scope.SalonId, access.ReadableBranchIds, query, cancellationToken);
    }

    public async Task<PosInvoiceResult> GetInvoiceAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw new PosNotFoundException("POS invoice was not found.");
        var (scope, access) = await GetAccessAsync(cancellationToken);
        var branchId = await _dbContext.SalonInvoices.AsNoTracking()
            .Where(item => item.Id == id && item.SalonId == scope.SalonId)
            .Select(item => (Guid?)item.BranchId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PosNotFoundException("POS invoice was not found.");
        PosAccessService.EnsureReadable(access, branchId);
        return await _invoiceReader.GetAsync(scope.SalonId, id, cancellationToken);
    }

    public Task<PosInvoiceResult> ReturnAsync(
        CreatePosReturnCommand command,
        CancellationToken cancellationToken = default) =>
        _returnService.ReturnAsync(command, cancellationToken);

    public Task<PosInvoiceResult> VoidAsync(
        VoidPosInvoiceCommand command,
        CancellationToken cancellationToken = default) =>
        _returnService.VoidAsync(command, cancellationToken);

    private async Task<(PosScope Scope, PosAccessSnapshot Access)> GetAccessAsync(
        CancellationToken cancellationToken)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        return (scope, access);
    }

    private async Task<SalonInvoice?> FindIdempotentInvoiceAsync(
        Guid salonId,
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
            AppointmentId = sale.Appointment?.Id,
            CustomerId = sale.Customer?.Id,
            InvoiceNumber = await _numberService.AllocateAsync(
                scope, runtime, "INVOICE", "INV", cancellationToken),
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

    private static List<InvoiceLine> AddLines(
        SalonInvoice invoice,
        PricedPosSale sale,
        PosScope scope,
        PosBranchRuntime runtime)
    {
        var result = new List<InvoiceLine>(sale.Lines.Count);
        foreach (var priced in sale.Lines)
        {
            var line = new InvoiceLine
            {
                SalonId = scope.SalonId,
                InvoiceId = invoice.Id,
                ItemReferenceId = priced.ItemId,
                ServiceId = priced.Type == InvoiceLineTypes.Service ? priced.ItemId : null,
                ProductId = priced.Type == InvoiceLineTypes.Product ? priced.ItemId : null,
                MembershipPlanId = priced.Type == InvoiceLineTypes.Membership ? priced.ItemId : null,
                ServicePackageId = priced.Type == InvoiceLineTypes.Package ? priced.ItemId : null,
                AppointmentServiceId = priced.AppointmentServiceId,
                AppointmentId = priced.AppointmentServiceId is null ? null : sale.Appointment?.Id,
                LineType = priced.Type,
                ItemCodeSnapshot = priced.Code,
                ItemNameEnglishSnapshot = priced.NameEnglish,
                ItemNameArabicSnapshot = priced.NameArabic,
                UnitOfMeasureSnapshot = priced.UnitOfMeasure,
                Quantity = priced.Quantity,
                CatalogUnitPriceSnapshot = priced.CatalogUnitPrice,
                ChargedUnitPriceSnapshot = priced.ChargedUnitPrice,
                PriceOverrideReason = priced.PriceOverrideReason,
                ProductUnitCostSnapshot = priced.ProductUnitCost,
                ProductTotalCostSnapshot = priced.ProductUnitCost is null
                    ? null
                    : PosMoney.Currency(priced.ProductUnitCost.Value * priced.Quantity, runtime),
                GrossAmount = priced.GrossAmount,
                LineAdjustmentAmount = priced.LineAdjustmentAmount,
                AllocatedInvoiceAdjustmentAmount = priced.InvoiceAdjustmentAmount,
                DiscountedAmount = priced.GrossAmount - priced.LineAdjustmentAmount - priced.InvoiceAdjustmentAmount,
                TaxableBaseAmount = priced.TaxableAmount,
                TaxAmount = priced.TaxAmount,
                LineTotalAmount = priced.TotalAmount,
                PricesIncludeTaxSnapshot = runtime.PricesIncludeTax,
                DisplayOrder = priced.DisplayOrder,
                Notes = priced.Notes,
                CreatedByUserId = scope.UserId
            };
            foreach (var employee in priced.Employees)
            {
                line.Employees.Add(new InvoiceLineEmployee
                {
                    SalonId = scope.SalonId,
                    InvoiceId = invoice.Id,
                    InvoiceLineId = line.Id,
                    InvoiceLineType = InvoiceLineTypes.Service,
                    EmployeeId = employee.EmployeeId,
                    EmployeeCodeSnapshot = employee.Code,
                    EmployeeNameSnapshot = employee.Name,
                    IsPrimary = employee.IsPrimary,
                    ContributionMethod = employee.ContributionMethod,
                    ContributionValue = employee.ContributionValue
                });
            }
            foreach (var component in priced.TaxComponents)
            {
                line.TaxComponents.Add(new InvoiceLineTaxComponent
                {
                    SalonId = scope.SalonId,
                    InvoiceId = invoice.Id,
                    InvoiceLineId = line.Id,
                    TaxSchemeId = component.TaxSchemeId,
                    TaxComponentId = component.TaxComponentId,
                    ComponentCodeSnapshot = component.Code,
                    ComponentNameEnglishSnapshot = component.Name,
                    ComponentNameArabicSnapshot = component.Name,
                    PricesIncludeTaxSnapshot = component.PricesIncludeTax,
                    RatePercentageSnapshot = component.Rate,
                    TaxableAmount = component.TaxableAmount,
                    TaxAmount = component.TaxAmount,
                    CalculationOrder = component.CalculationOrder,
                    DisplayOrder = component.DisplayOrder
                });
            }
            invoice.Lines.Add(line);
            result.Add(line);
        }
        return result;
    }

    private static void AddAdjustments(
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> lines,
        PricedPosSale sale,
        PosScope scope)
    {
        foreach (var priced in sale.Adjustments)
        {
            var adjustment = new InvoiceAdjustment
            {
                SalonId = scope.SalonId,
                InvoiceId = invoice.Id,
                InvoiceLineId = priced.LineIndex is int lineIndex ? lines[lineIndex].Id : null,
                Scope = priced.LineIndex.HasValue ? InvoiceAdjustmentScopes.Line : InvoiceAdjustmentScopes.Invoice,
                AdjustmentType = InvoiceAdjustmentTypes.ManualDiscount,
                CalculationMethod = priced.CalculationMethod,
                RequestedValue = priced.RequestedValue,
                CalculatedAmount = priced.Amount,
                Reason = priced.Reason,
                DisplayOrder = priced.DisplayOrder
            };
            foreach (var allocation in priced.Allocations)
            {
                adjustment.Allocations.Add(new InvoiceAdjustmentAllocation
                {
                    SalonId = scope.SalonId,
                    InvoiceId = invoice.Id,
                    InvoiceAdjustmentId = adjustment.Id,
                    InvoiceLineId = lines[allocation.LineIndex].Id,
                    AdjustmentScope = InvoiceAdjustmentScopes.Invoice,
                    AllocatedAmount = allocation.Amount,
                    DisplayOrder = allocation.DisplayOrder
                });
            }
            invoice.Adjustments.Add(adjustment);
        }
    }

    private async Task AddPaymentsAsync(
        SalonInvoice invoice,
        PosScope scope,
        PosBranchRuntime runtime,
        IReadOnlyCollection<PosPaymentInput> inputs,
        IReadOnlyDictionary<Guid, EffectivePaymentMethod> methods,
        CancellationToken cancellationToken)
    {
        var index = 0;
        foreach (var input in inputs)
        {
            var method = methods[input.SalonPaymentMethodId];
            var isCash = method.Code == "CASH";
            var now = DateTime.UtcNow;
            var payment = new InvoicePayment
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                InvoiceId = invoice.Id,
                PaymentNumber = await _numberService.AllocateAsync(
                    scope, runtime, "PAYMENT", "PAY", cancellationToken),
                SalonPaymentMethodId = method.SalonPaymentMethodId,
                PaymentMethodId = method.PaymentMethodId,
                MethodCodeSnapshot = method.Code,
                MethodNameSnapshot = method.Name,
                ProviderCodeSnapshot = method.ProviderCode,
                Direction = InvoicePaymentDirections.Payment,
                Status = InvoicePaymentStatuses.Succeeded,
                Amount = input.Amount,
                CashTenderedAmount = isCash ? input.CashTenderedAmount : null,
                CashChangeReturnedAmount = isCash ? input.CashTenderedAmount!.Value - input.Amount : null,
                CurrencyCodeSnapshot = runtime.CurrencyCode,
                ExternalReference = NormalizeOptional(input.ExternalReference),
                MaskedDisplayData = NormalizeOptional(input.MaskedDisplayData),
                IdempotencyKey = Hash($"{invoice.CompletionIdempotencyKey}|PAYMENT|{index}"),
                RequestHash = Hash(input),
                SucceededAtUtc = now,
                CreatedByUserId = scope.UserId
            };
            payment.StatusHistory.Add(new InvoicePaymentStatusHistory
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                InvoiceId = invoice.Id,
                InvoicePaymentId = payment.Id,
                FromStatus = null,
                ToStatus = InvoicePaymentStatuses.Succeeded,
                Reason = "Manual POS payment recorded.",
                ChangedAtUtc = now,
                ChangedByUserId = scope.UserId
            });
            invoice.Payments.Add(payment);
            index++;
        }
    }

    private async Task<IReadOnlyDictionary<Guid, EffectivePaymentMethod>> ValidatePaymentsAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        decimal grandTotal,
        IReadOnlyCollection<PosPaymentInput> inputs,
        CancellationToken cancellationToken)
    {
        if (grandTotal == 0 && inputs.Count != 0)
            throw new PosConflictException("A zero-total POS sale must not contain payments.");
        if (grandTotal > 0 && inputs.Count == 0)
            throw new PosConflictException("At least one payment is required for a non-zero POS sale.");
        if (PosMoney.Currency(inputs.Sum(item => item.Amount), runtime) != grandTotal)
            throw new PosConflictException("Split payments must equal the POS grand total exactly.");

        var methodIds = inputs.Select(item => item.SalonPaymentMethodId).Distinct().ToArray();
        var rows = await _dbContext.SalonPaymentMethods.AsNoTracking()
            .Include(item => item.PaymentMethod)
            .Where(item => item.SalonId == scope.SalonId && methodIds.Contains(item.Id) &&
                           item.IsEnabled && item.PaymentMethod.IsActive && item.PaymentMethod.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);
        var overrides = await _dbContext.BranchPaymentMethodOverrides.AsNoTracking()
            .Where(item => item.BranchId == runtime.BranchId &&
                           rows.Select(row => row.PaymentMethodId).Contains(item.PaymentMethodId))
            .ToDictionaryAsync(item => item.PaymentMethodId, cancellationToken);
        // Workspace aur completion dono same country-approved payment contract follow karein.
        var allowedCodes = runtime.CountryCode switch
        {
            "IN" => new HashSet<string>(["CASH", "CARD", "UPI", "NET_BANKING", "WALLET"], StringComparer.Ordinal),
            "KW" => new HashSet<string>(["CASH", "CARD", "WAMD", "KNET", "VISA", "MASTERCARD", "APPLE_PAY"], StringComparer.Ordinal),
            _ => throw new PosConflictException($"Country '{runtime.CountryCode}' is not supported by POS.")
        };

        var methods = rows
            .Where(item => allowedCodes.Contains(item.PaymentMethod.Code))
            .Where(item => !overrides.TryGetValue(item.PaymentMethodId, out var branchOverride) || branchOverride.IsEnabled)
            .ToDictionary(item => item.Id, item => new EffectivePaymentMethod(
                item.Id, item.PaymentMethodId, item.PaymentMethod.Code, item.DisplayName, item.ProviderCode));
        if (methods.Count != methodIds.Length)
            throw new PosNotFoundException("A selected payment method is unavailable for this POS branch.");

        var index = 0;
        foreach (var input in inputs)
        {
            if (PosMoney.Currency(input.Amount, runtime) != input.Amount)
                throw Validation($"payments[{index}].amount",
                    $"Payment amount supports {runtime.CurrencyDecimalDigits} decimal places.");
            var method = methods[input.SalonPaymentMethodId];
            if (method.Code == "CASH")
            {
                if (input.CashTenderedAmount is null ||
                    PosMoney.Currency(input.CashTenderedAmount.Value, runtime) != input.CashTenderedAmount.Value ||
                    input.CashTenderedAmount.Value < input.Amount)
                    throw Validation($"payments[{index}].cashTenderedAmount",
                        "Cash tender must be precise and at least the cash payment amount.");
            }
            else
            {
                if (input.CashTenderedAmount is not null)
                    throw Validation($"payments[{index}].cashTenderedAmount",
                        "Cash tender is allowed only for CASH payments.");
                if (string.IsNullOrWhiteSpace(input.ExternalReference))
                    throw Validation($"payments[{index}].externalReference",
                        "A safe external reference is required for a manual non-cash payment.");
            }
            index++;
        }
        return methods;
    }

    private async Task PostStockAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var stockLines = sale.Lines.Select((line, index) => (line, index))
            .Where(item => item.line.Type == InvoiceLineTypes.Product && item.line.TrackStock)
            .Select(item => new StockPostingLine(
                item.line.ItemId,
                -item.line.Quantity,
                item.line.ProductUnitCost,
                invoiceLines[item.index].Id))
            .ToArray();
        if (stockLines.Length == 0) return;

        await _stockLedgerService.PostAsync(
            new InventoryScope(scope.UserId, scope.SalonId, scope.CurrentBranchId),
            new InventoryBranchRuntime(
                runtime.BranchId, runtime.BranchCode, runtime.BranchName,
                runtime.CurrencyCode, runtime.CurrencyDecimalDigits,
                runtime.TimeZoneId, runtime.TimeZone, runtime.TodayLocalDate),
            StockTransactionTypes.PosSale,
            sale.LocalBusinessDate,
            StockReferenceTypes.Invoice,
            invoice.Id,
            invoice.InvoiceNumber,
            "POS sale stock deduction.",
            Hash($"{idempotencyKey}|STOCK"),
            null,
            stockLines,
            cancellationToken);
    }

    private static void CompleteAppointment(
        SalonAppointment? appointment,
        PosScope scope,
        PosBranchRuntime runtime)
    {
        if (appointment is null) return;
        var previousStatus = appointment.Status;
        appointment.Status = AppointmentStatuses.Completed;
        appointment.CompletedAtUtc = DateTime.UtcNow;
        appointment.UpdatedByUserId = scope.UserId;
        foreach (var service in appointment.Services.Where(item => item.Status != AppointmentServiceStatuses.Cancelled))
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
        if (snapshot is null) return;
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
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });

    private sealed record EffectivePaymentMethod(
        Guid SalonPaymentMethodId,
        Guid PaymentMethodId,
        string Code,
        string Name,
        string? ProviderCode);
}
