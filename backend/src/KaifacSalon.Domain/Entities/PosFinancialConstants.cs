namespace KaifacSalon.Domain.Entities;

public static class InvoiceSources
{
    public const string Pos = "POS";
    public const string Appointment = "APPOINTMENT";
}

public static class InvoiceStatuses
{
    public const string Draft = "DRAFT";
    public const string Posted = "POSTED";
    public const string Voided = "VOIDED";
}

public static class InvoiceSettlementStatuses
{
    public const string Unpaid = "UNPAID";
    public const string Paid = "PAID";
    public const string PartiallyRefunded = "PARTIALLY_REFUNDED";
    public const string Refunded = "REFUNDED";
}

public static class InvoiceLineTypes
{
    public const string Service = "SERVICE";
    public const string Product = "PRODUCT";
    public const string Membership = "MEMBERSHIP";
    public const string Package = "PACKAGE";
}

public static class InvoiceAdjustmentScopes
{
    public const string Invoice = "INVOICE";
    public const string Line = "LINE";
}

public static class InvoiceAdjustmentTypes
{
    public const string ManualDiscount = "MANUAL_DISCOUNT";
    public const string MembershipDiscount = "MEMBERSHIP_DISCOUNT";
    public const string LoyaltyRedemption = "LOYALTY_REDEMPTION";
    public const string PackageCredit = "PACKAGE_CREDIT";
}

public static class InvoiceAdjustmentCalculationMethods
{
    public const string Amount = "AMOUNT";
    public const string Percentage = "PERCENTAGE";
}

public static class InvoicePaymentDirections
{
    public const string Payment = "PAYMENT";
    public const string Refund = "REFUND";
}

public static class InvoicePaymentStatuses
{
    public const string Pending = "PENDING";
    public const string Succeeded = "SUCCEEDED";
    public const string Failed = "FAILED";
    public const string Cancelled = "CANCELLED";

    public static bool IsTerminal(string? status) =>
        status is Succeeded or Failed or Cancelled;
}

public static class InvoiceStatusEventTypes
{
    public const string Commercial = "COMMERCIAL";
    public const string Settlement = "SETTLEMENT";
}

public static class SalesReturnStatuses
{
    public const string Draft = "DRAFT";
    public const string Posted = "POSTED";
    public const string Voided = "VOIDED";
}

public static class SalesReturnDispositions
{
    public const string Restock = "RESTOCK";
    public const string Damaged = "DAMAGED";
    public const string NoStockEffect = "NO_STOCK_EFFECT";
}

public static class CustomerPackageStatuses
{
    public const string Active = "ACTIVE";
    public const string Consumed = "CONSUMED";
    public const string Expired = "EXPIRED";
    public const string Cancelled = "CANCELLED";
}

public static class CustomerPackageUsageTypes
{
    public const string Opening = "OPENING";
    public const string Consume = "CONSUME";
    public const string Reversal = "REVERSAL";
    public const string Expire = "EXPIRE";
    public const string Cancel = "CANCEL";
}

public static class PosPaymentMethodCodes
{
    public const string Cash = "CASH";
    public const string Card = "CARD";
    public const string Upi = "UPI";
    public const string Wamd = "WAMD";

    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedByCountry =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            ["IN"] = new HashSet<string>(StringComparer.Ordinal) { Cash, Card, Upi },
            ["KW"] = new HashSet<string>(StringComparer.Ordinal) { Cash, Card, Wamd }
        };

    public static bool IsAllowedForCountry(string? countryCode, string? paymentMethodCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || string.IsNullOrWhiteSpace(paymentMethodCode))
            return false;

        return AllowedByCountry.TryGetValue(countryCode.Trim().ToUpperInvariant(), out var allowed) &&
               allowed.Contains(paymentMethodCode.Trim().ToUpperInvariant());
    }
}
