using Salon.Application.Features.CustomerApp;
using Microsoft.AspNetCore.Mvc;
using Salon.Api.Endpoints.Authentication;
using Salon.Application.Features.Customers;

namespace Salon.Api.Endpoints.CustomerApp;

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

        endpoints.MapGet("/api/customer-app/signup/options", GetSignupOptionsAsync)
            .WithTags("Customer App").AllowAnonymous().RequireRateLimiting("public-catalog");
        endpoints.MapPost("/api/customer-app/signup/otp/request", RequestSignupOtpAsync)
            .WithTags("Customer App").AllowAnonymous().RequireRateLimiting("authentication");
        endpoints.MapPost("/api/customer-app/signup/otp/verify", VerifySignupOtpAsync)
            .WithTags("Customer App").AllowAnonymous().RequireRateLimiting("authentication");
        endpoints.MapPost("/api/customer-app/signup/complete", CompleteSignupAsync)
            .WithTags("Customer App").AllowAnonymous().RequireRateLimiting("authentication");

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

    private static async Task<IResult> GetSignupOptionsAsync(
        string? salonCode, ICustomerSignupService service, CancellationToken token) =>
        await ExecuteSignupAsync(async () => Results.Ok(await service.GetOptionsAsync(salonCode, token)));

    private static async Task<IResult> RequestSignupOtpAsync(
        RequestCustomerSignupOtpRequest request,
        IWebHostEnvironment environment,
        ICustomerSignupService service,
        CancellationToken token) => await ExecuteSignupAsync(async () =>
        {
            var result = await service.RequestOtpAsync(new(request.SalonCode, request.Mobile), token);
            return Results.Accepted(value: new
            {
                result.ChallengeId,
                result.ExpiresAtUtc,
                result.ResendAvailableAtUtc,
                testCode = environment.IsDevelopment() ? result.TestCode : null
            });
        });

    private static async Task<IResult> VerifySignupOtpAsync(
        VerifyCustomerSignupOtpRequest request, ICustomerSignupService service, CancellationToken token) =>
        await ExecuteSignupAsync(async () => Results.Ok(await service.VerifyOtpAsync(
            new(request.ChallengeId, request.Code), token)));

    private static async Task<IResult> CompleteSignupAsync(
        CompleteCustomerSignupRequest request,
        HttpResponse response,
        ICustomerSignupService service,
        CancellationToken token)
    {
        response.Headers.CacheControl = "no-store";
        return await ExecuteSignupAsync(async () => Results.Ok(LoginResponse.FromResult(
            await service.CompleteAsync(request.ToCommand(), token))));
    }

    private static async Task<IResult> ExecuteSignupAsync(Func<Task<IResult>> action)
    {
        try { return await action(); }
        catch (CustomerSignupValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors.ToDictionary(
                pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
        }
        catch (CustomerSignupCredentialException exception)
        {
            return Results.Problem(statusCode: 401, title: "Invalid verification code", detail: exception.Message);
        }
        catch (CustomerSignupUnavailableException exception)
        {
            return Results.Problem(statusCode: 409, title: "Customer signup unavailable", detail: exception.Message);
        }
    }
}

public sealed record ActivateCustomerAccountRequest(string ActivationCode, string Password);

public sealed record RequestCustomerSignupOtpRequest(string SalonCode, string Mobile);
public sealed record VerifyCustomerSignupOtpRequest(Guid ChallengeId, string Code);
public sealed record CompleteCustomerSignupRequest(
    Guid ChallengeId,
    string RegistrationToken,
    string Password,
    string? FullName,
    string? WhatsApp,
    string? Email,
    string? Gender,
    DateOnly? DateOfBirth,
    string? PreferredLanguageCode)
{
    public CompleteCustomerSignupCommand ToCommand() => new(
        ChallengeId, RegistrationToken, Password, FullName, WhatsApp, Email,
        Gender, DateOfBirth, PreferredLanguageCode);
}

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
