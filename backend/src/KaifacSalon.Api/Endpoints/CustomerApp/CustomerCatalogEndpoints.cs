using KaifacSalon.Application.Features.CustomerApp;
using Microsoft.AspNetCore.Mvc;
using KaifacSalon.Api.Endpoints.Authentication;
using KaifacSalon.Application.Features.Customers;

namespace KaifacSalon.Api.Endpoints.CustomerApp;

public static class CustomerCatalogEndpoints
{
    public static IEndpointRouteBuilder MapCustomerCatalogEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/customer-app/catalog", GetCatalogAsync)
            .WithTags("Customer App")
            .WithName("GetCustomerAppCatalog")
            .AllowAnonymous()
            .RequireRateLimiting("public-catalog");

        endpoints.MapPost("/api/customer-app/activate", ActivateAsync)
            .WithTags("Customer App")
            .WithName("ActivateCustomerAppAccount")
            .AllowAnonymous()
            .RequireRateLimiting("authentication");

        endpoints.MapGet("/api/customer-app/profile", GetProfileAsync)
            .WithTags("Customer App")
            .WithName("GetCustomerAppProfile")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));

        endpoints.MapPut("/api/customer-app/profile", UpdateProfileAsync)
            .WithTags("Customer App")
            .WithName("UpdateCustomerAppProfile")
            .RequireAuthorization(policy => policy.RequireClaim("user_type", "CUSTOMER"));

        return endpoints;
    }

    private static async Task<IResult> GetProfileAsync(
        ICustomerProfileService service,
        CancellationToken cancellationToken)
    {
        try
        {
            return Results.Ok(await service.GetAsync(cancellationToken));
        }
        catch (CustomerProfileUnavailableException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden,
                title: "Customer profile unavailable", detail: exception.Message);
        }
    }

    private static async Task<IResult> UpdateProfileAsync(
        UpdateCustomerProfileRequest request,
        ICustomerProfileService service,
        CancellationToken cancellationToken)
    {
        try
        {
            return Results.Ok(await service.UpdateAsync(request.ToCommand(), cancellationToken));
        }
        catch (CustomerManagementValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (CustomerManagementConcurrencyException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Customer profile changed", detail: exception.Message);
        }
        catch (CustomerManagementConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Customer profile conflict", detail: exception.Message);
        }
        catch (CustomerProfileConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Customer profile conflict", detail: exception.Message);
        }
        catch (CustomerProfileUnavailableException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden,
                title: "Customer profile unavailable", detail: exception.Message);
        }
    }

    private static async Task<IResult> GetCatalogAsync(
        Guid? branchId,
        ICustomerCatalogService service,
        CancellationToken cancellationToken)
    {
        try
        {
            return Results.Ok(await service.GetAsync(branchId, cancellationToken));
        }
        catch (CustomerCatalogNotFoundException exception)
        {
            return Results.NotFound(new ProblemDetails
            {
                Title = "Customer catalog unavailable",
                Detail = exception.Message,
                Status = StatusCodes.Status404NotFound,
            });
        }
    }

    private static async Task<IResult> ActivateAsync(
        ActivateCustomerAccountRequest request,
        HttpResponse response,
        ICustomerActivationService service,
        CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "no-store";
        response.Headers.Pragma = "no-cache";
        try
        {
            var result = await service.ActivateAsync(
                new ActivateCustomerAccountCommand(request.ActivationCode, request.Password),
                cancellationToken);
            return Results.Ok(LoginResponse.FromResult(result));
        }
        catch (CustomerActivationValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (CustomerActivationNotFoundException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Invalid activation code", detail: exception.Message);
        }
        catch (CustomerActivationConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Customer activation unavailable", detail: exception.Message);
        }
    }
}

public sealed record ActivateCustomerAccountRequest(string ActivationCode, string Password);

public sealed record UpdateCustomerProfileRequest(
    string FullName,
    string? Email,
    string? Gender,
    DateOnly? DateOfBirth,
    string? PreferredLanguageCode,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    long VersionNumber)
{
    public UpdateCustomerProfileCommand ToCommand() => new(
        FullName, Email, Gender, DateOfBirth, PreferredLanguageCode,
        AddressLine1, AddressLine2, Locality, AdministrativeArea,
        PostalCode, VersionNumber);
}
