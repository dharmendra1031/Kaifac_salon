using Salon.Domain.Entities;

namespace Salon.Application.Features.Pos;

public static class PosValidators
{
    private const decimal MaximumValue = 999_999_999_999_999m;

    public static void ValidateAndThrow(PosCatalogQuery query)
    {
        var errors = NewErrors();
        RequiredId(query.BranchId, "branchId", errors);
        OptionalText(query.Search, "search", 160, errors);
        if (query.Limit is < 1 or > 200) errors["limit"] = ["Limit must be between 1 and 200."];
        Throw(errors);
    }

    public static void ValidateAndThrow(QuotePosSaleCommand command)
    {
        var errors = NewErrors();
        ValidateSale(command.Sale, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(ReservePosInvoiceNumberCommand command)
    {
        var errors = NewErrors();
        RequiredId(command.BranchId, "branchId", errors);
        RequiredText(command.IdempotencyKey, "idempotencyKey", 100, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(CompletePosSaleCommand command)
    {
        var errors = NewErrors();
        ValidateSale(command.Sale, errors);
        RequiredText(command.IdempotencyKey, "idempotencyKey", 100, errors);

        if (command.Payments is null)
        {
            errors["payments"] = ["Payments collection is required."];
        }
        else if (command.Payments.Count > 10)
        {
            errors["payments"] = ["A maximum of 10 split payments is allowed."];
        }
        else
        {
            var index = 0;
            foreach (var payment in command.Payments)
            {
                RequiredId(payment.SalonPaymentMethodId, $"payments[{index}].salonPaymentMethodId", errors);
                PositiveMoney(payment.Amount, $"payments[{index}].amount", errors);
                NullableMoney(payment.CashTenderedAmount, $"payments[{index}].cashTenderedAmount", errors);
                OptionalText(payment.ExternalReference, $"payments[{index}].externalReference", 200, errors);
                OptionalText(payment.MaskedDisplayData, $"payments[{index}].maskedDisplayData", 200, errors);
                index++;
            }
        }

        Throw(errors);
    }

    public static void ValidateAndThrow(PosInvoiceListQuery query)
    {
        var errors = NewErrors();
        if (query.From == default) errors["from"] = ["Start date is required."];
        if (query.To == default) errors["to"] = ["End date is required."];
        if (query.From != default && query.To != default)
        {
            if (query.To < query.From) errors["to"] = ["End date cannot be before start date."];
            else if (query.To.DayNumber - query.From.DayNumber > 366) errors["to"] = ["Date range cannot exceed 367 days."];
        }
        OptionalText(query.Search, "search", 160, errors);
        if (query.Page < 1) errors["page"] = ["Page must be at least 1."];
        if (query.PageSize is < 1 or > 200) errors["pageSize"] = ["Page size must be between 1 and 200."];
        Throw(errors);
    }

    public static void ValidateAndThrow(CreatePosReturnCommand command)
    {
        var errors = NewErrors();
        RequiredId(command.InvoiceId, "invoiceId", errors);
        RequiredText(command.Reason, "reason", 1000, errors);
        RequiredText(command.IdempotencyKey, "idempotencyKey", 100, errors);

        if (command.Lines is null || command.Lines.Count == 0)
        {
            errors["lines"] = ["At least one return line is required."];
        }
        else if (command.Lines.Count > 200 ||
                 command.Lines.Any(line => line.InvoiceLineId == 0) ||
                 command.Lines.GroupBy(line => line.InvoiceLineId).Any(group => group.Count() > 1))
        {
            errors["lines"] = ["Return lines must contain 1 to 200 unique valid invoice lines."];
        }
        else
        {
            var index = 0;
            foreach (var line in command.Lines)
            {
                PositiveMoney(line.Quantity, $"lines[{index}].quantity", errors);
                Money(line.RestockQuantity, $"lines[{index}].restockQuantity", errors);
                if (line.RestockQuantity > line.Quantity)
                    errors[$"lines[{index}].restockQuantity"] = ["Restock quantity cannot exceed returned quantity."];
                var disposition = Normalize(line.Disposition);
                if (disposition is not SalesReturnDispositions.Restock and
                    not SalesReturnDispositions.Damaged and
                    not SalesReturnDispositions.NoStockEffect)
                    errors[$"lines[{index}].disposition"] = ["Select a supported return disposition."];
                OptionalText(line.Reason, $"lines[{index}].reason", 1000, errors);
                index++;
            }
        }

        ValidateRefunds(command.Refunds, errors);
        Throw(errors);
    }

    public static void ValidateAndThrow(VoidPosInvoiceCommand command)
    {
        var errors = NewErrors();
        RequiredId(command.InvoiceId, "invoiceId", errors);
        if (command.VersionNumber < 1) errors["versionNumber"] = ["A valid invoice version is required."];
        RequiredText(command.Reason, "reason", 1000, errors);
        RequiredText(command.IdempotencyKey, "idempotencyKey", 100, errors);
        ValidateRefunds(command.Refunds, errors);
        Throw(errors);
    }

    private static void ValidateSale(PosSaleInput sale, IDictionary<string, string[]> errors)
    {
        if (sale is null)
        {
            errors["sale"] = ["Sale details are required."];
            return;
        }

        RequiredId(sale.BranchId, "branchId", errors);
        if (sale.CustomerId is null && string.IsNullOrWhiteSpace(sale.GuestName))
            errors["guestName"] = ["Select a customer or enter a guest name."];
        RequiredTextIfPresent(sale.GuestName, "guestName", 200, errors);
        OptionalText(sale.GuestMobile, "guestMobile", 30, errors);
        OptionalText(sale.Notes, "notes", 2000, errors);

        if (sale.Lines is null || sale.Lines.Count == 0)
        {
            errors["lines"] = ["At least one sale line is required."];
        }
        else if (sale.Lines.Count > 200)
        {
            errors["lines"] = ["A maximum of 200 sale lines is allowed."];
        }
        else
        {
            var index = 0;
            foreach (var line in sale.Lines)
            {
                var type = Normalize(line.Type);
                if (type is not InvoiceLineTypes.Service and not InvoiceLineTypes.Product and
                    not InvoiceLineTypes.Membership and not InvoiceLineTypes.Package)
                    errors[$"lines[{index}].type"] = ["Select a supported line type."];
                RequiredId(line.ItemId, $"lines[{index}].itemId", errors);
                PositiveMoney(line.Quantity, $"lines[{index}].quantity", errors);
                if (type is InvoiceLineTypes.Membership or InvoiceLineTypes.Package && line.Quantity != 1)
                    errors[$"lines[{index}].quantity"] = ["Membership and package quantity must be exactly 1."];
                NullableMoney(line.ChargedUnitPrice, $"lines[{index}].chargedUnitPrice", errors);
                if (line.ChargedUnitPrice.HasValue && string.IsNullOrWhiteSpace(line.PriceOverrideReason))
                    errors[$"lines[{index}].priceOverrideReason"] = ["Price override reason is required."];
                OptionalText(line.PriceOverrideReason, $"lines[{index}].priceOverrideReason", 1000, errors);
                OptionalText(line.Notes, $"lines[{index}].notes", 1000, errors);
                ValidateEmployees(line.Employees, type, index, errors);
                index++;
            }
        }

        if (sale.Discounts is { Count: > 0 })
        {
            if (sale.Discounts.Count > 200) errors["discounts"] = ["A maximum of 200 discounts is allowed."];
            var index = 0;
            foreach (var discount in sale.Discounts)
            {
                if (discount.LineIndex is < 0 || discount.LineIndex >= (sale.Lines?.Count ?? 0))
                    errors[$"discounts[{index}].lineIndex"] = ["Discount line index is invalid."];
                var method = Normalize(discount.CalculationMethod);
                if (method is not InvoiceAdjustmentCalculationMethods.Amount and not InvoiceAdjustmentCalculationMethods.Percentage)
                    errors[$"discounts[{index}].calculationMethod"] = ["Select AMOUNT or PERCENTAGE."];
                PositiveMoney(discount.Value, $"discounts[{index}].value", errors);
                if (method == InvoiceAdjustmentCalculationMethods.Percentage && discount.Value > 100)
                    errors[$"discounts[{index}].value"] = ["Percentage cannot exceed 100."];
                RequiredText(discount.Reason, $"discounts[{index}].reason", 1000, errors);
                index++;
            }
        }
    }

    private static void ValidateEmployees(
        IReadOnlyCollection<PosEmployeeInput>? employees,
        string? lineType,
        int lineIndex,
        IDictionary<string, string[]> errors)
    {
        if (employees is null || employees.Count == 0) return;
        var key = $"lines[{lineIndex}].employees";
        if (lineType != InvoiceLineTypes.Service)
        {
            errors[key] = ["Only service lines can have employees."];
            return;
        }
        if (employees.Any(item => item.EmployeeId == 0) ||
            employees.GroupBy(item => item.EmployeeId).Any(group => group.Count() > 1))
            errors[key] = ["Service employees must be unique and valid."];

        // Staff list bheji gayi hai to exactly ek primary employee hona zaroori hai.
        if (employees.Count(item => item.IsPrimary) != 1)
            errors[key] = ["Exactly one primary employee is required per service line."];

        if (employees.Any(item => item.ContributionPercentage is <= 0 or > 100))
            errors[key] = ["Employee contribution percentages must be greater than 0 and at most 100."];
        var percentages = employees.Where(item => item.ContributionPercentage.HasValue).ToArray();
        if (percentages.Length > 0 &&
            (percentages.Length != employees.Count || percentages.Sum(item => item.ContributionPercentage!.Value) != 100m))
            errors[key] = ["When percentages are used, every employee is required and the total must equal 100."];
    }

    private static void ValidateRefunds(
        IReadOnlyCollection<PosRefundInput> refunds,
        IDictionary<string, string[]> errors)
    {
        if (refunds is null || refunds.Count == 0)
        {
            errors["refunds"] = ["At least one refund is required."];
            return;
        }
        if (refunds.Count > 10)
        {
            errors["refunds"] = ["A maximum of 10 split refunds is allowed."];
            return;
        }
        var index = 0;
        foreach (var refund in refunds)
        {
            RequiredId(refund.ParentPaymentId, $"refunds[{index}].parentPaymentId", errors);
            RequiredId(refund.SalonPaymentMethodId, $"refunds[{index}].salonPaymentMethodId", errors);
            PositiveMoney(refund.Amount, $"refunds[{index}].amount", errors);
            OptionalText(refund.ExternalReference, $"refunds[{index}].externalReference", 200, errors);
            OptionalText(refund.MaskedDisplayData, $"refunds[{index}].maskedDisplayData", 200, errors);
            index++;
        }
    }

    private static Dictionary<string, string[]> NewErrors() =>
        new(StringComparer.OrdinalIgnoreCase);

    private static void RequiredId(long value, string key, IDictionary<string, string[]> errors)
    {
        if (value == 0) errors[key] = ["A valid identifier is required."];
    }

    private static void PositiveMoney(decimal value, string key, IDictionary<string, string[]> errors)
    {
        if (value <= 0 || value > MaximumValue || decimal.Round(value, 4) != value)
            errors[key] = ["Enter a supported positive value with at most 4 decimal places."];
    }

    private static void Money(decimal value, string key, IDictionary<string, string[]> errors)
    {
        if (value < 0 || value > MaximumValue || decimal.Round(value, 4) != value)
            errors[key] = ["Enter a supported non-negative value with at most 4 decimal places."];
    }

    private static void NullableMoney(decimal? value, string key, IDictionary<string, string[]> errors)
    {
        if (value.HasValue) Money(value.Value, key, errors);
    }

    private static void RequiredText(string? value, string key, int max, IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value)) errors[key] = ["A value is required."];
        else if (value.Trim().Length > max) errors[key] = [$"Value cannot exceed {max} characters."];
    }

    private static void RequiredTextIfPresent(string? value, string key, int max, IDictionary<string, string[]> errors)
    {
        if (value is not null) RequiredText(value, key, max, errors);
    }

    private static void OptionalText(string? value, string key, int max, IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > max)
            errors[key] = [$"Value cannot exceed {max} characters."];
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static void Throw(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new PosValidationException(errors);
    }
}
