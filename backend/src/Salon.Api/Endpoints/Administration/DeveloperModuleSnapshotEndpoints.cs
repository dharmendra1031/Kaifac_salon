using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Api.Authentication;
using Salon.Application.Features.Administration;
using Salon.Infrastructure.Features.Administration;
using Salon.Infrastructure.Features.Configuration;
using Salon.Infrastructure.Persistence;

namespace Salon.Api.Endpoints.Administration;

public static class DeveloperModuleSnapshotEndpoints
{
    public static void MapDeveloperModuleSnapshot(this IEndpointRouteBuilder endpoints, string? salonCode)
    {
        // No client-provided salon or branch selector; scope is provisioned by the deployment operator.
        var configuredCode = salonCode?.Trim();
        endpoints.MapGet("/api/developer/modules", async (HttpContext context,
            SalonDbContext dbContext, CancellationToken cancellationToken) =>
        {
            context.Response.Headers["Cache-Control"] = "no-store";
            if (string.IsNullOrWhiteSpace(configuredCode) || configuredCode.Length > 100)
                return (IResult)Results.StatusCode(StatusCodes.Status403Forbidden);

            var salons = await dbContext.Set<global::Salon.Domain.Entities.Salon>()
                .AsNoTracking()
                .Where(salon => salon.Code == configuredCode && salon.IsActive && salon.DeletedAtUtc == null)
                .Select(salon => new { salon.Id, salon.Code, salon.Name })
                .Take(2)
                .ToListAsync(cancellationToken);

            if (salons.Count != 1 || !string.Equals(salons[0].Code, configuredCode, StringComparison.Ordinal))
                return (IResult)Results.StatusCode(StatusCodes.Status403Forbidden);

            var scopedSalon = salons[0];
            try
            {
                var modules = await AdministrationModuleManagementService.ReadModuleSnapshotAsync(
                    dbContext, scopedSalon.Id, DateTime.UtcNow, cancellationToken);
                var branches = await dbContext.Branches.AsNoTracking()
                    .Where(branch => branch.SalonId == scopedSalon.Id && branch.IsActive && branch.DeletedAtUtc == null)
                    .OrderBy(branch => branch.Name)
                    .Select(branch => new { branch.Id, branch.Code, branch.Name })
                    .ToListAsync(cancellationToken);

                var resolver = new ModuleAccessResolver(dbContext);
                var branchAccess = new List<DeveloperBranchModuleSnapshot>();
                foreach (var branch in branches)
                {
                    var effectiveCodes = await resolver.GetEnabledModuleCodesAsync(
                        scopedSalon.Id, branch.Id, cancellationToken);
                    branchAccess.Add(new DeveloperBranchModuleSnapshot(
                        branch.Code, branch.Name, effectiveCodes.Order(StringComparer.OrdinalIgnoreCase).ToArray()));
                }

                // Counts are intentionally salon-wide, including inactive branches with unfinished work.
                // This is an advisory snapshot, not a concurrency-safe authorization to disable a module.
                var salonId = scopedSalon.Id;
                var pending = new DeveloperPendingOperations(
                    await dbContext.Appointments.CountAsync(item => item.SalonId == salonId &&
                        (item.Status == AppointmentStatuses.Booked || item.Status == AppointmentStatuses.Confirmed ||
                         item.Status == AppointmentStatuses.CheckedIn || item.Status == AppointmentStatuses.InService), cancellationToken),
                    await dbContext.Set<PosHeldBill>().CountAsync(item => item.SalonId == salonId &&
                        item.Status == PosHeldBillStatuses.Active, cancellationToken),
                    await dbContext.CashRegisterSessions.CountAsync(item => item.SalonId == salonId &&
                        item.Status == CashRegisterStatuses.Open, cancellationToken),
                    await dbContext.CashRegisterSessions.CountAsync(item => item.SalonId == salonId &&
                        item.ApprovalStatus == CashRegisterApprovalStatuses.Pending, cancellationToken),
                    await dbContext.PurchaseOrders.CountAsync(item => item.SalonId == salonId &&
                        (item.Status == PurchaseOrderStatuses.Draft || item.Status == PurchaseOrderStatuses.Submitted ||
                         item.Status == PurchaseOrderStatuses.Approved || item.Status == PurchaseOrderStatuses.PartiallyReceived ||
                         item.Status == PurchaseOrderStatuses.Received), cancellationToken),
                    await dbContext.GoodsReceipts.CountAsync(item => item.SalonId == salonId &&
                        item.Status == GoodsReceiptStatuses.Draft, cancellationToken),
                    await dbContext.InventoryTransfers.CountAsync(item => item.SalonId == salonId &&
                        (item.Status == InventoryTransferStatuses.Draft || item.Status == InventoryTransferStatuses.Approved ||
                         item.Status == InventoryTransferStatuses.InTransit), cancellationToken));

                var audit = new AuditLog
                {
                    SalonId = salonId,
                    UserId = null,
                    BranchId = null,
                    Action = "DEVELOPER_MODULE_SNAPSHOT_READ",
                    EntityName = nameof(SalonModuleSetting),
                    EntityId = salonId.ToString(global::System.Globalization.CultureInfo.InvariantCulture),
                    MetadataJson = JsonSerializer.Serialize(new
                    {
                        ActorType = "DEVELOPER",
                        DeveloperIdentity = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub),
                        Operation = "READ_ONLY",
                        PendingOperations = pending
                    })
                };
                dbContext.AuditLogs.Add(audit);
                // Persist attribution before returning the technical snapshot.
                await dbContext.SaveChangesAsync(cancellationToken);
                return Results.Ok(new
                {
                    salonCode = scopedSalon.Code, salonName = scopedSalon.Name,
                    modules, branchAccess, pendingOperations = pending,
                    auditId = audit.Id, observedAtUtc = DateTime.UtcNow
                });
            }
            catch (AdministrationConflictException)
            {
                return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                    title: "Module configuration incomplete",
                    detail: "Complete the existing foundation repair before managing modules.");
            }
        }).RequireAuthorization(DeveloperAuthentication.Policy);
    }
}

public sealed record DeveloperBranchModuleSnapshot(string BranchCode, string BranchName, IReadOnlyCollection<string> EnabledModuleCodes);

public sealed record DeveloperPendingOperations(
    int ActiveAppointments,
    int ActiveHeldBills,
    int OpenCashRegisters,
    int PendingCashApprovals,
    int UnclosedPurchaseOrders,
    int DraftGoodsReceipts,
    int UnfinishedInventoryTransfers);
