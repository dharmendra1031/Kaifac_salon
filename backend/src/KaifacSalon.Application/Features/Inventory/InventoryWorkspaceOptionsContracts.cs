namespace KaifacSalon.Application.Features.Inventory;

public interface IInventoryWorkspaceOptionsService
{
    Task<InventoryPurchaseOptionsResult> GetOptionsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default);
}
