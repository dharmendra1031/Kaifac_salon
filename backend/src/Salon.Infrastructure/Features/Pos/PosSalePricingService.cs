using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Pos;

/// <summary>
/// Trusted POS pricing service. Entry flow, catalog resolution, taxes,
/// discounts and employee mapping are separated into named partial files.
/// </summary>
internal sealed partial class PosSalePricingService(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;
}
