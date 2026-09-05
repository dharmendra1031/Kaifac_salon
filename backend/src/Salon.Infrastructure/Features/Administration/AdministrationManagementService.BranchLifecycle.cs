using Salon.Application.Features.Administration;
using Salon.Application.Features.Customers;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    private async Task SaveBranchChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            throw new AdministrationConflictException(
                "The branch could not be saved. Check that the branch code and related data are unique and valid.",
                exception);
        }
    }

    private async Task ValidateBranchIdentityAsync(
        long salonId,
        long? excludedBranchId,
        string code,
        string name,
        string? phone,
        CancellationToken cancellationToken)
    {
        var normalizedCode = NormalizeCode(code);
        var normalizedName = NormalizeRequired(name);
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (await _dbContext.Branches.AsNoTracking().AnyAsync(
                item => item.SalonId == salonId &&
                        item.DeletedAtUtc == null &&
                        item.Code == normalizedCode &&
                        (!excludedBranchId.HasValue || item.Id != excludedBranchId.Value),
                cancellationToken))
        {
            errors["code"] = ["Branch code already exists."];
        }

        if (await _dbContext.Branches.AsNoTracking().AnyAsync(
                item => item.SalonId == salonId &&
                        item.DeletedAtUtc == null &&
                        item.Name == normalizedName &&
                        (!excludedBranchId.HasValue || item.Id != excludedBranchId.Value),
                cancellationToken))
        {
            errors["name"] = ["Branch name already exists."];
        }

        var phoneRules = await (
            from settings in _dbContext.SalonSettings.AsNoTracking()
            join country in _dbContext.CountryProfiles.AsNoTracking()
                on settings.CountryCode equals country.CountryCode
            where settings.SalonId == salonId && country.IsActive
            select new
            {
                country.PhoneCountryCode,
                country.PhoneMinLength,
                country.PhoneMaxLength
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(phone) && phoneRules is not null)
        {
            var maximum = phoneRules.PhoneMaxLength ?? 30;
            var minimum = phoneRules.PhoneMinLength ?? 1;
            var normalizedPhone = CustomerPhoneText.NormalizeSearchDigits(
                phone,
                phoneRules.PhoneCountryCode,
                maximum);
            if (normalizedPhone.Length < minimum || normalizedPhone.Length > maximum)
            {
                errors["phone"] = [$"Branch phone must contain {minimum}-{maximum} local digits."];
            }
        }

        if (errors.Count > 0)
        {
            throw new AdministrationValidationException(errors);
        }
    }

    private static void ValidateBranchTimeZone(string timeZoneId)
    {
        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new AdministrationValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["timeZoneId"] = ["Select a valid timezone identifier."]
                });
        }
        catch (InvalidTimeZoneException)
        {
            throw new AdministrationValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["timeZoneId"] = ["Select a valid timezone identifier."]
                });
        }
    }
}
