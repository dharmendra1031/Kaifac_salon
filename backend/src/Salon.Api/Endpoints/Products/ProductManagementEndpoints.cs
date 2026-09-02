using Salon.Application.Features.Products;

namespace Salon.Api.Endpoints.Products;

public static class ProductManagementEndpoints
{
    public static IEndpointRouteBuilder MapProductManagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var products = endpoints.MapGroup("/api/products").WithTags("Products").RequireAuthorization();
        products.MapGet("/options", GetOptionsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", ProductPermissionCodes.View));
        products.MapGet("/", GetProductsAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", ProductPermissionCodes.View));
        products.MapGet("/{id:long}", GetProductAsync)
            .RequireAuthorization(policy => policy.RequireClaim("permission", ProductPermissionCodes.View));
        products.MapPost("/", CreateProductAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ProductPermissionCodes.View);
                policy.RequireClaim("permission", ProductPermissionCodes.Manage);
            });
        products.MapPut("/{id:long}", UpdateProductAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ProductPermissionCodes.View);
                policy.RequireClaim("permission", ProductPermissionCodes.Manage);
            });
        products.MapPatch("/{id:long}/status", ChangeProductStatusAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ProductPermissionCodes.View);
                policy.RequireClaim("permission", ProductPermissionCodes.Manage);
            });
        products.MapPost("/{productId:long}/barcodes", CreateBarcodeAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ProductPermissionCodes.View);
                policy.RequireClaim("permission", ProductPermissionCodes.Manage);
            });
        products.MapPut("/{productId:long}/barcodes/{id:long}", UpdateBarcodeAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ProductPermissionCodes.View);
                policy.RequireClaim("permission", ProductPermissionCodes.Manage);
            });
        products.MapPatch("/{productId:long}/barcodes/{id:long}/status", ChangeBarcodeStatusAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ProductPermissionCodes.View);
                policy.RequireClaim("permission", ProductPermissionCodes.Manage);
            });
        products.MapPut("/{productId:long}/branches/{branchId:long}", SaveBranchSettingAsync)
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", ProductPermissionCodes.View);
                policy.RequireClaim("permission", ProductPermissionCodes.Manage);
            });
        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(IProductManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(ProductApiResponses.Options(await service.GetOptionsAsync(token))));

    private static Task<IResult> GetProductsAsync(
        long? branchId,
        bool? includeInactive,
        string? search,
        IProductManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok((await service.GetProductsAsync(branchId, includeInactive ?? false, search, token))
            .Select(ProductApiResponses.Summary)));

    private static Task<IResult> GetProductAsync(long id, IProductManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(ProductApiResponses.Details(await service.GetProductAsync(id, token))));

    private static Task<IResult> CreateProductAsync(CreateProductRequest request, IProductManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(ProductApiResponses.Details(await service.CreateProductAsync(request.ToCommand(), token)),
            statusCode: StatusCodes.Status201Created));

    private static Task<IResult> UpdateProductAsync(long id, UpdateProductRequest request, IProductManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(ProductApiResponses.Details(await service.UpdateProductAsync(request.ToCommand(id), token))));

    private static Task<IResult> ChangeProductStatusAsync(long id, ChangeProductStatusRequest request, IProductManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(ProductApiResponses.Details(await service.ChangeProductStatusAsync(
            new ChangeProductStatusCommand(id, request.IsActive, request.VersionNumber), token))));

    private static Task<IResult> CreateBarcodeAsync(long productId, SaveProductBarcodeRequest request, IProductManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Json(ProductApiResponses.Barcode(await service.CreateBarcodeAsync(request.ToCreateCommand(productId), token)),
            statusCode: StatusCodes.Status201Created));

    private static Task<IResult> UpdateBarcodeAsync(long productId, long id, SaveProductBarcodeRequest request, IProductManagementService service, CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(ProductApiResponses.Barcode(await service.UpdateBarcodeAsync(request.ToUpdateCommand(productId, id), token))));

    private static Task<IResult> ChangeBarcodeStatusAsync(
        long productId,
        long id,
        ChangeProductBarcodeStatusRequest request,
        IProductManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(ProductApiResponses.Barcode(await service.ChangeBarcodeStatusAsync(
            new ChangeProductBarcodeStatusCommand(id, productId, request.IsActive, request.VersionNumber), token))));

    private static Task<IResult> SaveBranchSettingAsync(
        long productId,
        long branchId,
        SaveBranchProductSettingRequest request,
        IProductManagementService service,
        CancellationToken token) =>
        ExecuteAsync(async () => Results.Ok(ProductApiResponses.BranchSetting(
            await service.SaveBranchSettingAsync(request.ToCommand(productId, branchId), token))));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try { return await operation(); }
        catch (ProductManagementValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (ProductManagementNotFoundException exception)
        {
            return Results.Problem(statusCode: 404, title: "Record not found", detail: exception.Message);
        }
        catch (ProductManagementConcurrencyException exception)
        {
            return Results.Problem(statusCode: 409, title: "Record changed", detail: exception.Message);
        }
        catch (ProductManagementConflictException exception)
        {
            return Results.Problem(statusCode: 409, title: "Product management conflict", detail: exception.Message);
        }
        catch (ProductManagementAuthenticationException exception)
        {
            return Results.Problem(statusCode: 401, title: "Authentication required", detail: exception.Message);
        }
    }
}
