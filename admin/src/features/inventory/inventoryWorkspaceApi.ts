import { apiRequest } from '../../core/apiClient';
import type { InventoryPurchaseOptions } from './inventoryTypes';

export function getInventoryWorkspaceOptions(
  token: string,
  branchId: string,
): Promise<InventoryPurchaseOptions> {
  const query = new URLSearchParams({ branchId });
  return apiRequest(`/api/inventory/options?${query.toString()}`, { token });
}
