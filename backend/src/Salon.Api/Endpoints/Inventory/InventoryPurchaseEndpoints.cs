using Salon.Application.Features.Inventory;

namespace Salon.Api.Endpoints.Inventory;

public static class InventoryPurchaseEndpoints
{
    public static IEndpointRouteBuilder MapInventoryPurchaseEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var purchase = endpoints.MapGroup("/api/purchase")
            .WithTags("Purchase Management")
            .RequireAuthorization();

        purchase.MapGet("/options", GetOptionsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseView));

        purchase.MapGet("/suppliers", GetSuppliersAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseView));
        purchase.MapGet("/suppliers/{id:long}", GetSupplierAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseView));
        purchase.MapPost("/suppliers", CreateSupplierAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseManage));
        purchase.MapPut("/suppliers/{id:long}", UpdateSupplierAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseManage));
        purchase.MapPatch("/suppliers/{id:long}/status", SetSupplierStatusAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseManage));

        purchase.MapGet("/orders", GetPurchaseOrdersAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseView));
        purchase.MapGet("/orders/{id:long}", GetPurchaseOrderAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseView));
        purchase.MapPost("/orders", CreatePurchaseOrderAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseManage));
        purchase.MapPut("/orders/{id:long}", UpdatePurchaseOrderAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseManage));
        purchase.MapPost("/orders/{id:long}/submit", SubmitPurchaseOrderAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseManage));
        purchase.MapPost("/orders/{id:long}/approve", ApprovePurchaseOrderAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseApprove));
        purchase.MapPost("/orders/{id:long}/reject", RejectPurchaseOrderAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseApprove));
        purchase.MapPost("/orders/{id:long}/cancel", CancelPurchaseOrderAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseManage));
        purchase.MapPost("/orders/{id:long}/close", ClosePurchaseOrderAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseManage));

        purchase.MapGet("/receipts", GetGoodsReceiptsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseView));
        purchase.MapGet("/receipts/{id:long}", GetGoodsReceiptAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseView));
        purchase.MapPost("/receipts", CreateGoodsReceiptAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseReceive));
        purchase.MapPut("/receipts/{id:long}", UpdateGoodsReceiptAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseReceive));
        purchase.MapPost("/receipts/{id:long}/post", PostGoodsReceiptAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseReceive));
        purchase.MapPost("/receipts/{id:long}/void", VoidGoodsReceiptAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.PurchaseReceive));

        var inventory = endpoints.MapGroup("/api/inventory")
            .WithTags("Inventory Management")
            .RequireAuthorization();
        inventory.MapGet("/balances", GetBalancesAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryView));
        inventory.MapGet("/movements", GetMovementsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryView));
        inventory.MapPost("/adjustments", PostAdjustmentAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryAdjust));
        inventory.MapGet("/transfers", GetTransfersAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryView));
        inventory.MapGet("/transfers/{id:long}", GetTransferAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryView));
        inventory.MapPost("/transfers", CreateTransferAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryTransfer));
        inventory.MapPut("/transfers/{id:long}", UpdateTransferAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryTransfer));
        inventory.MapPost("/transfers/{id:long}/approve", ApproveTransferAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryTransfer));
        inventory.MapPost("/transfers/{id:long}/ship", ShipTransferAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryTransfer));
        inventory.MapPost("/transfers/{id:long}/receive", ReceiveTransferAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryTransfer));
        inventory.MapPost("/transfers/{id:long}/cancel", CancelTransferAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.InventoryTransfer));
        inventory.MapPost("/barcode-labels", GetBarcodeLabelsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", InventoryPurchasePermissionCodes.ProductsView));

        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(long branchId, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetOptionsAsync(branchId, token)));

    private static Task<IResult> GetSuppliersAsync(string? search, bool? isActive, int? page, int? pageSize,
        IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetSuppliersAsync(
            new SupplierListQuery(search, isActive, page ?? 1, pageSize ?? 50), token)));

    private static Task<IResult> GetSupplierAsync(long id, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetSupplierAsync(id, token)));

    private static Task<IResult> CreateSupplierAsync(SaveSupplierRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(await service.CreateSupplierAsync(request.ToCreateCommand(), token), statusCode: 201));

    private static Task<IResult> UpdateSupplierAsync(long id, SaveSupplierRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.UpdateSupplierAsync(request.ToUpdateCommand(id), token)));

    private static Task<IResult> SetSupplierStatusAsync(long id, SetSupplierStatusRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.SetSupplierStatusAsync(
            new SetSupplierStatusCommand(id, request.IsActive, request.VersionNumber), token)));

    private static Task<IResult> GetPurchaseOrdersAsync(long? branchId, long? supplierId, DateOnly from, DateOnly to,
        string? status, string? search, int? page, int? pageSize, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetPurchaseOrdersAsync(
            new PurchaseOrderListQuery(branchId, supplierId, from, to, status, search, page ?? 1, pageSize ?? 50), token)));

    private static Task<IResult> GetPurchaseOrderAsync(long id, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetPurchaseOrderAsync(id, token)));

    private static Task<IResult> CreatePurchaseOrderAsync(SavePurchaseOrderRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(await service.CreatePurchaseOrderAsync(request.ToCreateCommand(), token), statusCode: 201));

    private static Task<IResult> UpdatePurchaseOrderAsync(long id, SavePurchaseOrderRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.UpdatePurchaseOrderAsync(request.ToUpdateCommand(id), token)));

    private static Task<IResult> SubmitPurchaseOrderAsync(long id, PurchaseOrderLifecycleRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.SubmitPurchaseOrderAsync(request.ToCommand(id), token)));
    private static Task<IResult> ApprovePurchaseOrderAsync(long id, PurchaseOrderLifecycleRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ApprovePurchaseOrderAsync(request.ToCommand(id), token)));
    private static Task<IResult> RejectPurchaseOrderAsync(long id, PurchaseOrderLifecycleRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.RejectPurchaseOrderAsync(request.ToCommand(id), token)));
    private static Task<IResult> CancelPurchaseOrderAsync(long id, PurchaseOrderLifecycleRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.CancelPurchaseOrderAsync(request.ToCommand(id), token)));
    private static Task<IResult> ClosePurchaseOrderAsync(long id, PurchaseOrderLifecycleRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ClosePurchaseOrderAsync(request.ToCommand(id), token)));

    private static Task<IResult> GetGoodsReceiptsAsync(long? branchId, long? purchaseOrderId, long? supplierId,
        DateOnly from, DateOnly to, string? status, string? search, int? page, int? pageSize,
        IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetGoodsReceiptsAsync(
            new GoodsReceiptListQuery(branchId, purchaseOrderId, supplierId, from, to, status, search, page ?? 1, pageSize ?? 50), token)));

    private static Task<IResult> GetGoodsReceiptAsync(long id, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetGoodsReceiptAsync(id, token)));

    private static Task<IResult> CreateGoodsReceiptAsync(SaveGoodsReceiptRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(await service.CreateGoodsReceiptAsync(request.ToCreateCommand(), token), statusCode: 201));

    private static Task<IResult> UpdateGoodsReceiptAsync(long id, SaveGoodsReceiptRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.UpdateGoodsReceiptAsync(request.ToUpdateCommand(id), token)));

    private static Task<IResult> PostGoodsReceiptAsync(long id, PostGoodsReceiptRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.PostGoodsReceiptAsync(request.ToCommand(id), token)));

    private static Task<IResult> VoidGoodsReceiptAsync(long id, VoidGoodsReceiptRequest request, IPurchaseManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.VoidGoodsReceiptAsync(request.ToCommand(id), token)));

    private static Task<IResult> GetBalancesAsync(long branchId, string? search, bool? lowStockOnly, bool? activeOnly,
        int? page, int? pageSize, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetBalancesAsync(
            new InventoryBalanceQuery(branchId, search, lowStockOnly ?? false, activeOnly ?? true, page ?? 1, pageSize ?? 50), token)));

    private static Task<IResult> GetMovementsAsync(long? branchId, long? productId, DateOnly from, DateOnly to,
        string? transactionType, string? search, int? page, int? pageSize,
        IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetMovementsAsync(
            new StockMovementQuery(branchId, productId, from, to, transactionType, search, page ?? 1, pageSize ?? 50), token)));

    private static Task<IResult> PostAdjustmentAsync(PostInventoryAdjustmentRequest request,
        IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(await service.PostAdjustmentAsync(request.ToCommand(), token), statusCode: 201));

    private static Task<IResult> GetTransfersAsync(long? branchId, DateOnly from, DateOnly to, string? status,
        string? search, int? page, int? pageSize, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetTransfersAsync(
            new InventoryTransferListQuery(branchId, from, to, status, search, page ?? 1, pageSize ?? 50), token)));

    private static Task<IResult> GetTransferAsync(long id, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetTransferAsync(id, token)));

    private static Task<IResult> CreateTransferAsync(SaveInventoryTransferRequest request, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(await service.CreateTransferAsync(request.ToCreateCommand(), token), statusCode: 201));

    private static Task<IResult> UpdateTransferAsync(long id, SaveInventoryTransferRequest request, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.UpdateTransferAsync(request.ToUpdateCommand(id), token)));

    private static Task<IResult> ApproveTransferAsync(long id, InventoryTransferLifecycleRequest request, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ApproveTransferAsync(request.ToCommand(id), token)));
    private static Task<IResult> ShipTransferAsync(long id, InventoryTransferLifecycleRequest request, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ShipTransferAsync(request.ToCommand(id), token)));
    private static Task<IResult> ReceiveTransferAsync(long id, InventoryTransferLifecycleRequest request, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.ReceiveTransferAsync(request.ToCommand(id), token)));
    private static Task<IResult> CancelTransferAsync(long id, InventoryTransferLifecycleRequest request, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.CancelTransferAsync(request.ToCommand(id), token)));

    private static Task<IResult> GetBarcodeLabelsAsync(BarcodeLabelRequest request, IInventoryManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(await service.GetBarcodeLabelsAsync(request.ToQuery(), token)));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try { return await operation(); }
        catch (InventoryPurchaseValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(pair => pair.Key, pair => pair.Value,
                StringComparer.OrdinalIgnoreCase));
        }
        catch (InventoryPurchaseNotFoundException exception)
        {
            return Results.Problem(statusCode: 404, title: "Record not found", detail: exception.Message);
        }
        catch (InventoryPurchaseConcurrencyException exception)
        {
            return Results.Problem(statusCode: 409, title: "Record changed", detail: exception.Message);
        }
        catch (InventoryPurchaseConflictException exception)
        {
            return Results.Problem(statusCode: 409, title: "Inventory or purchase conflict", detail: exception.Message);
        }
        catch (InventoryPurchaseAuthenticationException exception)
        {
            return Results.Problem(statusCode: 401, title: "Authentication required", detail: exception.Message);
        }
    }
}
