using System.Net.Mail;
using System.Text.RegularExpressions;
using KaifacSalon.Domain.Entities;

namespace KaifacSalon.Application.Features.Inventory;

public static partial class InventoryPurchaseValidators
{
    private const decimal MaximumAmount = 999999999999999m;

    public static void ValidateAndThrow(SupplierListQuery query)
    {
        var errors = PageErrors(query.Page, query.PageSize);
        Optional(query.Search, "search", 160, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(CreateSupplierCommand command) =>
        Throw(SupplierErrors(command.Code, command.NameEnglish, command.NameArabic,
            command.ContactPerson, command.Mobile, command.Email,
            command.TaxRegistrationNumber, command.AddressEnglish, command.AddressArabic,
            command.PaymentTermsDays, command.Notes, null));

    public static void ValidateAndThrow(UpdateSupplierCommand command) =>
        Throw(SupplierErrors(command.Code, command.NameEnglish, command.NameArabic,
            command.ContactPerson, command.Mobile, command.Email,
            command.TaxRegistrationNumber, command.AddressEnglish, command.AddressArabic,
            command.PaymentTermsDays, command.Notes, command.VersionNumber));

    public static void ValidateAndThrow(SetSupplierStatusCommand command) =>
        Throw(VersionErrors(command.VersionNumber));

    public static void ValidateAndThrow(CreatePurchaseOrderCommand command) =>
        Throw(PurchaseOrderErrors(command.BranchId, command.SupplierId, command.LocalOrderDate,
            command.ExpectedDeliveryDate, command.DiscountAmount, command.TaxAmount,
            command.Notes, command.Lines, command.IdempotencyKey, null));

    public static void ValidateAndThrow(UpdatePurchaseOrderCommand command) =>
        Throw(PurchaseOrderErrors(command.BranchId, command.SupplierId, command.LocalOrderDate,
            command.ExpectedDeliveryDate, command.DiscountAmount, command.TaxAmount,
            command.Notes, command.Lines, null, command.VersionNumber));

    public static void ValidateAndThrow(PurchaseOrderLifecycleCommand command)
    {
        var errors = VersionErrors(command.VersionNumber);
        Optional(command.Reason, "reason", 1000, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(PurchaseOrderListQuery query)
    {
        var errors = PageErrors(query.Page, query.PageSize);
        DateRange(query.From, query.To, "from", "to", 366, errors);
        OptionalCode(query.Status, "status", 30, errors);
        Optional(query.Search, "search", 160, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(CreateGoodsReceiptCommand command) =>
        Throw(GoodsReceiptErrors(command.PurchaseOrderId, command.LocalReceiptDate,
            command.SupplierInvoiceNumber, command.SupplierInvoiceDate, command.Notes,
            command.Lines, command.IdempotencyKey, null));

    public static void ValidateAndThrow(UpdateGoodsReceiptCommand command) =>
        Throw(GoodsReceiptErrors(Guid.NewGuid(), command.LocalReceiptDate,
            command.SupplierInvoiceNumber, command.SupplierInvoiceDate, command.Notes,
            command.Lines, null, command.VersionNumber));

    public static void ValidateAndThrow(PostGoodsReceiptCommand command)
    {
        var errors = VersionErrors(command.VersionNumber);
        Idempotency(command.IdempotencyKey, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(VoidGoodsReceiptCommand command)
    {
        var errors = VersionErrors(command.VersionNumber);
        Required(command.Reason, "reason", "Void reason", 1000, errors);
        Idempotency(command.IdempotencyKey, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(GoodsReceiptListQuery query)
    {
        var errors = PageErrors(query.Page, query.PageSize);
        DateRange(query.From, query.To, "from", "to", 366, errors);
        OptionalCode(query.Status, "status", 30, errors);
        Optional(query.Search, "search", 160, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(InventoryBalanceQuery query)
    {
        var errors = PageErrors(query.Page, query.PageSize);
        if (query.BranchId == Guid.Empty) errors["branchId"] = ["Branch is required."];
        Optional(query.Search, "search", 160, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(StockMovementQuery query)
    {
        var errors = PageErrors(query.Page, query.PageSize);
        DateRange(query.From, query.To, "from", "to", 366, errors);
        OptionalCode(query.TransactionType, "transactionType", 40, errors);
        Optional(query.Search, "search", 160, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(PostInventoryAdjustmentCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (command.BranchId == Guid.Empty) errors["branchId"] = ["Branch is required."];
        if (command.LocalBusinessDate == default) errors["localBusinessDate"] = ["Business date is required."];
        var type = NormalizeCode(command.TransactionType);
        if (type is not StockTransactionTypes.ManualAdjustment and not StockTransactionTypes.DamageWastage)
            errors["transactionType"] = ["Adjustment type must be MANUAL_ADJUSTMENT or DAMAGE_WASTAGE."];
        Required(command.Reason, "reason", "Reason", 1000, errors);
        if (command.Lines is null || command.Lines.Count == 0)
            errors["lines"] = ["At least one adjustment line is required."];
        else if (command.Lines.Count > 500)
            errors["lines"] = ["A maximum of 500 adjustment lines is allowed."];
        else
        {
            var duplicate = command.Lines.GroupBy(x => x.ProductId).FirstOrDefault(x => x.Key == Guid.Empty || x.Count() > 1);
            if (duplicate is not null) errors["lines"] = ["Each valid product may appear only once."];
            var index = 0;
            foreach (var line in command.Lines)
            {
                Quantity(line.QuantityDelta, $"lines[{index}].quantityDelta", allowZero: false, allowNegative: true, errors);
                if (line.UnitCost.HasValue) Money(line.UnitCost.Value, $"lines[{index}].unitCost", errors);
                Optional(line.Notes, $"lines[{index}].notes", 1000, errors);
                index++;
            }
        }
        Idempotency(command.IdempotencyKey, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(CreateInventoryTransferCommand command) =>
        Throw(TransferErrors(command.SourceBranchId, command.DestinationBranchId,
            command.LocalTransferDate, command.Notes, command.Lines,
            command.IdempotencyKey, null));

    public static void ValidateAndThrow(UpdateInventoryTransferCommand command) =>
        Throw(TransferErrors(command.SourceBranchId, command.DestinationBranchId,
            command.LocalTransferDate, command.Notes, command.Lines,
            null, command.VersionNumber));

    public static void ValidateAndThrow(InventoryTransferLifecycleCommand command)
    {
        var errors = VersionErrors(command.VersionNumber);
        Optional(command.Reason, "reason", 1000, errors);
        Idempotency(command.IdempotencyKey, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(InventoryTransferListQuery query)
    {
        var errors = PageErrors(query.Page, query.PageSize);
        DateRange(query.From, query.To, "from", "to", 366, errors);
        OptionalCode(query.Status, "status", 30, errors);
        Optional(query.Search, "search", 160, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(BarcodeLabelQuery query)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (query.BranchId == Guid.Empty) errors["branchId"] = ["Branch is required."];
        if (query.ProductIds is null || query.ProductIds.Count == 0)
            errors["productIds"] = ["Select at least one product."];
        else if (query.ProductIds.Count > 200 || query.ProductIds.Any(x => x == Guid.Empty) || query.ProductIds.Distinct().Count() != query.ProductIds.Count)
            errors["productIds"] = ["Select 1 to 200 unique valid products."];
        if (query.CopiesPerProduct is < 1 or > 100)
            errors["copiesPerProduct"] = ["Copies per product must be between 1 and 100."];
        Throw(errors);
    }

    private static Dictionary<string, string[]> SupplierErrors(
        string code, string nameEnglish, string nameArabic, string? contactPerson,
        string? mobile, string? email, string? taxRegistrationNumber,
        string? addressEnglish, string? addressArabic, int paymentTermsDays,
        string? notes, long? version)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        Code(code, "code", errors);
        Required(nameEnglish, "nameEnglish", "English name", 200, errors);
        Required(nameArabic, "nameArabic", "Arabic name", 200, errors);
        Optional(contactPerson, "contactPerson", 160, errors);
        Optional(mobile, "mobile", 30, errors);
        Optional(email, "email", 254, errors);
        if (!string.IsNullOrWhiteSpace(email))
        {
            try { _ = new MailAddress(email.Trim()); }
            catch (FormatException) { errors["email"] = ["Enter a valid email address."]; }
        }
        Optional(taxRegistrationNumber, "taxRegistrationNumber", 80, errors);
        Optional(addressEnglish, "addressEnglish", 1000, errors);
        Optional(addressArabic, "addressArabic", 1000, errors);
        Optional(notes, "notes", 2000, errors);
        if (paymentTermsDays is < 0 or > 3650)
            errors["paymentTermsDays"] = ["Payment terms must be between 0 and 3650 days."];
        if (version.HasValue) AddVersion(version.Value, errors);
        return errors;
    }

    private static Dictionary<string, string[]> PurchaseOrderErrors(
        Guid branchId, Guid supplierId, DateOnly orderDate, DateOnly? deliveryDate,
        decimal discount, decimal tax, string? notes,
        IReadOnlyCollection<PurchaseOrderLineInput> lines, string? idempotencyKey, long? version)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (branchId == Guid.Empty) errors["branchId"] = ["Branch is required."];
        if (supplierId == Guid.Empty) errors["supplierId"] = ["Supplier is required."];
        if (orderDate == default) errors["localOrderDate"] = ["Order date is required."];
        if (deliveryDate.HasValue && deliveryDate.Value < orderDate)
            errors["expectedDeliveryDate"] = ["Expected delivery date cannot be before the order date."];
        Money(discount, "discountAmount", errors);
        Money(tax, "taxAmount", errors);
        Optional(notes, "notes", 2000, errors);
        ValidatePurchaseLines(lines, errors);
        Idempotency(idempotencyKey, errors);
        if (version.HasValue) AddVersion(version.Value, errors);
        return errors;
    }

    private static void ValidatePurchaseLines(IReadOnlyCollection<PurchaseOrderLineInput> lines, IDictionary<string, string[]> errors)
    {
        if (lines is null || lines.Count == 0) { errors["lines"] = ["At least one product line is required."]; return; }
        if (lines.Count > 500) { errors["lines"] = ["A maximum of 500 product lines is allowed."]; return; }
        if (lines.Any(x => x.ProductId == Guid.Empty) || lines.GroupBy(x => x.ProductId).Any(x => x.Count() > 1))
            errors["lines"] = ["Each valid product may appear only once."];
        var index = 0;
        foreach (var line in lines)
        {
            Quantity(line.OrderedQuantity, $"lines[{index}].orderedQuantity", false, false, errors);
            Money(line.UnitCost, $"lines[{index}].unitCost", errors);
            Money(line.DiscountAmount, $"lines[{index}].discountAmount", errors);
            Money(line.TaxAmount, $"lines[{index}].taxAmount", errors);
            Optional(line.Notes, $"lines[{index}].notes", 1000, errors);
            if (line.DiscountAmount > line.OrderedQuantity * line.UnitCost)
                errors[$"lines[{index}].discountAmount"] = ["Line discount cannot exceed gross line value."];
            index++;
        }
    }

    private static Dictionary<string, string[]> GoodsReceiptErrors(
        Guid purchaseOrderId, DateOnly receiptDate, string? supplierInvoiceNumber,
        DateOnly? supplierInvoiceDate, string? notes,
        IReadOnlyCollection<GoodsReceiptLineInput> lines, string? idempotencyKey, long? version)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (purchaseOrderId == Guid.Empty) errors["purchaseOrderId"] = ["Purchase order is required."];
        if (receiptDate == default) errors["localReceiptDate"] = ["Receipt date is required."];
        Optional(supplierInvoiceNumber, "supplierInvoiceNumber", 100, errors);
        Optional(notes, "notes", 2000, errors);
        if (supplierInvoiceDate.HasValue && supplierInvoiceDate.Value > receiptDate.AddDays(31))
            errors["supplierInvoiceDate"] = ["Supplier invoice date is outside the supported receipt window."];
        if (lines is null || lines.Count == 0) errors["lines"] = ["At least one receipt line is required."];
        else if (lines.Count > 500) errors["lines"] = ["A maximum of 500 receipt lines is allowed."];
        else
        {
            if (lines.Any(x => x.PurchaseOrderLineId == Guid.Empty) || lines.GroupBy(x => x.PurchaseOrderLineId).Any(x => x.Count() > 1))
                errors["lines"] = ["Each valid purchase-order line may appear only once."];
            var index = 0;
            foreach (var line in lines)
            {
                Quantity(line.AcceptedQuantity, $"lines[{index}].acceptedQuantity", true, false, errors);
                Quantity(line.RejectedQuantity, $"lines[{index}].rejectedQuantity", true, false, errors);
                if (line.AcceptedQuantity + line.RejectedQuantity <= 0)
                    errors[$"lines[{index}]"] = ["Accepted or rejected quantity is required."];
                Money(line.UnitCost, $"lines[{index}].unitCost", errors);
                Money(line.TaxAmount, $"lines[{index}].taxAmount", errors);
                Optional(line.RejectionReason, $"lines[{index}].rejectionReason", 1000, errors);
                Optional(line.Notes, $"lines[{index}].notes", 1000, errors);
                if (line.RejectedQuantity > 0 && string.IsNullOrWhiteSpace(line.RejectionReason))
                    errors[$"lines[{index}].rejectionReason"] = ["Rejection reason is required when quantity is rejected."];
                index++;
            }
        }
        Idempotency(idempotencyKey, errors);
        if (version.HasValue) AddVersion(version.Value, errors);
        return errors;
    }

    private static Dictionary<string, string[]> TransferErrors(
        Guid sourceBranchId, Guid destinationBranchId, DateOnly date, string? notes,
        IReadOnlyCollection<InventoryTransferLineInput> lines, string? idempotencyKey, long? version)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (sourceBranchId == Guid.Empty) errors["sourceBranchId"] = ["Source branch is required."];
        if (destinationBranchId == Guid.Empty) errors["destinationBranchId"] = ["Destination branch is required."];
        if (sourceBranchId != Guid.Empty && sourceBranchId == destinationBranchId)
            errors["destinationBranchId"] = ["Destination branch must differ from source branch."];
        if (date == default) errors["localTransferDate"] = ["Transfer date is required."];
        Optional(notes, "notes", 2000, errors);
        if (lines is null || lines.Count == 0) errors["lines"] = ["At least one transfer line is required."];
        else if (lines.Count > 500) errors["lines"] = ["A maximum of 500 transfer lines is allowed."];
        else
        {
            if (lines.Any(x => x.ProductId == Guid.Empty) || lines.GroupBy(x => x.ProductId).Any(x => x.Count() > 1))
                errors["lines"] = ["Each valid product may appear only once."];
            var index = 0;
            foreach (var line in lines)
            {
                Quantity(line.Quantity, $"lines[{index}].quantity", false, false, errors);
                Optional(line.Notes, $"lines[{index}].notes", 1000, errors);
                index++;
            }
        }
        Idempotency(idempotencyKey, errors);
        if (version.HasValue) AddVersion(version.Value, errors);
        return errors;
    }

    private static Dictionary<string, string[]> PageErrors(int page, int pageSize)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (page < 1) errors["page"] = ["Page must be at least 1."];
        if (pageSize is < 1 or > 200) errors["pageSize"] = ["Page size must be between 1 and 200."];
        return errors;
    }

    private static Dictionary<string, string[]> VersionErrors(long version)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        AddVersion(version, errors);
        return errors;
    }

    private static void AddVersion(long version, IDictionary<string, string[]> errors)
    {
        if (version < 1) errors["versionNumber"] = ["A valid record version is required."];
    }

    private static void DateRange(DateOnly from, DateOnly to, string fromKey, string toKey, int maximumDays, IDictionary<string, string[]> errors)
    {
        if (from == default) errors[fromKey] = ["Start date is required."];
        if (to == default) errors[toKey] = ["End date is required."];
        if (from != default && to != default)
        {
            if (to < from) errors[toKey] = ["End date cannot be before start date."];
            else if (to.DayNumber - from.DayNumber + 1 > maximumDays) errors[toKey] = [$"Date range cannot exceed {maximumDays} days."];
        }
    }

    private static void Code(string? value, string key, IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0) errors[key] = ["Code is required."];
        else if (normalized.Length > 50 || !CodePattern().IsMatch(normalized))
            errors[key] = ["Code must contain 1 to 50 letters, numbers, hyphens or underscores."];
    }

    private static void OptionalCode(string? value, string key, int max, IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var normalized = value.Trim();
        if (normalized.Length > max || !CodePattern().IsMatch(normalized))
            errors[key] = [$"Value must contain at most {max} letters, numbers, hyphens or underscores."];
    }

    private static void Required(string? value, string key, string label, int max, IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0) errors[key] = [$"{label} is required."];
        else if (normalized.Length > max) errors[key] = [$"{label} cannot exceed {max} characters."];
    }

    private static void Optional(string? value, string key, int max, IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > max)
            errors[key] = [$"Value cannot exceed {max} characters."];
    }

    private static void Money(decimal value, string key, IDictionary<string, string[]> errors)
    {
        if (value < 0 || value > MaximumAmount) errors[key] = ["Enter a supported non-negative amount."];
        else if (decimal.Round(value, 4) != value) errors[key] = ["A maximum of 4 decimal places is allowed."];
    }

    private static void Quantity(decimal value, string key, bool allowZero, bool allowNegative, IDictionary<string, string[]> errors)
    {
        var invalidSign = allowNegative ? (!allowZero && value == 0) : (allowZero ? value < 0 : value <= 0);
        if (invalidSign || Math.Abs(value) > MaximumAmount) errors[key] = [allowNegative ? "Enter a supported non-zero quantity." : "Enter a supported positive quantity."];
        else if (decimal.Round(value, 4) != value) errors[key] = ["A maximum of 4 decimal places is allowed."];
    }

    private static void Idempotency(string? value, IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > 160)
            errors["idempotencyKey"] = ["Idempotency key cannot exceed 160 characters."];
    }

    private static string? NormalizeCode(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static void Throw(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new InventoryPurchaseValidationException(errors);
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();
}
