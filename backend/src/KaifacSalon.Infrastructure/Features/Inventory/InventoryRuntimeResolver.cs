using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed class InventoryRuntimeResolver(KaifacSalonDbContext dbContext)
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;

    public async Task<InventoryBranchRuntime> ResolveBranchAsync(
        Guid salonId,
        Guid branchId,
        CancellationToken cancellationToken)
    {
        var branch = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.Id == branchId &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Salon.IsActive &&
                item.Salon.DeletedAtUtc == null)
            .Select(item => new
            {
                item.Id,
                item.Code,
                item.Name,
                BranchTimeZone = item.TimeZoneId,
                OverrideTimeZone = item.Settings.TimeZoneId,
                BranchCurrency = item.Settings.CurrencyCode,
                BranchCurrencyDigits = item.Settings.CurrencyDecimalDigits,
                SalonCurrency = item.Salon.Settings.CurrencyCode,
                SalonCurrencyDigits = item.Salon.Settings.CurrencyDecimalDigits,
                SalonTimeZone = item.Salon.Settings.TimeZoneId
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InventoryPurchaseNotFoundException("Branch was not found.");

        var timeZoneId = FirstNotBlank(branch.OverrideTimeZone, branch.BranchTimeZone, branch.SalonTimeZone)
            ?? throw new InventoryPurchaseConflictException("Branch timezone is not configured.");
        var currencyCode = FirstNotBlank(branch.BranchCurrency, branch.SalonCurrency)
            ?? throw new InventoryPurchaseConflictException("Branch currency is not configured.");
        var currencyDigits = branch.BranchCurrencyDigits ?? branch.SalonCurrencyDigits;
        if (currencyDigits is < 0 or > 4)
        {
            throw new InventoryPurchaseConflictException(
                "Branch currency decimal digits must be between 0 and 4.");
        }

        var timeZone = ResolveTimeZone(timeZoneId);
        return new InventoryBranchRuntime(
            branch.Id,
            branch.Code,
            branch.Name,
            currencyCode.Trim().ToUpperInvariant(),
            currencyDigits,
            timeZoneId,
            timeZone,
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone)));
    }

    public static void EnsureMoneyPrecision(decimal value, InventoryBranchRuntime runtime, string fieldName)
    {
        if (decimal.Round(value, runtime.CurrencyDecimalDigits, MidpointRounding.AwayFromZero) != value)
        {
            throw Validation(fieldName,
                $"Amount supports a maximum of {runtime.CurrencyDecimalDigits} decimal places.");
        }
    }

    public static decimal RoundMoney(decimal value, InventoryBranchRuntime runtime) =>
        decimal.Round(value, runtime.CurrencyDecimalDigits, MidpointRounding.AwayFromZero);

    public static void EnsureBusinessDate(DateOnly date, InventoryBranchRuntime runtime, string fieldName)
    {
        if (date > runtime.TodayLocalDate.AddDays(31) || date < runtime.TodayLocalDate.AddYears(-10))
        {
            throw Validation(fieldName, "Business date is outside the supported operational range.");
        }
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            var convertedId = OperatingSystem.IsWindows()
                ? TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId) ? windowsId : null
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId) ? ianaId : null;
            if (convertedId is not null)
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(convertedId); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            throw new InventoryPurchaseConflictException(
                $"Branch timezone '{timeZoneId}' is not available on this server.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new InventoryPurchaseConflictException(
                $"Branch timezone '{timeZoneId}' is invalid.");
        }
    }

    private static string? FirstNotBlank(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

    private static InventoryPurchaseValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });
}

public sealed record InventoryBranchRuntime(
    Guid BranchId,
    string BranchCode,
    string BranchName,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    TimeZoneInfo TimeZone,
    DateOnly TodayLocalDate);
