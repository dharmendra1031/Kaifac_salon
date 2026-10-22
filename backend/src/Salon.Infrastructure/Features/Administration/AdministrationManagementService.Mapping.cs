using Salon.Application.Features.Administration;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    private static string NormalizeRequired(string value) => value.Trim();
    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();
    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? NormalizeEmail(string? value) => NormalizeOptional(value)?.ToLowerInvariant();

    private static AdministrationBranchResult MapBranch(Branch item) => new(
        item.Id,
        item.Code,
        item.Name,
        item.PosNo,
        item.CoverImageUrl,
        item.GalleryImageUrlsJson,
        item.Phone,
        item.Email,
        item.AddressLine1,
        item.AddressLine2,
        item.Locality,
        item.AdministrativeArea,
        item.PostalCode,
        item.CountryCode,
        item.TimeZoneId,
        item.IsActive,
        item.VersionNumber,
        item.MonthlySalesTarget);

    private static AdministrationRoleResult MapRole(Role item) => new(
        item.Id,
        item.Code,
        item.Name,
        item.Description,
        item.Permissions.Select(value => value.PermissionId).Order().ToArray(),
        string.Equals(item.Code, "OWNER", StringComparison.OrdinalIgnoreCase),
        item.IsActive,
        item.VersionNumber);

    private static AdministrationUserResult MapUser(AppUser item, long currentUserId) => new(
        item.Id,
        item.FullName,
        item.AvatarUrl,
        item.EmailNormalized,
        item.PhoneNormalized,
        item.UserType,
        item.EmployeeId,
        item.Id == currentUserId,
        item.IsActive,
        item.VersionNumber,
        item.BranchAccess.OrderByDescending(value => value.IsDefault).ThenBy(value => value.Branch.Name)
            .Select(value => new AdministrationUserBranchResult(
                value.BranchId,
                value.Branch.Code,
                value.Branch.Name,
                value.IsDefault,
                value.IsActive)).ToArray(),
        item.RoleAssignments.OrderBy(value => value.Role.Name).Select(value => new AdministrationUserRoleResult(
            value.Id,
            value.RoleId,
            value.Role.Code,
            value.Role.Name,
            value.ScopeType,
            value.ScopeId,
            value.BranchId,
            value.Branch?.Name,
            value.IsActive)).ToArray());

    private static AdministrationSalonSettingsResult MapSalonSettings(
        SalonSettings item,
        string? logoUrl) => new(
        logoUrl,
        item.CountryCode,
        item.CurrencyCode,
        item.CurrencySymbol,
        item.CurrencyDecimalDigits,
        item.TimeZoneId,
        item.DefaultLanguageCode,
        item.DateFormat,
        item.TimeFormat,
        item.WeekStartDay,
        item.FiscalYearStartMonth,
        item.FiscalYearStartDay,
        item.InvoiceRoundingMode,
        item.InvoiceRoundingDecimalDigits,
        item.IsTaxEnabled,
        item.PricesIncludeTax,
        item.VersionNumber);
}
