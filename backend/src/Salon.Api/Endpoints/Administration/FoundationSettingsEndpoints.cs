using Salon.Application.Features.Administration;

namespace Salon.Api.Endpoints.Administration;

public static class FoundationSettingsEndpoints
{
    public static IEndpointRouteBuilder MapFoundationSettingsEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/administration/foundation-settings")
            .WithTags("Foundation Settings")
            .RequireAuthorization();

        group.MapGet("/", GetOverviewAsync)
            .WithName("GetFoundationSettingsOverview")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.BranchSettingsManage));

        group.MapPut("/branches/{branchId:long}", UpdateBranchSettingsAsync)
            .WithName("UpdateBranchSettingsOverrides")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.BranchSettingsManage));

        group.MapPut("/branches/{branchId:long}/booking-policy", UpdateBookingPolicyAsync)
            .WithName("UpdateBranchBookingPolicy")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.BranchSettingsManage));

        group.MapPut("/branches/{branchId:long}/features", UpdateBranchFeaturesAsync)
            .WithName("UpdateBranchFeatures")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.BranchSettingsManage));

        group.MapGet("/customer-signup", GetCustomerSignupSettingsAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.BranchSettingsManage));
        group.MapPut("/customer-signup", UpdateCustomerSignupSettingsAsync)
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.BranchSettingsManage));

        group.MapPost("/tax/schemes", CreateTaxSchemeAsync)
            .WithName("CreateTaxScheme")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.TaxManage));

        group.MapPut("/tax/schemes/{id:long}", UpdateTaxSchemeAsync)
            .WithName("UpdateTaxScheme")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.TaxManage));

        group.MapPatch("/tax/schemes/{id:long}/status", ChangeTaxSchemeStatusAsync)
            .WithName("ChangeTaxSchemeStatus")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.TaxManage));

        group.MapPost("/tax/components", CreateTaxComponentAsync)
            .WithName("CreateTaxComponent")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.TaxManage));

        group.MapPut("/tax/components/{id:long}", UpdateTaxComponentAsync)
            .WithName("UpdateTaxComponent")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.TaxManage));

        group.MapPatch("/tax/components/{id:long}/status", ChangeTaxComponentStatusAsync)
            .WithName("ChangeTaxComponentStatus")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.TaxManage));

        group.MapPost("/tax/rates", CreateTaxRateAsync)
            .WithName("CreateTaxRate")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.TaxManage));

        group.MapPut("/tax/rates/{id:long}", UpdateTaxRateAsync)
            .WithName("UpdateTaxRate")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.TaxManage));

        group.MapPost("/notifications", CreateNotificationTemplateAsync)
            .WithName("CreateNotificationTemplate")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.NotificationTemplatesManage));

        group.MapPut("/notifications/{id:long}", UpdateNotificationTemplateAsync)
            .WithName("UpdateNotificationTemplate")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.NotificationTemplatesManage));

        group.MapPatch("/notifications/{id:long}/status", ChangeNotificationTemplateStatusAsync)
            .WithName("ChangeNotificationTemplateStatus")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", FoundationSettingsPermissionCodes.NotificationTemplatesManage));

        return endpoints;
    }

    private static Task<IResult> GetOverviewAsync(
        HttpContext context,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(await service.GetOverviewAsync(
            context.User.HasClaim("permission", FoundationSettingsPermissionCodes.TaxManage),
            context.User.HasClaim("permission", FoundationSettingsPermissionCodes.NotificationTemplatesManage),
            cancellationToken)));

    private static Task<IResult> UpdateBranchSettingsAsync(
        long branchId,
        UpdateBranchSettingsOverrideRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateBranchSettingsAsync(request.ToCommand(branchId), cancellationToken)));

    private static Task<IResult> UpdateBookingPolicyAsync(
        long branchId,
        UpdateBookingPolicySettingsRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateBookingPolicyAsync(
                request.ToCommand(branchId), cancellationToken)));

    private static Task<IResult> UpdateBranchFeaturesAsync(
        long branchId,
        UpdateBranchFeatureSettingsRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateBranchFeaturesAsync(request.ToCommand(branchId), cancellationToken)));

    private static Task<IResult> GetCustomerSignupSettingsAsync(
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
            Results.Ok(await service.GetCustomerSignupSettingsAsync(cancellationToken)));

    private static Task<IResult> UpdateCustomerSignupSettingsAsync(
        UpdateCustomerSignupSettingsRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
            Results.Ok(await service.UpdateCustomerSignupSettingsAsync(
                request.ToCommand(), cancellationToken)));

    private static Task<IResult> CreateTaxSchemeAsync(
        CreateTaxSchemeRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreateTaxSchemeAsync(request.ToCommand(), cancellationToken);
            return Results.Created($"/api/administration/foundation-settings/tax/schemes/{result.Id}", result);
        });

    private static Task<IResult> UpdateTaxSchemeAsync(
        long id,
        UpdateTaxSchemeRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateTaxSchemeAsync(request.ToCommand(id), cancellationToken)));

    private static Task<IResult> ChangeTaxSchemeStatusAsync(
        long id,
        ChangeAdministrationStatusRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.ChangeTaxSchemeStatusAsync(
                new ChangeTaxSchemeStatusCommand(id, request.IsActive, request.VersionNumber),
                cancellationToken)));

    private static Task<IResult> CreateTaxComponentAsync(
        CreateTaxComponentRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreateTaxComponentAsync(request.ToCommand(), cancellationToken);
            return Results.Created($"/api/administration/foundation-settings/tax/components/{result.Id}", result);
        });

    private static Task<IResult> UpdateTaxComponentAsync(
        long id,
        UpdateTaxComponentRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateTaxComponentAsync(request.ToCommand(id), cancellationToken)));

    private static Task<IResult> ChangeTaxComponentStatusAsync(
        long id,
        ChangeAdministrationStatusRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.ChangeTaxComponentStatusAsync(
                new ChangeTaxComponentStatusCommand(id, request.IsActive, request.VersionNumber),
                cancellationToken)));

    private static Task<IResult> CreateTaxRateAsync(
        CreateTaxRateRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreateTaxRateAsync(request.ToCommand(), cancellationToken);
            return Results.Created($"/api/administration/foundation-settings/tax/rates/{result.Id}", result);
        });

    private static Task<IResult> UpdateTaxRateAsync(
        long id,
        UpdateTaxRateRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateTaxRateAsync(request.ToCommand(id), cancellationToken)));

    private static Task<IResult> CreateNotificationTemplateAsync(
        CreateNotificationTemplateRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreateNotificationTemplateAsync(
                request.ToCommand(),
                cancellationToken);
            return Results.Created(
                $"/api/administration/foundation-settings/notifications/{result.Id}",
                result);
        });

    private static Task<IResult> UpdateNotificationTemplateAsync(
        long id,
        UpdateNotificationTemplateRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateNotificationTemplateAsync(request.ToCommand(id), cancellationToken)));

    private static Task<IResult> ChangeNotificationTemplateStatusAsync(
        long id,
        ChangeAdministrationStatusRequest request,
        IFoundationSettingsManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.ChangeNotificationTemplateStatusAsync(
                new ChangeNotificationTemplateStatusCommand(id, request.IsActive, request.VersionNumber),
                cancellationToken)));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (FoundationSettingsValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value,
                StringComparer.OrdinalIgnoreCase));
        }
        catch (FoundationSettingsNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Foundation settings record not found",
                detail: exception.Message);
        }
        catch (FoundationSettingsConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Foundation settings changed",
                detail: exception.Message);
        }
        catch (FoundationSettingsConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Foundation settings conflict",
                detail: exception.Message);
        }
        catch (FoundationSettingsAuthorizationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Foundation settings access denied",
                detail: exception.Message);
        }
        catch (FoundationSettingsAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
