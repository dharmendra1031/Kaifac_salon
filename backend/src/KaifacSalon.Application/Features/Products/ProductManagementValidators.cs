using System.Text.RegularExpressions;

namespace KaifacSalon.Application.Features.Products;

public static partial class ProductManagementValidators
{
    public static void ValidateAndThrow(CreateProductCommand command) =>
        ThrowIfInvalid(ValidateProduct(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.DescriptionEnglish,
            command.DescriptionArabic,
            command.Brand,
            command.UnitOfMeasure,
            command.CostPrice,
            command.RetailPrice,
            command.DisplayOrder,
            versionNumber: null));

    public static void ValidateAndThrow(UpdateProductCommand command) =>
        ThrowIfInvalid(ValidateProduct(
            command.Code,
            command.NameEnglish,
            command.NameArabic,
            command.DescriptionEnglish,
            command.DescriptionArabic,
            command.Brand,
            command.UnitOfMeasure,
            command.CostPrice,
            command.RetailPrice,
            command.DisplayOrder,
            command.VersionNumber));

    public static void ValidateAndThrow(ChangeProductStatusCommand command) =>
        ValidateVersionAndThrow(command.VersionNumber);

    public static void ValidateAndThrow(CreateProductBarcodeCommand command) =>
        ThrowIfInvalid(ValidateBarcode(command.ProductId, command.Barcode, command.BarcodeType, versionNumber: null));

    public static void ValidateAndThrow(UpdateProductBarcodeCommand command) =>
        ThrowIfInvalid(ValidateBarcode(command.ProductId, command.Barcode, command.BarcodeType, command.VersionNumber));

    public static void ValidateAndThrow(ChangeProductBarcodeStatusCommand command) =>
        ValidateVersionAndThrow(command.VersionNumber);

    public static void ValidateAndThrow(SaveBranchProductSettingCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (command.ProductId == Guid.Empty) errors[nameof(command.ProductId)] = ["Product is required."];
        if (command.BranchId == Guid.Empty) errors[nameof(command.BranchId)] = ["Branch is required."];
        ValidateMoney(command.OverridePrice, nameof(command.OverridePrice), "Override price", errors, optional: true);
        ValidateQuantity(command.ReorderLevel, nameof(command.ReorderLevel), "Reorder level", errors);
        if (command.VersionNumber is long version) ValidateVersion(version, errors);
        ThrowIfInvalid(errors);
    }

    private static Dictionary<string, string[]> ValidateProduct(
        string code,
        string nameEnglish,
        string nameArabic,
        string? descriptionEnglish,
        string? descriptionArabic,
        string? brand,
        string unitOfMeasure,
        decimal costPrice,
        decimal retailPrice,
        int displayOrder,
        long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateCode(code, errors);
        ValidateRequired(nameEnglish, nameof(nameEnglish), "English name", 160, errors);
        ValidateRequired(nameArabic, nameof(nameArabic), "Arabic name", 160, errors);
        ValidateOptional(descriptionEnglish, nameof(descriptionEnglish), "English description", 1000, errors);
        ValidateOptional(descriptionArabic, nameof(descriptionArabic), "Arabic description", 1000, errors);
        ValidateOptional(brand, nameof(brand), "Brand", 120, errors);
        ValidateRequired(unitOfMeasure, nameof(unitOfMeasure), "Unit of measure", 30, errors);
        ValidateMoney(costPrice, nameof(costPrice), "Cost price", errors, optional: false);
        ValidateMoney(retailPrice, nameof(retailPrice), "Retail price", errors, optional: false);
        if (displayOrder is < 0 or > 9999) errors[nameof(displayOrder)] = ["Display order must be between 0 and 9999."];
        if (versionNumber is long version) ValidateVersion(version, errors);
        return errors;
    }

    private static Dictionary<string, string[]> ValidateBarcode(Guid productId, string barcode, string barcodeType, long? versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (productId == Guid.Empty) errors[nameof(productId)] = ["Product is required."];
        var normalizedBarcode = barcode?.Trim() ?? string.Empty;
        if (normalizedBarcode.Length is < 4 or > 80 || !BarcodePattern().IsMatch(normalizedBarcode))
        {
            errors[nameof(barcode)] = ["Barcode must contain 4 to 80 letters, numbers, hyphens or underscores."];
        }
        var normalizedType = barcodeType?.Trim() ?? string.Empty;
        if (normalizedType.Length == 0 || normalizedType.Length > 30 || !CodePattern().IsMatch(normalizedType))
        {
            errors[nameof(barcodeType)] = ["Barcode type is required and must contain letters, numbers, hyphens or underscores."];
        }
        if (versionNumber is long version) ValidateVersion(version, errors);
        return errors;
    }

    private static void ValidateCode(string code, IDictionary<string, string[]> errors)
    {
        var normalized = code?.Trim() ?? string.Empty;
        if (normalized.Length == 0) errors[nameof(code)] = ["Code is required."];
        else if (normalized.Length > 50) errors[nameof(code)] = ["Code cannot exceed 50 characters."];
        else if (!CodePattern().IsMatch(normalized)) errors[nameof(code)] = ["Code can contain letters, numbers, hyphens and underscores only."];
    }

    private static void ValidateMoney(decimal? value, string fieldName, string label, IDictionary<string, string[]> errors, bool optional)
    {
        if (optional && !value.HasValue) return;
        if (!value.HasValue || value.Value < 0 || value.Value > 999999999999999m)
        {
            errors[fieldName] = [$"{label} must be zero or a positive supported amount."];
        }
        else if (decimal.Round(value.Value, 4) != value.Value)
        {
            errors[fieldName] = [$"{label} can contain a maximum of 4 decimal places."];
        }
    }

    private static void ValidateQuantity(decimal value, string fieldName, string label, IDictionary<string, string[]> errors)
    {
        if (value < 0 || value > 999999999999999m)
        {
            errors[fieldName] = [$"{label} must be zero or a positive supported quantity."];
        }
        else if (decimal.Round(value, 4) != value)
        {
            errors[fieldName] = [$"{label} can contain a maximum of 4 decimal places."];
        }
    }

    private static void ValidateRequired(string? value, string fieldName, string label, int maximumLength, IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0) errors[fieldName] = [$"{label} is required."];
        else if (normalized.Length > maximumLength) errors[fieldName] = [$"{label} cannot exceed {maximumLength} characters."];
    }

    private static void ValidateOptional(string? value, string fieldName, string label, int maximumLength, IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > maximumLength)
        {
            errors[fieldName] = [$"{label} cannot exceed {maximumLength} characters."];
        }
    }

    private static void ValidateVersionAndThrow(long versionNumber)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateVersion(versionNumber, errors);
        ThrowIfInvalid(errors);
    }

    private static void ValidateVersion(long versionNumber, IDictionary<string, string[]> errors)
    {
        if (versionNumber < 1) errors[nameof(versionNumber)] = ["A valid record version is required."];
    }

    private static void ThrowIfInvalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new ProductManagementValidationException(errors);
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();

    [GeneratedRegex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex BarcodePattern();
}
