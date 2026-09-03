import type { PosCatalogItem } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';

export function searchCatalog(
  accessToken: string,
  branchId: number,
  search: string,
) {
  return apiRequest<PosCatalogItem[]>(
    `/api/pos/catalog?branchId=${encodeURIComponent(branchId)}&limit=20&search=${encodeURIComponent(search)}`,
    {},
    accessToken,
  );
}
