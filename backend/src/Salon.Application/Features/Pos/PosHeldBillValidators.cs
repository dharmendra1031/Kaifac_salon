using System.Text.Json;

namespace Salon.Application.Features.Pos;

public static class PosHeldBillValidators
{
    private const int MaximumPayloadCharacters = 262_144;

    public static PosHeldBillDraftMetadata ValidateAndThrow(CreatePosHeldBillCommand command)
    {
        var errors = NewErrors();
        ValidateIdentity(command.BranchId, command.Label, command.SchemaVersion, errors);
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
        if (string.IsNullOrWhiteSpace(label)) errors["label"] = ["A held bill name is required."];
        else if (label.Trim().Length > 200) errors["label"] = ["Held bill name cannot exceed 200 characters."];
        if (schemaVersion is < 1 or > 100) errors["schemaVersion"] = ["Held bill schema version is invalid."];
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
                    errors["draft.lines"] = ["Held bill must contain between 1 and 200 lines."];
            }

            guestName = ReadOptionalText(draft, "guestName", 200, "draft.guestName", errors);
            guestMobile = ReadOptionalText(draft, "guestMobile", 30, "draft.guestMobile", errors);
        }

        if (context is { } contextValue && contextValue.ValueKind != JsonValueKind.Null)
        {
            if (contextValue.ValueKind != JsonValueKind.Object)
                errors["context"] = ["Held bill checkout context must be a JSON object."];
            else if (contextValue.GetRawText().Length > MaximumPayloadCharacters)
                errors["context"] = ["Held bill checkout context is too large."];
        }

        return new PosHeldBillDraftMetadata(itemCount, guestName, guestMobile);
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

    private static Dictionary<string, string[]> NewErrors() =>
        new(StringComparer.OrdinalIgnoreCase);

    private static void Throw(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new PosValidationException(errors);
    }
}
