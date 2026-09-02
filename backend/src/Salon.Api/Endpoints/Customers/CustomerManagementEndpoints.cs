using Salon.Application.Features.Customers;
using Salon.Application.Features.CustomerApp;
using Salon.Application.Features.Pos;

namespace Salon.Api.Endpoints.Customers;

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
            .RequireAuthorization(policy => policy.RequireAssertion(context =>
                context.User.HasClaim("permission", CustomerPermissionCodes.View) ||
                context.User.HasClaim("permission", PosPermissionCodes.View)));

        customers.MapGet("/{id:long}", GetCustomerAsync)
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

        customers.MapPut("/{id:long}", UpdateCustomerAsync)
            .WithName("UpdateCustomer")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", CustomerPermissionCodes.View);
                policy.RequireClaim("permission", CustomerPermissionCodes.Manage);
            });

        customers.MapPatch("/{id:long}/status", ChangeCustomerStatusAsync)
            .WithName("ChangeCustomerStatus")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", CustomerPermissionCodes.View);
                policy.RequireClaim("permission", CustomerPermissionCodes.Manage);
            });

        customers.MapPost("/{id:long}/app-activation", IssueAppActivationAsync)
            .WithName("IssueCustomerAppActivation")
            .RequireAuthorization(policy =>
            {
                policy.RequireClaim("permission", CustomerPermissionCodes.View);
                policy.RequireClaim("permission", CustomerPermissionCodes.Manage);
            });

        return endpoints;
    }

    private static Task<IResult> IssueAppActivationAsync(
        long id,
        ICustomerActivationService activationService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await activationService.IssueAsync(
                new IssueCustomerActivationCommand(id), cancellationToken);
            return Results.Ok(new CustomerAppActivationResponse(
                result.CustomerId,
                result.CustomerName,
                result.ActivationCode,
                result.ExpiresAtUtc));
        });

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
        HttpContext httpContext,
        ICustomerManagementService customerManagementService,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var hasCustomerDirectoryPermission = httpContext.User.HasClaim(
                "permission",
                CustomerPermissionCodes.View);

            // POS-only cashier ko customer search milta hai, lekin Admin directory ke inactive/filter controls nahi.
            var result = await customerManagementService.GetCustomersAsync(
                page ?? 1,
                hasCustomerDirectoryPermission ? pageSize ?? 20 : Math.Min(pageSize ?? 10, 30),
                hasCustomerDirectoryPermission && (includeInactive ?? false),
                hasCustomerDirectoryPermission ? birthdayMonth : null,
                search,
                cancellationToken);

            return Results.Ok(CustomerListResponse.FromResult(result));
        });

    private static Task<IResult> GetCustomerAsync(
        long id,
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
            var response = CustomerResponse.FromResult(result);

            return Results.Created($"/api/customers/{result.Id}", response);
        });

    private static Task<IResult> UpdateCustomerAsync(
        long id,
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
        long id,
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
        catch (CustomerActivationValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (CustomerActivationNotFoundException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Customer not found", detail: exception.Message);
        }
        catch (CustomerActivationConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Customer activation conflict", detail: exception.Message);
        }
        catch (CustomerActivationAuthenticationException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required", detail: exception.Message);
        }
    }
}
