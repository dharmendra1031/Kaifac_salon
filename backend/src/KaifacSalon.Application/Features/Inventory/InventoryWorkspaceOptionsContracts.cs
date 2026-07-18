namespace KaifacSalon.Application.Features.Inventory;

public sealed record InventoryWorkspaceBranchOptionResult(
    Guid Id,
    string Code,
    string Name,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    bool CanViewProducts,
    bool CanViewInventory,
    bool CanViewPurchases,
    bool CanAdjust,
    bool CanTransfer,
    bool CanManagePurchases,
    bool CanApprovePurchases,
    bool CanReceivePurchases);

public sealed record InventoryWorkspaceOptionsResult(
    DateOnly TodayLocalDate,
    IReadOnlyCollection<InventoryWorkspaceBranchOptionResult> Branches,
    IReadOnlyCollection<InventoryProductOptionResult> Products,
    IReadOnlyCollection<SupplierOptionResult> Suppliers,
    bool CanManageSupplierMaster);

public interface IInventoryWorkspaceOptionsService
{
    Task<InventoryWorkspaceOptionsResult> GetOptionsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default);
}
