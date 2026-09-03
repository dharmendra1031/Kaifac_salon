using Salon.Application.Features.Pos;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    public async Task<PosWorkspaceResult> GetWorkspaceAsync(
        long branchId,
        CancellationToken cancellationToken = default)
    {
        if (branchId == 0)
            throw Validation("branchId", "Branch is required.");

        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureReadable(access, branchId);
        var runtime = await _runtimeResolver.ResolveAsync(
            scope.SalonId,
            branchId,
            cancellationToken);
        return await _workspaceReader.GetWorkspaceAsync(
            scope,
            access,
            runtime,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<PosCatalogItemResult>> GetCatalogAsync(
        PosCatalogQuery query,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(query);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureReadable(access, query.BranchId);
        var runtime = await _runtimeResolver.ResolveAsync(
            scope.SalonId,
            query.BranchId,
            cancellationToken);
        return await _workspaceReader.GetCatalogAsync(
            scope,
            runtime,
            query,
            cancellationToken);
    }

    public async Task<PosSaleQuoteResult> QuoteAsync(
        QuotePosSaleCommand command,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(command);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        PosAccessService.EnsureSaleCreatable(access, command.Sale.BranchId);
        var runtime = await _runtimeResolver.ResolveAsync(
            scope.SalonId,
            command.Sale.BranchId,
            cancellationToken);
        var priced = await _pricingService.PriceAsync(
            scope,
            runtime,
            command.Sale,
            access.DiscountApplicableBranchIds.Contains(runtime.BranchId),
            cancellationToken);
        return PosSalePricingService.ToQuote(priced, runtime);
    }

    public async Task<PosInvoicePageResult> GetInvoicesAsync(
        PosInvoiceListQuery query,
        CancellationToken cancellationToken = default)
    {
        PosValidators.ValidateAndThrow(query);
        var (scope, access) = await GetAccessAsync(cancellationToken);
        if (query.BranchId is long branchId)
            PosAccessService.EnsureReadable(access, branchId);
        if (access.ReadableBranchIds.Count == 0)
            throw new PosNotFoundException("No readable POS branch is available.");

        return await _invoiceReader.GetPageAsync(
            scope.SalonId,
            access.ReadableBranchIds,
            query,
            cancellationToken);
    }

    public async Task<PosInvoiceResult> GetInvoiceAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        if (id == 0)
            throw new PosNotFoundException("POS invoice was not found.");

        var (scope, access) = await GetAccessAsync(cancellationToken);
        var branchId = await _dbContext.SalonInvoices.AsNoTracking()
            .Where(item => item.Id == id && item.SalonId == scope.SalonId)
            .Select(item => (long?)item.BranchId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PosNotFoundException("POS invoice was not found.");
        PosAccessService.EnsureReadable(access, branchId);
        return await _invoiceReader.GetAsync(scope.SalonId, id, cancellationToken);
    }

    public Task<PosInvoiceResult> ReturnAsync(
        CreatePosReturnCommand command,
        CancellationToken cancellationToken = default) =>
        _returnService.ReturnAsync(command, cancellationToken);

    public Task<PosInvoiceResult> VoidAsync(
        VoidPosInvoiceCommand command,
        CancellationToken cancellationToken = default) =>
        _returnService.VoidAsync(command, cancellationToken);

    private async Task<(PosScope Scope, PosAccessSnapshot Access)> GetAccessAsync(
        CancellationToken cancellationToken)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        return (scope, access);
    }
}
