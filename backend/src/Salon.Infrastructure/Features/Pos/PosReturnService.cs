using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Salon.Infrastructure.Features.Inventory;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Pos;

/// <summary>
/// POS return/void coordinator. Return construction, refunds, stock reversal,
/// benefits and persistence support are grouped in named partial files.
/// </summary>
internal sealed partial class PosReturnService(
    SalonDbContext dbContext,
    PosAccessService accessService,
    PosBranchRuntimeResolver runtimeResolver,
    PosDocumentNumberService numberService,
    PosInvoiceReader invoiceReader,
    StockLedgerService stockLedgerService)
{
    private const string VoidIdempotencyScopePrefix = "POS_VOID";

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly PosAccessService _accessService = accessService;
    private readonly PosBranchRuntimeResolver _runtimeResolver = runtimeResolver;
    private readonly PosDocumentNumberService _numberService = numberService;
    private readonly PosInvoiceReader _invoiceReader = invoiceReader;
    private readonly StockLedgerService _stockLedgerService = stockLedgerService;
}
