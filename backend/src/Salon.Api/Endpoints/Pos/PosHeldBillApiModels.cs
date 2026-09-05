using System.Text.Json;
using Salon.Application.Features.Pos;

namespace Salon.Api.Endpoints.Pos;

public sealed record CreatePosHeldBillRequest(
    long BranchId,
    string Label,
    int SchemaVersion,
    JsonElement Draft,
    JsonElement? Context,
    string IdempotencyKey)
{
    public CreatePosHeldBillCommand ToCommand() =>
        new(BranchId, Label, SchemaVersion, Draft, Context, IdempotencyKey);
}

public sealed record UpdatePosHeldBillRequest(
    long BranchId,
    long VersionNumber,
    string Label,
    int SchemaVersion,
    JsonElement Draft,
    JsonElement? Context)
{
    public UpdatePosHeldBillCommand ToCommand(long id) =>
        new(id, BranchId, VersionNumber, Label, SchemaVersion, Draft, Context);
}
