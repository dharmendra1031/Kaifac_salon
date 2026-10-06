using System.Text.Json;

namespace Salon.Application.Features.Pos;

public static class PosHeldBillValidators
{
    public const int CurrentSchemaVersion = 4;
    private const int MaximumPayloadCharacters = 262_144;

    public static PosHeldBillDraftMetadata ValidateAndThrow(CreatePosHeldBillCommand command)
    {
        var errors = NewErrors();
        ValidateIdentity(command.BranchId, command.Label, command.SchemaVersion, errors);
        RequiredText(command.IdempotencyKey, "idempotencyKey", 160, errors);
        var metadata = ValidatePayload(command.BranchId, command.Draft, command.Context, errors);
        Throw(errors);
        return metadata;
    }

    public static PosHeldBillDraftMetadata ValidateAndThrow(UpdatePosHeldBillCommand command)
    {
        var errors = NewErrors();
        if (command.Id <= 0) errors["id"] = ["A valid held bill ID is required."];
        if (command.VersionNumber < 1) errors["versionNumber"] = ["A valid held bill version is required."];
        ValidateIdentity(command.BranchId, command.Label, command.SchemaVersion, errors);
        var metadata = ValidatePayload(command.BranchId, command.Draft, command.Context, errors);
        Throw(errors);
        return metadata;
    }

    public static void ValidateAndThrow(DiscardPosHeldBillCommand command)
    {
        var errors = NewErrors();
        if (command.Id <= 0) errors["id"] = ["A valid held bill ID is required."];
        if (command.VersionNumber < 1) errors["versionNumber"] = ["A valid held bill version is required."];
        Throw(errors);
    }

    private static void ValidateIdentity(
        long branchId,
        string? label,
        int schemaVersion,
        IDictionary<string, string[]> errors)
    {
        if (branchId <= 0) errors["branchId"] = ["A valid branch ID is required."];
        RequiredText(label, "label", 200, errors);
        if (schemaVersion != CurrentSchemaVersion)
            errors["schemaVersion"] = [$"Held bill schema version {CurrentSchemaVersion} is required."];
    }

    private static PosHeldBillDraftMetadata ValidatePayload(
        long branchId,
        JsonElement draft,
        JsonElement? context,
        IDictionary<string, string[]> errors)
    {
        var itemCount = 0;
        string? guestName = null;
        string? guestMobile = null;

        if (draft.ValueKind != JsonValueKind.Object)
        {
            errors["draft"] = ["Held bill draft must be a JSON object."];
        }
        else
        {
            if (draft.GetRawText().Length > MaximumPayloadCharacters)
                errors["draft"] = ["Held bill draft is too large."];

            if (!draft.TryGetProperty("branchId", out var draftBranchId) ||
                draftBranchId.ValueKind != JsonValueKind.Number ||
                !draftBranchId.TryGetInt64(out var parsedBranchId) ||
                parsedBranchId != branchId)
            {
                errors["draft.branchId"] = ["Held bill draft must belong to the selected branch."];
            }

            if (!draft.TryGetProperty("lines", out var lines) || lines.ValueKind != JsonValueKind.Array)
            {
                errors["draft.lines"] = ["Held bill draft lines are required."];
            }
            else
            {
                itemCount = lines.GetArrayLength();
                if (itemCount is < 1 or > 200)
                {
                    errors["draft.lines"] = ["Held bill must contain between 1 and 200 lines."];
                }
                else
                {
                    ValidateDraftLines(lines, errors);
                }
            }

            guestName = ReadOptionalText(draft, "guestName", 200, "draft.guestName", errors);
            guestMobile = ReadOptionalText(draft, "guestMobile", 30, "draft.guestMobile", errors);
        }

        ValidateContext(context, errors);
        return new PosHeldBillDraftMetadata(itemCount, guestName, guestMobile);
    }

    private static void ValidateDraftLines(JsonElement lines, IDictionary<string, string[]> errors)
    {
        var index = 0;
        foreach (var line in lines.EnumerateArray())
        {
            var prefix = $"draft.lines[{index}]";
            if (line.ValueKind != JsonValueKind.Object)
            {
                errors[prefix] = ["Held bill line must be a JSON object."];
                index++;
                continue;
            }

            RequiredPositiveId(line, "id", $"{prefix}.id", errors);
            RequiredEnumText(
                line,
                "type",
                $"{prefix}.type",
                ["SERVICE", "PRODUCT", "MEMBERSHIP", "PACKAGE"],
                errors);
            RequiredPositiveNumber(line, "quantity", $"{prefix}.quantity", errors);
            index++;
        }
    }

    private static void ValidateContext(JsonElement? context, IDictionary<string, string[]> errors)
    {
        if (context is null || context.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return;

        var value = context.Value;
        if (value.ValueKind != JsonValueKind.Object)
        {
            errors["context"] = ["Held bill checkout context must be a JSON object."];
            return;
        }
        if (value.GetRawText().Length > MaximumPayloadCharacters)
        {
            errors["context"] = ["Held bill checkout context is too large."];
            return;
        }

        ValidateCustomer(value, errors);
        ValidateAppointment(value, errors);
        ValidateEmployeeRecord(value, errors);
        ValidateDiscountRecord(value, errors);
        ValidateOverrideRecord(value, errors);
        ValidatePayments(value, errors);

        if (value.TryGetProperty("invoiceReservationKey", out var reservationKey) &&
            reservationKey.ValueKind != JsonValueKind.Null &&
            (reservationKey.ValueKind != JsonValueKind.String ||
             string.IsNullOrWhiteSpace(reservationKey.GetString()) ||
             reservationKey.GetString()!.Length > 100))
        {
            errors["context.invoiceReservationKey"] = ["Invoice reservation key is invalid."];
        }
        if (value.TryGetProperty("reservationOwnerUserId", out var reservationOwner) &&
            reservationOwner.ValueKind != JsonValueKind.Null &&
            (reservationOwner.ValueKind != JsonValueKind.Number ||
             !reservationOwner.TryGetInt64(out var ownerId) || ownerId <= 0))
        {
            errors["context.reservationOwnerUserId"] = ["Invoice reservation owner is invalid."];
        }
        if (value.TryGetProperty("reservationPosNo", out var reservationPosNo) &&
            reservationPosNo.ValueKind != JsonValueKind.Null &&
            (reservationPosNo.ValueKind != JsonValueKind.Number ||
             !reservationPosNo.TryGetInt32(out var posNo) || posNo <= 0))
        {
            errors["context.reservationPosNo"] = ["Invoice reservation POS number is invalid."];
        }

        if (!value.TryGetProperty("isSplitPaymentOpen", out var split) ||
            split.ValueKind is not JsonValueKind.True and not JsonValueKind.False)
        {
            errors["context.isSplitPaymentOpen"] = ["Split payment state must be true or false."];
        }
    }

    private static void ValidateCustomer(JsonElement context, IDictionary<string, string[]> errors)
    {
        if (!context.TryGetProperty("customer", out var customer))
        {
            errors["context.customer"] = ["Customer context is required."];
            return;
        }
        if (customer.ValueKind == JsonValueKind.Null) return;
        if (customer.ValueKind != JsonValueKind.Object)
        {
            errors["context.customer"] = ["Customer context must be an object or null."];
            return;
        }

        RequiredPositiveId(customer, "id", "context.customer.id", errors);
        RequiredJsonText(customer, "code", "context.customer.code", 100, allowEmpty: false, errors);
        RequiredJsonText(customer, "fullName", "context.customer.fullName", 200, allowEmpty: false, errors);
        RequiredJsonText(customer, "mobile", "context.customer.mobile", 30, allowEmpty: true, errors);
    }

    private static void ValidateAppointment(JsonElement context, IDictionary<string, string[]> errors)
    {
        if (!context.TryGetProperty("appointmentId", out var appointmentId))
        {
            errors["context.appointmentId"] = ["Appointment context is required."];
            return;
        }
        if (appointmentId.ValueKind == JsonValueKind.Null) return;
        if (appointmentId.ValueKind != JsonValueKind.Number ||
            !appointmentId.TryGetInt64(out var id) ||
            id <= 0)
        {
            errors["context.appointmentId"] = ["Appointment ID must be a positive identifier or null."];
        }
    }

    private static void ValidateEmployeeRecord(JsonElement context, IDictionary<string, string[]> errors)
    {
        if (!TryGetObject(context, "lineEmployeeIds", "context.lineEmployeeIds", errors, out var record))
            return;

        var count = 0;
        foreach (var property in record.EnumerateObject())
        {
            count++;
            if (count > 200)
            {
                errors["context.lineEmployeeIds"] = ["A maximum of 200 line employee assignments is allowed."];
                break;
            }
            if (property.Name.Length > 160 ||
                property.Value.ValueKind != JsonValueKind.Number ||
                !property.Value.TryGetInt64(out var employeeId) ||
                employeeId <= 0)
            {
                errors[$"context.lineEmployeeIds.{property.Name}"] = ["Employee assignment must contain a positive employee ID."];
            }
        }
    }

    private static void ValidateDiscountRecord(JsonElement context, IDictionary<string, string[]> errors)
    {
        if (!TryGetObject(context, "lineDiscounts", "context.lineDiscounts", errors, out var record))
            return;

        var count = 0;
        foreach (var property in record.EnumerateObject())
        {
            count++;
            if (count > 200)
            {
                errors["context.lineDiscounts"] = ["A maximum of 200 line discounts is allowed."];
                break;
            }
            var prefix = $"context.lineDiscounts.{property.Name}";
            if (property.Name.Length > 160 || property.Value.ValueKind != JsonValueKind.Object)
            {
                errors[prefix] = ["Line discount context is invalid."];
                continue;
            }
            RequiredEnumText(property.Value, "calculationMethod", $"{prefix}.calculationMethod", ["AMOUNT", "PERCENTAGE"], errors);
            RequiredJsonText(property.Value, "valueText", $"{prefix}.valueText", 50, allowEmpty: true, errors);
            RequiredJsonText(property.Value, "reason", $"{prefix}.reason", 1000, allowEmpty: true, errors);
        }
    }

    private static void ValidateOverrideRecord(JsonElement context, IDictionary<string, string[]> errors)
    {
        if (!TryGetObject(context, "lineOverrides", "context.lineOverrides", errors, out var record))
            return;

        var count = 0;
        foreach (var property in record.EnumerateObject())
        {
            count++;
            if (count > 200)
            {
                errors["context.lineOverrides"] = ["A maximum of 200 line price overrides is allowed."];
                break;
            }
            var prefix = $"context.lineOverrides.{property.Name}";
            if (property.Name.Length > 160 || property.Value.ValueKind != JsonValueKind.Object)
            {
                errors[prefix] = ["Line price override context is invalid."];
                continue;
            }
            RequiredJsonText(property.Value, "priceText", $"{prefix}.priceText", 50, allowEmpty: true, errors);
            RequiredJsonText(property.Value, "reason", $"{prefix}.reason", 1000, allowEmpty: true, errors);
        }
    }

    private static void ValidatePayments(JsonElement context, IDictionary<string, string[]> errors)
    {
        if (!context.TryGetProperty("payments", out var payments) || payments.ValueKind != JsonValueKind.Array)
        {
            errors["context.payments"] = ["Payment context must be an array."];
            return;
        }
        if (payments.GetArrayLength() > 10)
        {
            errors["context.payments"] = ["A maximum of 10 held payment rows is allowed."];
            return;
        }

        var index = 0;
        foreach (var payment in payments.EnumerateArray())
        {
            var prefix = $"context.payments[{index}]";
            if (payment.ValueKind != JsonValueKind.Object)
            {
                errors[prefix] = ["Held payment row must be a JSON object."];
                index++;
                continue;
            }

            RequiredJsonText(payment, "key", $"{prefix}.key", 120, allowEmpty: false, errors);
            RequiredPositiveId(payment, "salonPaymentMethodId", $"{prefix}.salonPaymentMethodId", errors);
            RequiredJsonText(payment, "amountText", $"{prefix}.amountText", 50, allowEmpty: true, errors);
            RequiredJsonText(payment, "cashTenderedText", $"{prefix}.cashTenderedText", 50, allowEmpty: true, errors);
            RequiredJsonText(payment, "externalReference", $"{prefix}.externalReference", 200, allowEmpty: true, errors);
            index++;
        }
    }

    private static bool TryGetObject(
        JsonElement parent,
        string propertyName,
        string errorKey,
        IDictionary<string, string[]> errors,
        out JsonElement value)
    {
        if (!parent.TryGetProperty(propertyName, out value) || value.ValueKind != JsonValueKind.Object)
        {
            errors[errorKey] = ["Value must be a JSON object."];
            return false;
        }
        return true;
    }

    private static void RequiredPositiveId(
        JsonElement parent,
        string propertyName,
        string errorKey,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.Number ||
            !value.TryGetInt64(out var id) ||
            id <= 0)
        {
            errors[errorKey] = ["A positive identifier is required."];
        }
    }

    private static void RequiredPositiveNumber(
        JsonElement parent,
        string propertyName,
        string errorKey,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.Number ||
            !value.TryGetDecimal(out var number) ||
            number <= 0)
        {
            errors[errorKey] = ["A positive numeric value is required."];
        }
    }

    private static void RequiredEnumText(
        JsonElement parent,
        string propertyName,
        string errorKey,
        IReadOnlyCollection<string> allowed,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.String)
        {
            errors[errorKey] = ["A supported value is required."];
            return;
        }
        var text = value.GetString()?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(text) || !allowed.Contains(text))
            errors[errorKey] = ["A supported value is required."];
    }

    private static void RequiredJsonText(
        JsonElement parent,
        string propertyName,
        string errorKey,
        int maxLength,
        bool allowEmpty,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.String)
        {
            errors[errorKey] = ["Text value is required."];
            return;
        }
        var text = value.GetString() ?? string.Empty;
        if ((!allowEmpty && string.IsNullOrWhiteSpace(text)) || text.Length > maxLength)
            errors[errorKey] = [$"Text value must be {(allowEmpty ? "at most" : "between 1 and")} {maxLength} characters."];
    }

    private static string? ReadOptionalText(
        JsonElement parent,
        string propertyName,
        int maxLength,
        string errorKey,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;
        if (value.ValueKind != JsonValueKind.String)
        {
            errors[errorKey] = ["Value must be text."];
            return null;
        }

        var text = value.GetString()?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        if (text.Length > maxLength)
        {
            errors[errorKey] = [$"Value cannot exceed {maxLength} characters."];
            return null;
        }
        return text;
    }

    private static void RequiredText(
        string? value,
        string key,
        int maxLength,
        IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
            errors[key] = ["A value is required."];
        else if (value.Trim().Length > maxLength)
            errors[key] = [$"Value cannot exceed {maxLength} characters."];
    }

    private static Dictionary<string, string[]> NewErrors() =>
        new(StringComparer.OrdinalIgnoreCase);

    private static void Throw(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new PosValidationException(errors);
    }
}
