using KaifacSalon.Application.Features.Customers;

namespace KaifacSalon.Api.Endpoints.Customers;

public static class CustomerManagementEndpoints
{
    public static IEndpointRouteBuilder MapCustomerManagementEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var customers = endpoints
            .MapGroup("/api/customers")
            .WithTags("Customers")
            .RequireAuthorization();

        customers.MapGet("/options", GetOptionsAsync)
            .WithName("GetCustomerOptions")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", CustomerPermissionCodes.View));

        customers.MapGet("/", GetCustomersAsync)
            .WithName("GetCustomers")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", CustomerPermissionCodes.View));

        customers.MapGet("/{id:guid}", GetCustomerAsync)
            .WithName("GetCustomer")
            .RequireAuthorization(policy =>
                policy.RequireClaim("permission", CustomerPermissionCodes.View));

        customers.MapPost("/", CreateCustomerAsync)
            .WithName("CreateCustomer")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", CustomerPermissionCodes.View);
                policy.RequireClaim("permission", CustomerPermissionCodes.Manage);
            });

        customers.MapPut("/{id:guid}", UpdateCustomerAsync)
            .WithName("UpdateCustomer")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", CustomerPermissionCodes.View);
                policy.RequireClaim("permission", CustomerPermissionCodes.Manage);
            });

        customers.MapPatch("/{id:guid}/status", ChangeCustomerStatusAsync)
            .WithName("ChangeCustomerStatus")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", CustomerPermissionCodes.View);
                policy.RequireClaim("permission", CustomerPermissionCodes.Manage);
            });

        return endpoints;
    }

    private static Task<IResult> GetOptionsAsync(
        ICustomerManagementService customerManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await customerManagementService.GetOptionsAsync(cancellationToken);
            return Results.Ok(CustomerOptionsResponse.FromResult(result));
        });

    private static Task<IResult> GetCustomersAsync(
        int? page,
        int? pageSize,
        bool? includeInactive,
        int? birthdayMonth,
        string? search,
        ICustomerManagementService customerManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await customerManagementService.GetCustomersAsync(
                page ?? 1,
                pageSize ?? 20,
                includeInactive ?? false,
                birthdayMonth,
                CustomerPhoneText.NormalizeSearchDigits(search),
                cancellationToken);

            return Results.Ok(CustomerListResponse.FromResult(result));
        });

    private static Task<IResult> GetCustomerAsync(
        Guid id,
        ICustomerManagementService customerManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await customerManagementService.GetCustomerAsync(
                id,
                cancellationToken);

            return Results.Ok(CustomerResponse.FromResult(result));
        });

    private static Task<IResult> CreateCustomerAsync(
        CreateCustomerRequest request,
        ICustomerManagementService customerManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await customerManagementService.CreateCustomerAsync(
                request.ToCommand(),
                cancellationToken);

            return Results.Json(
                CustomerResponse.FromResult(result),
                statusCode: StatusCodes.Status201Created);
        });

    private static Task<IResult> UpdateCustomerAsync(
        Guid id,
        UpdateCustomerRequest request,
        ICustomerManagementService customerManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await customerManagementService.UpdateCustomerAsync(
                request.ToCommand(id),
                cancellationToken);

            return Results.Ok(CustomerResponse.FromResult(result));
        });

    private static Task<IResult> ChangeCustomerStatusAsync(
        Guid id,
        ChangeCustomerStatusRequest request,
        ICustomerManagementService customerManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await customerManagementService.ChangeCustomerStatusAsync(
                new ChangeCustomerStatusCommand(
                    id,
                    request.IsActive,
                    request.VersionNumber),
                cancellationToken);

            return Results.Ok(CustomerResponse.FromResult(result));
        });

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (CustomerManagementValidationException exception)
        {
            return Results.ValidationProblem(
                exception.Errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase));
        }
        catch (CustomerManagementNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Customer not found",
                detail: exception.Message);
        }
        catch (CustomerManagementConcurrencyException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Customer changed",
                detail: exception.Message);
        }
        catch (CustomerManagementConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Customer management conflict",
                detail: exception.Message);
        }
        catch (CustomerManagementAuthenticationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: exception.Message);
        }
    }
}
