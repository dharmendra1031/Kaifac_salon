using System.Text.Json;
using Salon.Application.Features.Inventory;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Inventory;

/// <summary>
/// Direct purchase application service. Options/suppliers, purchase orders,
/// receipts, policies, persistence and mapping live in adjacent named partial files.
/// </summary>
public sealed partial class PurchaseManagementService : IPurchaseManagementService
{
    private const string PurchaseOrderDocumentType = "PURCHASE_ORDER";
    private const string PurchaseOrderCreateScope = "PURCHASE_ORDER_CREATE";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly SalonDbContext _dbContext;
    private readonly InventoryAccessService _accessService;
    private readonly InventoryRuntimeResolver _runtimeResolver;
    private readonly StockLedgerService _stockLedger;

    public PurchaseManagementService(
        SalonDbContext dbContext,
        InventoryAccessService accessService,
        InventoryRuntimeResolver runtimeResolver,
        StockLedgerService stockLedger)
    {
        _dbContext = dbContext;
        _accessService = accessService;
        _runtimeResolver = runtimeResolver;
        _stockLedger = stockLedger;
    }
}
