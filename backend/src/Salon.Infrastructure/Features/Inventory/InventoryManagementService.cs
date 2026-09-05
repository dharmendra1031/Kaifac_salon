using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Inventory;

/// <summary>
/// Direct inventory application service. Read, adjustment, transfer, persistence
/// and mapping responsibilities live in adjacent named partial files.
/// </summary>
public sealed partial class InventoryManagementService(
    SalonDbContext dbContext,
    InventoryAccessService accessService,
    InventoryRuntimeResolver runtimeResolver,
    StockLedgerService stockLedger)
    : IInventoryManagementService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly InventoryAccessService _accessService = accessService;
    private readonly InventoryRuntimeResolver _runtimeResolver = runtimeResolver;
    private readonly StockLedgerService _stockLedger = stockLedger;
}
