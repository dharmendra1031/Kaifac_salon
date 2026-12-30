using Salon.Application.Features.Pos;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Features.Configuration;

namespace Salon.Infrastructure.Features.Pos;

public sealed class PosBranchRuntimeResolver(SalonDbContext dbContext)
{
    private static readonly HashSet<string> SupportedCountries =
        new(StringComparer.Ordinal) { "IN", "KW" };
    private static readonly HashSet<string> SupportedRoundingModes =
        new(StringComparer.Ordinal) { "HALF_UP", "HALF_EVEN", "DOWN", "UP" };

    private readonly SalonDbContext _dbContext = dbContext;

    public async Task<PosBranchRuntime> ResolveAsync(
        long salonId,
        long branchId,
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
                item.PosNo,
                BranchCountryCode = item.CountryCode,
                BranchTimeZoneId = item.TimeZoneId,
                OverrideCurrencyCode = item.Settings.CurrencyCode,
                OverrideCurrencyDigits = item.Settings.CurrencyDecimalDigits,
                OverrideTimeZoneId = item.Settings.TimeZoneId,
                OverrideRoundingMode = item.Settings.InvoiceRoundingMode,
                OverrideRoundingDigits = item.Settings.InvoiceRoundingDecimalDigits,
                OverrideTaxEnabled = item.Settings.IsTaxEnabled,
                OverridePricesIncludeTax = item.Settings.PricesIncludeTax,
                SalonCountryCode = item.Salon.Settings.CountryCode,
                SalonCurrencyCode = item.Salon.Settings.CurrencyCode,
                SalonCurrencyDigits = item.Salon.Settings.CurrencyDecimalDigits,
                SalonTimeZoneId = item.Salon.Settings.TimeZoneId,
                SalonRoundingMode = item.Salon.Settings.InvoiceRoundingMode,
                SalonRoundingDigits = item.Salon.Settings.InvoiceRoundingDecimalDigits,
                SalonTaxEnabled = item.Salon.Settings.IsTaxEnabled,
                SalonPricesIncludeTax = item.Salon.Settings.PricesIncludeTax
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PosNotFoundException("POS branch was not found.");

        var countryCode = RequiredNormalized(
            FirstNotBlank(branch.BranchCountryCode, branch.SalonCountryCode),
            "country");
        if (!SupportedCountries.Contains(countryCode))
        {
            throw new PosConflictException(
                $"Branch country '{countryCode}' is not supported by POS.");
        }

        var currencyCode = RequiredNormalized(
            FirstNotBlank(branch.OverrideCurrencyCode, branch.SalonCurrencyCode),
            "currency");
        if (currencyCode.Length != 3)
        {
            throw new PosConflictException("Branch currency must be a three-letter ISO code.");
        }

        var currencyDigits = branch.OverrideCurrencyDigits ?? branch.SalonCurrencyDigits;
        if (currencyDigits is < 0 or > 4)
        {
            throw new PosConflictException(
                "Branch currency decimal digits must be between 0 and 4.");
        }

        var timeZoneId = FirstNotBlank(
            branch.OverrideTimeZoneId,
            branch.BranchTimeZoneId,
            branch.SalonTimeZoneId)
            ?? throw new PosConflictException("Branch timezone is not configured.");
        var timeZone = ResolveTimeZone(timeZoneId);

        var roundingMode = RequiredNormalized(
            FirstNotBlank(branch.OverrideRoundingMode, branch.SalonRoundingMode),
            "invoice rounding mode");
        if (!SupportedRoundingModes.Contains(roundingMode))
        {
            throw new PosConflictException(
                $"Invoice rounding mode '{roundingMode}' is not supported.");
        }

        var roundingDigits = branch.OverrideRoundingDigits ?? branch.SalonRoundingDigits;
        if (roundingDigits is < 0 or > 4)
        {
            throw new PosConflictException(
                "Invoice rounding decimal digits must be between 0 and 4.");
        }

        var utcNow = DateTime.UtcNow;
        var taxEnabled = branch.OverrideTaxEnabled ?? branch.SalonTaxEnabled;
        var pricesIncludeTax = branch.OverridePricesIncludeTax ?? branch.SalonPricesIncludeTax;
        if (pricesIncludeTax && !taxEnabled)
        {
            throw new PosConflictException(
                "Branch prices cannot include tax while tax calculation is disabled.");
        }

        var features = await BranchFeaturePolicyReader.ReadAsync(
            _dbContext, salonId, branchId, cancellationToken);

        return new PosBranchRuntime(
            branch.Id,
            branch.Code,
            branch.Name,
            branch.PosNo,
            countryCode,
            currencyCode,
            currencyDigits,
            timeZoneId,
            timeZone,
            roundingMode,
            roundingDigits,
            taxEnabled,
            pricesIncludeTax,
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, timeZone)),
            features);
    }

    internal static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            var convertedId = OperatingSystem.IsWindows()
                ? TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId)
                    ? windowsId
                    : null
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId)
                    ? ianaId
                    : null;
            if (convertedId is not null)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(convertedId);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            throw new PosConflictException(
                $"Branch timezone '{timeZoneId}' is not available on this server.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new PosConflictException(
                $"Branch timezone '{timeZoneId}' is invalid.");
        }
    }

    private static string RequiredNormalized(string? value, string settingName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new PosConflictException(
                $"Branch {settingName} is not configured.");
        }

        return value.Trim().ToUpperInvariant();
    }

    private static string? FirstNotBlank(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
}

public sealed record PosBranchRuntime(
    long BranchId,
    string BranchCode,
    string BranchName,
    int PosNo,
    string CountryCode,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    TimeZoneInfo TimeZone,
    string InvoiceRoundingMode,
    int InvoiceRoundingDecimalDigits,
    bool IsTaxEnabled,
    bool PricesIncludeTax,
    DateOnly TodayLocalDate,
    BranchFeaturePolicy Features);
