using KaifacSalon.Application.Features.Administration;

namespace KaifacSalon.Api.Endpoints.Administration;

public static class AdministrationEndpoints
{
    public static IEndpointRouteBuilder MapAdministrationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/administration")
            .WithTags("Administration")
            .RequireAuthorization();

        group.MapGet("/overview", GetOverviewAsync)
            .WithName("GetAdministrationOverview")
            .RequireAuthorization(RequireAdministrationConsoleAccess);

        group.MapPost("/branches", CreateBranchAsync)
            .WithName("CreateAdministrationBranch")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AdministrationPermissionCodes.BranchesView);
                policy.RequireClaim("permission", AdministrationPermissionCodes.BranchesManage);
            });

        group.MapPut("/branches/{id:guid}", UpdateBranchAsync)
            .WithName("UpdateAdministrationBranch")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AdministrationPermissionCodes.BranchesView);
                policy.RequireClaim("permission", AdministrationPermissionCodes.BranchesManage);
            });

        group.MapPatch("/branches/{id:guid}/status", ChangeBranchStatusAsync)
            .WithName("ChangeAdministrationBranchStatus")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AdministrationPermissionCodes.BranchesView);
                policy.RequireClaim("permission", AdministrationPermissionCodes.BranchesManage);
            });

        group.MapPost("/roles", CreateRoleAsync)
            .WithName("CreateAdministrationRole")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AdministrationPermissionCodes.RolesManage));

        group.MapPut("/roles/{id:guid}", UpdateRoleAsync)
            .WithName("UpdateAdministrationRole")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AdministrationPermissionCodes.RolesManage));

        group.MapPatch("/roles/{id:guid}/status", ChangeRoleStatusAsync)
            .WithName("ChangeAdministrationRoleStatus")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AdministrationPermissionCodes.RolesManage));

        group.MapPost("/users", CreateUserAsync)
            .WithName("CreateAdministrationUser")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AdministrationPermissionCodes.UsersView);
                policy.RequireClaim("permission", AdministrationPermissionCodes.UsersManage);
            });

        group.MapPut("/users/{id:guid}", UpdateUserAsync)
            .WithName("UpdateAdministrationUser")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AdministrationPermissionCodes.UsersView);
                policy.RequireClaim("permission", AdministrationPermissionCodes.UsersManage);
            });

        group.MapPatch("/users/{id:guid}/status", ChangeUserStatusAsync)
            .WithName("ChangeAdministrationUserStatus")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AdministrationPermissionCodes.UsersView);
                policy.RequireClaim("permission", AdministrationPermissionCodes.UsersManage);
            });

        group.MapPut("/settings/salon", UpdateSalonSettingsAsync)
            .WithName("UpdateAdministrationSalonSettings")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", AdministrationPermissionCodes.CurrencyManage);
                policy.RequireClaim("permission", AdministrationPermissionCodes.TaxManage);
                policy.RequireClaim("permission", AdministrationPermissionCodes.LanguagesManage);
                policy.RequireClaim("permission", AdministrationPermissionCodes.BranchSettingsManage);
            });

        group.MapPut("/settings/languages", UpdateLanguagesAsync)
            .WithName("UpdateAdministrationLanguages")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AdministrationPermissionCodes.LanguagesManage));

        group.MapPut("/settings/payment-methods", UpdatePaymentMethodsAsync)
            .WithName("UpdateAdministrationPaymentMethods")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", AdministrationPermissionCodes.PaymentsManage));

        return endpoints;
    }

    private static void RequireAdministrationConsoleAccess(
        Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder policy)
    {
        policy.RequireClaim("permission", AdministrationPermissionCodes.UsersView);
        policy.RequireClaim("permission", AdministrationPermissionCodes.UsersManage);
        policy.RequireClaim("permission", AdministrationPermissionCodes.RolesManage);
        policy.RequireClaim("permission", AdministrationPermissionCodes.BranchesView);
        policy.RequireClaim("permission", AdministrationPermissionCodes.BranchesManage);
        policy.RequireClaim("permission", AdministrationPermissionCodes.CurrencyManage);
        policy.RequireClaim("permission", AdministrationPermissionCodes.TaxManage);
        policy.RequireClaim("permission", AdministrationPermissionCodes.PaymentsManage);
        policy.RequireClaim("permission", AdministrationPermissionCodes.LanguagesManage);
        policy.RequireClaim("permission", AdministrationPermissionCodes.BranchSettingsManage);
        policy.RequireClaim("permission", FoundationSettingsPermissionCodes.NotificationTemplatesManage);
    }

    private static Task<IResult> GetOverviewAsync(
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(await service.GetOverviewAsync(cancellationToken)));

    private static Task<IResult> CreateBranchAsync(
        CreateAdministrationBranchRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreateBranchAsync(request.ToCommand(), cancellationToken);
            return Results.Created($"/api/administration/branches/{result.Id}", result);
        });

    private static Task<IResult> UpdateBranchAsync(
        Guid id,
        UpdateAdministrationBranchRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateBranchAsync(request.ToCommand(id), cancellationToken)));

    private static Task<IResult> ChangeBranchStatusAsync(
        Guid id,
        ChangeAdministrationStatusRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.ChangeBranchStatusAsync(
                new ChangeAdministrationBranchStatusCommand(id, request.IsActive, request.VersionNumber),
                cancellationToken)));

    private static Task<IResult> CreateRoleAsync(
        CreateAdministrationRoleRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreateRoleAsync(request.ToCommand(), cancellationToken);
            return Results.Created($"/api/administration/roles/{result.Id}", result);
        });

    private static Task<IResult> UpdateRoleAsync(
        Guid id,
        UpdateAdministrationRoleRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateRoleAsync(request.ToCommand(id), cancellationToken)));

    private static Task<IResult> ChangeRoleStatusAsync(
        Guid id,
        ChangeAdministrationStatusRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.ChangeRoleStatusAsync(
                new ChangeAdministrationRoleStatusCommand(id, request.IsActive, request.VersionNumber),
                cancellationToken)));

    private static Task<IResult> CreateUserAsync(
        CreateAdministrationUserRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await service.CreateUserAsync(request.ToCommand(), cancellationToken);
            return Results.Created($"/api/administration/users/{result.Id}", result);
        });

    private static Task<IResult> UpdateUserAsync(
        Guid id,
        UpdateAdministrationUserRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateUserAsync(request.ToCommand(id), cancellationToken)));

    private static Task<IResult> ChangeUserStatusAsync(
        Guid id,
        ChangeAdministrationStatusRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.ChangeUserStatusAsync(
                new ChangeAdministrationUserStatusCommand(id, request.IsActive, request.VersionNumber),
                cancellationToken)));

    private static Task<IResult> UpdateSalonSettingsAsync(
        UpdateAdministrationSalonSettingsRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateSalonSettingsAsync(request.ToCommand(), cancellationToken)));

    private static Task<IResult> UpdateLanguagesAsync(
        UpdateAdministrationLanguagesRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdateLanguagesAsync(request.ToCommand(), cancellationToken)));

    private static Task<IResult> UpdatePaymentMethodsAsync(
        UpdateAdministrationPaymentMethodsRequest request,
        IAdministrationManagementService service,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () => Results.Ok(
            await service.UpdatePaymentMethodsAsync(request.ToCommand(), cancellationToken)));

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (AdministrationValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value,
                StringComparer.OrdinalIgnoreCase));
        }
        catch (AdministrationNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Administration record not found",
                detail: exception.Message);
        }
        catch (AdministrationConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Administration record changed",
                detail: exception.Message);
        }
        catch (AdministrationConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Administration conflict",
                detail: exception.Message);
        }
        catch (AdministrationAuthorizationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Administration access denied",
                detail: exception.Message);
        }
        catch (AdministrationAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
