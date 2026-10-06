using System.Data;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Pos;

public sealed class PosCashRegisterService(
    SalonDbContext dbContext,
    PosAccessService accessService,
    PosBranchRuntimeResolver runtimeResolver) : IPosCashRegisterService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly PosAccessService _accessService = accessService;
    private readonly PosBranchRuntimeResolver _runtimeResolver = runtimeResolver;

    public async Task<CashRegisterSessionResult?> GetCurrentAsync(
        long branchId,
        CancellationToken token = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, token);
        PosAccessService.EnsureReadable(access, branchId);
        var session = await _dbContext.CashRegisterSessions.AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == branchId &&
                item.CashierUserId == scope.UserId &&
                item.Status == CashRegisterStatuses.Open,
                token);
        return session is null ? null : Map(session);
    }

    public async Task<IReadOnlyCollection<PendingCashRegisterVarianceResult>> GetPendingVariancesAsync(
        long branchId,
        CancellationToken token = default)
    {
        var scope = await RequireAccessAsync(branchId, requireManager: true, token);
        return await (
            from item in _dbContext.CashRegisterSessions.AsNoTracking()
            join cashier in _dbContext.Set<AppUser>().AsNoTracking()
                on new { item.CashierUserId, item.SalonId }
                equals new { CashierUserId = cashier.Id, cashier.SalonId }
            where item.SalonId == scope.SalonId &&
                  item.BranchId == branchId &&
                  item.Status == CashRegisterStatuses.Closed &&
                  item.ApprovalStatus == CashRegisterApprovalStatuses.Pending &&
                  item.CashierUserId != scope.UserId
            orderby item.ClosedAtUtc, item.Id
            select new PendingCashRegisterVarianceResult(
                item.Id,
                item.BranchId,
                item.CashierUserId,
                cashier.FullName,
                item.BusinessDate,
                item.OpenedAtUtc,
                item.ClosedAtUtc!.Value,
                item.ExpectedCashAmount!.Value,
                item.DeclaredCashAmount!.Value,
                item.VarianceAmount!.Value))
            .ToArrayAsync(token);
    }

    public Task<CashRegisterSessionResult> OpenAsync(
        OpenCashRegisterCommand command,
        CancellationToken token = default)
    {
        if (command.OpeningFloatAmount < 0)
        {
            throw new PosValidationException(new Dictionary<string, string[]>
            {
                ["openingFloatAmount"] = ["Opening float cannot be negative."]
            });
        }

        return ExecuteSerializableAsync(async () =>
        {
            var scope = await RequireAccessAsync(command.BranchId, requireManager: false, token);
            var runtime = await _runtimeResolver.ResolveAsync(scope.SalonId, command.BranchId, token);
            if (!runtime.Features.CashRegisterRequired)
                throw new PosConflictException("Cash registers are disabled for this branch.");
            EnsureCurrencyPrecision(
                command.OpeningFloatAmount,
                runtime,
                "openingFloatAmount",
                "Opening float");

            if (await _dbContext.CashRegisterSessions.AnyAsync(item =>
                    item.SalonId == scope.SalonId &&
                    item.BranchId == command.BranchId &&
                    item.CashierUserId == scope.UserId &&
                    item.Status == CashRegisterStatuses.Open,
                    token))
            {
                throw new PosConflictException(
                    "This cashier already has an open register for the branch.");
            }

            var session = new CashRegisterSession
            {
                SalonId = scope.SalonId,
                BranchId = command.BranchId,
                CashierUserId = scope.UserId,
                BusinessDate = runtime.TodayLocalDate,
                OpenedAtUtc = DateTime.UtcNow,
                OpeningFloatAmount = command.OpeningFloatAmount,
                CreatedByUserId = scope.UserId
            };
            _dbContext.CashRegisterSessions.Add(session);
            await _dbContext.SaveChangesAsync(token);
            return Map(session);
        }, token);
    }

    public Task<CashRegisterSessionResult> CloseAsync(
        CloseCashRegisterCommand command,
        CancellationToken token = default)
    {
        if (command.DeclaredCashAmount < 0)
        {
            throw new PosValidationException(new Dictionary<string, string[]>
            {
                ["declaredCashAmount"] = ["Declared cash cannot be negative."]
            });
        }

        return ExecuteSerializableAsync(async () =>
        {
            var scope = await RequireAccessAsync(command.BranchId, requireManager: false, token);
            var runtime = await _runtimeResolver.ResolveAsync(scope.SalonId, command.BranchId, token);
            EnsureCurrencyPrecision(
                command.DeclaredCashAmount,
                runtime,
                "declaredCashAmount",
                "Declared cash");

            var session = await _dbContext.CashRegisterSessions.SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == command.BranchId &&
                item.CashierUserId == scope.UserId &&
                item.Status == CashRegisterStatuses.Open,
                token)
                ?? throw new PosConflictException(
                    "No open register was found for this cashier and branch.");

            var closedAtUtc = DateTime.UtcNow;
            var cash = await _dbContext.InvoicePayments.AsNoTracking()
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.BranchId == command.BranchId &&
                    item.CreatedByUserId == scope.UserId &&
                    item.CreatedAtUtc >= session.OpenedAtUtc &&
                    item.CreatedAtUtc <= closedAtUtc &&
                    item.Status == InvoicePaymentStatuses.Succeeded &&
                    item.MethodCodeSnapshot == "CASH")
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    Received = group
                        .Where(item => item.Direction == InvoicePaymentDirections.Payment)
                        .Sum(item => item.CashTenderedAmount ?? item.Amount),
                    Change = group
                        .Where(item => item.Direction == InvoicePaymentDirections.Payment)
                        .Sum(item => item.CashChangeReturnedAmount ?? 0),
                    Refunds = group
                        .Where(item => item.Direction == InvoicePaymentDirections.Refund)
                        .Sum(item => item.Amount)
                })
                .SingleOrDefaultAsync(token);

            var received = cash?.Received ?? 0;
            var change = cash?.Change ?? 0;
            var refunds = cash?.Refunds ?? 0;
            var expected = PosMoney.Currency(
                session.OpeningFloatAmount + received - change - refunds,
                runtime);
            var variance = PosMoney.Currency(command.DeclaredCashAmount - expected, runtime);

            session.Status = CashRegisterStatuses.Closed;
            session.ClosedAtUtc = closedAtUtc;
            session.CashReceivedAmount = received;
            session.CashChangeAmount = change;
            session.CashRefundAmount = refunds;
            session.ExpectedCashAmount = expected;
            session.DeclaredCashAmount = command.DeclaredCashAmount;
            session.VarianceAmount = variance;
            session.ApprovalStatus = variance == 0
                ? CashRegisterApprovalStatuses.NotRequired
                : CashRegisterApprovalStatuses.Pending;
            session.UpdatedByUserId = scope.UserId;

            // SalonDbContext modified entities ka UpdatedAtUtc aur VersionNumber centrally
            // maintain karta hai. Manual increment se har close par version +2 ho raha tha.
            await _dbContext.SaveChangesAsync(token);
            return Map(session);
        }, token);
    }

    public Task<CashRegisterSessionResult> ApproveVarianceAsync(
        ApproveCashRegisterVarianceCommand command,
        CancellationToken token = default)
    {
        var reason = command.Reason?.Trim() ?? string.Empty;
        if (reason.Length is < 1 or > 500)
        {
            throw new PosValidationException(new Dictionary<string, string[]>
            {
                ["reason"] = ["Approval reason is required and must not exceed 500 characters."]
            });
        }

        return ExecuteSerializableAsync(async () =>
        {
            var scope = _accessService.GetScope();
            var session = await _dbContext.CashRegisterSessions.SingleOrDefaultAsync(item =>
                item.Id == command.SessionId && item.SalonId == scope.SalonId,
                token)
                ?? throw new PosNotFoundException("Register session was not found.");

            await RequireAccessAsync(session.BranchId, requireManager: true, token);
            if (session.ApprovalStatus != CashRegisterApprovalStatuses.Pending)
            {
                throw new PosConflictException(
                    "This register variance is not awaiting approval.");
            }
            if (session.CashierUserId == scope.UserId)
            {
                throw new PosConflictException(
                    "A cashier cannot approve their own register variance.");
            }

            session.ApprovalStatus = CashRegisterApprovalStatuses.Approved;
            session.ApprovedByUserId = scope.UserId;
            session.ApprovedAtUtc = DateTime.UtcNow;
            session.ApprovalReason = reason;
            session.UpdatedByUserId = scope.UserId;
            await _dbContext.SaveChangesAsync(token);
            return Map(session);
        }, token);
    }

    private async Task<PosScope> RequireAccessAsync(
        long branchId,
        bool requireManager,
        CancellationToken token)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, token);
        if (requireManager)
            PosAccessService.EnsureVoidable(access, branchId);
        else
            PosAccessService.EnsureSaleCreatable(access, branchId);
        return scope;
    }

    private static void EnsureCurrencyPrecision(
        decimal amount,
        PosBranchRuntime runtime,
        string field,
        string label)
    {
        if (PosMoney.Currency(amount, runtime) == amount)
            return;

        throw new PosValidationException(new Dictionary<string, string[]>
        {
            [field] = [$"{label} supports {runtime.CurrencyDecimalDigits} decimal places."]
        });
    }

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<Task<T>> operation,
        CancellationToken token)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                token);
            try
            {
                var result = await operation();
                await transaction.CommitAsync(token);
                return result;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // Original register failure ko rollback cleanup error se mask nahi karna hai.
                }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private static CashRegisterSessionResult Map(CashRegisterSession item) => new(
        item.Id,
        item.BranchId,
        item.CashierUserId,
        item.BusinessDate,
        item.OpenedAtUtc,
        item.OpeningFloatAmount,
        item.Status,
        item.ClosedAtUtc,
        item.CashReceivedAmount,
        item.CashChangeAmount,
        item.CashRefundAmount,
        item.ExpectedCashAmount,
        item.DeclaredCashAmount,
        item.VarianceAmount,
        item.ApprovalStatus,
        item.ApprovedByUserId,
        item.ApprovedAtUtc,
        item.ApprovalReason);
}
