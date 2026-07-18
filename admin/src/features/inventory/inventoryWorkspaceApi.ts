import { apiRequest } from '../../core/apiClient';
import type {
  InventoryBranchOption,
  InventoryPurchaseOptions,
} from './inventoryTypes';

export interface InventoryWorkspaceBranchOption extends InventoryBranchOption {
  canViewProducts: boolean;
  canViewPurchases: boolean;
}

export interface InventoryWorkspaceOptions extends Omit<InventoryPurchaseOptions, 'branches'> {
  branches: InventoryWorkspaceBranchOption[];
  canManageSupplierMaster: boolean;
}

export function getInventoryWorkspaceOptions(
  token: string,
  branchId?: string,
): Promise<InventoryWorkspaceOptions> {
  const query = new URLSearchParams();
  if (branchId) query.set('branchId', branchId);
  const suffix = query.size > 0 ? `?${query.toString()}` : '';
  return apiRequest(`/api/inventory/options${suffix}`, { token });
}
