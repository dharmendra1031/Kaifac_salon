using Salon.Application.Features.Administration;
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

        var countryCode = await _dbContext.SalonSettings.AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .Select(item => item.CountryCode)
            .SingleOrDefaultAsync(cancellationToken);

        if (string.Equals(countryCode, "KW", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(phone))
        {
            var normalizedPhone = phone.Trim();
            if (normalizedPhone.Length != 8 || !normalizedPhone.All(char.IsDigit))
            {
                errors["phone"] = ["Kuwait branch phone must contain exactly 8 digits."];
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
