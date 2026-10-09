using Salon.Infrastructure.Persistence;
using Salon.Infrastructure.Features.Configuration;

namespace Salon.Infrastructure.Features.Pos;

/// <summary>
/// Trusted POS pricing service. Entry flow, catalog resolution, taxes,
/// discounts and employee mapping are separated into named partial files.
/// </summary>
internal sealed partial class PosSalePricingService(SalonDbContext dbContext, ModuleAccessResolver moduleAccessResolver)
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ModuleAccessResolver _moduleAccessResolver = moduleAccessResolver;
}
