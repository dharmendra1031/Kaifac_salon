using System.Text.Json;

namespace Salon.Application.Features.Pos;

public sealed record CreatePosHeldBillCommand(
    long BranchId,
    string Label,
    int SchemaVersion,
    JsonElement Draft,
    JsonElement? Context,
    string IdempotencyKey);

public sealed record UpdatePosHeldBillCommand(
    long Id,
    long BranchId,
    long VersionNumber,
    string Label,
    int SchemaVersion,
    JsonElement Draft,
    JsonElement? Context);

public sealed record DiscardPosHeldBillCommand(long Id, long VersionNumber);

public sealed record PosHeldBillDraftMetadata(
    int ItemCount,
    string? GuestName,
    string? GuestMobile);

public sealed record PosHeldBillServicePreviewResult(
    string NameEnglish,
    string NameArabic,
    bool HasAssignedEmployee,
    string? EmployeeNameEnglish,
    string? EmployeeNameArabic);

public sealed record PosHeldBillSummaryResult(
    long Id,
    long BranchId,
    string Label,
    int ItemCount,
    string? GuestName,
    string? GuestMobile,
    DateTime CreatedAtUtc,
    long? CreatedByUserId,
    long VersionNumber,
    IReadOnlyCollection<PosHeldBillServicePreviewResult>? ServicePreviews = null);

public sealed record PosHeldBillResult(
    PosHeldBillSummaryResult Summary,
    int SchemaVersion,
    JsonElement Draft,
    JsonElement? Context);

public partial interface IPosManagementService
{
    Task<int> DiscardActiveBranchHeldBillsAsync(long branchId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<PosHeldBillSummaryResult>> GetHeldBillsAsync(
        long branchId,
        CancellationToken cancellationToken = default);

    Task<PosHeldBillResult> CreateHeldBillAsync(
        CreatePosHeldBillCommand command,
        CancellationToken cancellationToken = default);

    Task<PosHeldBillResult> UpdateHeldBillAsync(
        UpdatePosHeldBillCommand command,
        CancellationToken cancellationToken = default);

    Task<PosHeldBillResult> RestoreHeldBillAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task DiscardHeldBillAsync(
        DiscardPosHeldBillCommand command,
        CancellationToken cancellationToken = default);
}
