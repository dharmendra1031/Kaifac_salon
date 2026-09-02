using Salon.Application.Features.EmployeeOperations;

namespace Salon.Api.Endpoints.EmployeeOperations;

public static class CommissionEndpoints
{
    public static IEndpointRouteBuilder MapCommissionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/commissions")
            .WithTags("Commissions")
            .RequireAuthorization();
        group
            .MapGet(
                "/options",
                (ICommissionManagementService s, CancellationToken t) =>
                    Execute(async () => Results.Ok(await s.GetOptionsAsync(t)))
            )
            .RequireAuthorization(p =>
                p.RequireClaim("permission", CommissionPermissionCodes.View)
            );
        group
            .MapGet(
                "/rules",
                (bool? includeInactive, ICommissionManagementService s, CancellationToken t) =>
                    Execute(async () =>
                        Results.Ok(await s.GetRulesAsync(includeInactive ?? false, t))
                    )
            )
            .RequireAuthorization(p =>
                p.RequireClaim("permission", CommissionPermissionCodes.View)
            );
        group
            .MapPost(
                "/rules",
                (
                    SaveCommissionRuleRequest r,
                    ICommissionManagementService s,
                    CancellationToken t
                ) =>
                    Execute(async () =>
                        Results.Json(await s.SaveRuleAsync(null, r.ToCommand(), t), statusCode: 201)
                    )
            )
            .RequireAuthorization(Manage);
        group
            .MapPut(
                "/rules/{id:long}",
                (
                    long id,
                    SaveCommissionRuleRequest r,
                    ICommissionManagementService s,
                    CancellationToken t
                ) => Execute(async () => Results.Ok(await s.SaveRuleAsync(id, r.ToCommand(), t)))
            )
            .RequireAuthorization(Manage);
        group
            .MapPatch(
                "/rules/{id:long}/status",
                (
                    long id,
                    ChangeCommissionRuleStatusRequest r,
                    ICommissionManagementService s,
                    CancellationToken t
                ) =>
                    Execute(async () =>
                        Results.Ok(
                            await s.ChangeRuleStatusAsync(id, r.IsActive, r.VersionNumber, t)
                        )
                    )
            )
            .RequireAuthorization(Manage);
        group
            .MapGet(
                "/earnings",
                (
                    long? branchId,
                    long? employeeId,
                    DateOnly from,
                    DateOnly to,
                    ICommissionManagementService s,
                    CancellationToken t
                ) =>
                    Execute(async () =>
                        Results.Ok(await s.GetEarningsAsync(branchId, employeeId, from, to, t))
                    )
            )
            .RequireAuthorization(p =>
                p.RequireClaim("permission", CommissionPermissionCodes.View)
            );
        group
            .MapPost(
                "/generate",
                (
                    GenerateCommissionRequest r,
                    ICommissionManagementService s,
                    CancellationToken t
                ) =>
                    Execute(async () =>
                        Results.Ok(await s.GenerateAsync(r.BranchId, r.From, r.To, t))
                    )
            )
            .RequireAuthorization(Manage);
        group
            .MapPost(
                "/earnings/{id:long}/reverse",
                (
                    long id,
                    ReverseCommissionRequest r,
                    ICommissionManagementService s,
                    CancellationToken t
                ) => Execute(async () => Results.Ok(await s.ReverseAsync(id, r.Reason, t)))
            )
            .RequireAuthorization(Manage);
        return endpoints;
    }

    private static void Manage(Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder p)
    {
        p.RequireClaim("permission", CommissionPermissionCodes.View);
        p.RequireClaim("permission", CommissionPermissionCodes.Manage);
    }

    private static async Task<IResult> Execute(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (CommissionValidationException e)
        {
            return Results.Problem(
                statusCode: 400,
                title: "Commission validation failed",
                detail: e.Message
            );
        }
        catch (CommissionNotFoundException e)
        {
            return Results.Problem(
                statusCode: 404,
                title: "Commission record not found",
                detail: e.Message
            );
        }
        catch (AttendanceNotFoundException e)
        {
            return Results.Problem(
                statusCode: 404,
                title: "Commission record not found",
                detail: e.Message
            );
        }
        catch (AttendanceAuthenticationException e)
        {
            return Results.Problem(
                statusCode: 401,
                title: "Authentication required",
                detail: e.Message
            );
        }
        catch (CommissionConflictException e)
        {
            return Results.Problem(
                statusCode: 409,
                title: "Commission conflict",
                detail: e.Message
            );
        }
    }
}

public sealed record SaveCommissionRuleRequest(
    long? BranchId,
    long? EmployeeId,
    long? ServiceId,
    long? ProductId,
    string Code,
    string Name,
    string AppliesTo,
    string CalculationMethod,
    string Basis,
    decimal Value,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    long? VersionNumber
)
{
    public SaveCommissionRuleCommand ToCommand() =>
        new(
            BranchId,
            EmployeeId,
            ServiceId,
            ProductId,
            Code,
            Name,
            AppliesTo,
            CalculationMethod,
            Basis,
            Value,
            EffectiveFrom,
            EffectiveTo,
            Priority,
            VersionNumber
        );
}

public sealed record ChangeCommissionRuleStatusRequest(bool IsActive, long VersionNumber);

public sealed record GenerateCommissionRequest(long BranchId, DateOnly From, DateOnly To);

public sealed record ReverseCommissionRequest(string Reason);
