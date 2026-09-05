using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Pos;

/// <summary>
/// Coordinates customer benefits purchased through POS. Membership and package
/// persistence rules live in adjacent responsibility-named partial files.
/// </summary>
internal sealed partial class PosBenefitPostingService(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    public async Task PostPurchasesAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        CancellationToken cancellationToken)
    {
        if (sale.Customer is null)
            return;

        var membershipLines = sale.Lines
            .Select((line, index) => (line, index))
            .Where(item => item.line.Type == InvoiceLineTypes.Membership)
            .ToArray();
        var packageLines = sale.Lines
            .Select((line, index) => (line, index))
            .Where(item => item.line.Type == InvoiceLineTypes.Package)
            .ToArray();

        await PostMembershipsAsync(
            scope,
            runtime,
            sale,
            invoice,
            invoiceLines,
            membershipLines,
            cancellationToken);
        await PostPackagesAsync(
            scope,
            runtime,
            sale,
            invoice,
            invoiceLines,
            packageLines,
            cancellationToken);
    }
}
