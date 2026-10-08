using Salon.Application.Features.Inventory;
using Salon.Application.Features.Pos;
using Salon.Infrastructure.Features.Inventory;
using Salon.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace Salon.Infrastructure.Features.Pos;

/// <summary>
/// POS application coordinator. Reads, completion, invoice construction,
/// payments/stock and posting helpers live in adjacent responsibility files.
/// </summary>
internal sealed partial class PosManagementService(
    SalonDbContext dbContext,
    PosAccessService accessService,
    PosBranchRuntimeResolver runtimeResolver,
    PosWorkspaceReader workspaceReader,
    PosSalePricingService pricingService,
    PosDocumentNumberService numberService,
    PosBenefitPostingService benefitPostingService,
    PosInvoiceReader invoiceReader,
    PosReturnService returnService,
    StockLedgerService stockLedgerService,
    ILogger<PosManagementService> logger)
    : IPosManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly PosAccessService _accessService = accessService;
    private readonly PosBranchRuntimeResolver _runtimeResolver = runtimeResolver;
    private readonly PosWorkspaceReader _workspaceReader = workspaceReader;
    private readonly PosSalePricingService _pricingService = pricingService;
    private readonly PosDocumentNumberService _numberService = numberService;
    private readonly PosBenefitPostingService _benefitPostingService = benefitPostingService;
    private readonly PosInvoiceReader _invoiceReader = invoiceReader;
    private readonly PosReturnService _returnService = returnService;
    private readonly StockLedgerService _stockLedgerService = stockLedgerService;
    private readonly ILogger<PosManagementService> _logger = logger;
}
