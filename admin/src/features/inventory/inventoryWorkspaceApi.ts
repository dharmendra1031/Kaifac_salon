import { apiRequest } from '../../core/apiClient';
import type { InventoryPurchaseOptions } from './inventoryTypes';

export function getInventoryWorkspaceOptions(
  token: string,
  branchId?: string,
): Promise<InventoryPurchaseOptions> {
  const query = new URLSearchParams();
  if (branchId) query.set('branchId', branchId);
  const suffix = query.size > 0 ? `?${query.toString()}` : '';
  return apiRequest(`/api/inventory/options${suffix}`, { token });
}
