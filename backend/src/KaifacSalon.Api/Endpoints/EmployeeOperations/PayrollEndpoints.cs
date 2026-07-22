using KaifacSalon.Application.Features.EmployeeOperations;

namespace KaifacSalon.Api.Endpoints.EmployeeOperations;

public static class PayrollEndpoints
{
    public static IEndpointRouteBuilder MapPayrollEndpoints(this IEndpointRouteBuilder e)
    {
        var g = e.MapGroup("/api/payroll").WithTags("Payroll").RequireAuthorization();
        g.MapGet(
                "/periods",
                (IPayrollManagementService s, CancellationToken t) =>
                    Run(async () => Results.Ok(await s.GetPeriodsAsync(t)))
            )
            .RequireAuthorization(p => p.RequireClaim("permission", PayrollPermissionCodes.View));
        g.MapGet(
                "/periods/{id:guid}",
                (Guid id, IPayrollManagementService s, CancellationToken t) =>
                    Run(async () => Results.Ok(await s.GetPeriodAsync(id, t)))
            )
            .RequireAuthorization(p => p.RequireClaim("permission", PayrollPermissionCodes.View));
        g.MapPost(
                "/periods",
                (CreatePayrollPeriodRequest r, IPayrollManagementService s, CancellationToken t) =>
                    Run(async () =>
                        Results.Json(
                            await s.CreatePeriodAsync(r.StartDate, r.EndDate, r.Notes, t),
                            statusCode: 201
                        )
                    )
            )
            .RequireAuthorization(Manage);
        g.MapPost(
                "/periods/{id:guid}/recalculate",
                (Guid id, IPayrollManagementService s, CancellationToken t) =>
                    Run(async () => Results.Ok(await s.RecalculateAsync(id, t)))
            )
            .RequireAuthorization(Manage);
        g.MapPut(
                "/periods/{periodId:guid}/entries/{entryId:guid}",
                (
                    Guid periodId,
                    Guid entryId,
                    UpdatePayrollEntryRequest r,
                    IPayrollManagementService s,
                    CancellationToken t
                ) =>
                    Run(async () =>
                        Results.Ok(
                            await s.UpdateEntryAsync(
                                periodId,
                                entryId,
                                new(
                                    r.BaseSalaryAmount,
                                    r.AttendanceDeductionAmount,
                                    r.AdjustmentAmount,
                                    r.Notes,
                                    r.VersionNumber
                                ),
                                t
                            )
                        )
                    )
            )
            .RequireAuthorization(Manage);
        g.MapPost(
                "/periods/{id:guid}/approve",
                (Guid id, VersionRequest r, IPayrollManagementService s, CancellationToken t) =>
                    Run(async () => Results.Ok(await s.ApproveAsync(id, r.VersionNumber, t)))
            )
            .RequireAuthorization(Approve);
        g.MapPost(
                "/periods/{id:guid}/pay",
                (Guid id, PayPayrollRequest r, IPayrollManagementService s, CancellationToken t) =>
                    Run(async () =>
                        Results.Ok(await s.PayAsync(id, r.PaymentReference, r.VersionNumber, t))
                    )
            )
            .RequireAuthorization(Approve);
        g.MapPost(
                "/periods/{id:guid}/cancel",
                (Guid id, VersionRequest r, IPayrollManagementService s, CancellationToken t) =>
                    Run(async () => Results.Ok(await s.CancelAsync(id, r.VersionNumber, t)))
            )
            .RequireAuthorization(Manage);
        return e;
    }

    private static void Manage(Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder p)
    {
        p.RequireClaim("permission", PayrollPermissionCodes.View);
        p.RequireClaim("permission", PayrollPermissionCodes.Manage);
    }

    private static void Approve(Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder p)
    {
        p.RequireClaim("permission", PayrollPermissionCodes.View);
        p.RequireClaim("permission", PayrollPermissionCodes.Approve);
    }

    private static async Task<IResult> Run(Func<Task<IResult>> a)
    {
        try
        {
            return await a();
        }
        catch (PayrollValidationException x)
        {
            return Results.Problem(
                statusCode: 400,
                title: "Payroll validation failed",
                detail: x.Message
            );
        }
        catch (PayrollNotFoundException x)
        {
            return Results.Problem(
                statusCode: 404,
                title: "Payroll record not found",
                detail: x.Message
            );
        }
        catch (PayrollConflictException x)
        {
            return Results.Problem(statusCode: 409, title: "Payroll conflict", detail: x.Message);
        }
    }
}

public sealed record CreatePayrollPeriodRequest(
    DateOnly StartDate,
    DateOnly EndDate,
    string? Notes
);

public sealed record UpdatePayrollEntryRequest(
    decimal BaseSalaryAmount,
    decimal AttendanceDeductionAmount,
    decimal AdjustmentAmount,
    string? Notes,
    long VersionNumber
);

public sealed record VersionRequest(long VersionNumber);

public sealed record PayPayrollRequest(string PaymentReference, long VersionNumber);
