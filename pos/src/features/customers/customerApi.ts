import type { PosCustomerList, PosCustomerSummary } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';

export async function searchPosCustomers(
  accessToken: string,
  query: string,
  signal: AbortSignal,
): Promise<PosCustomerList> {
  const items = await apiRequest<PosCustomerSummary[]>(
    `/api/pos/customers?search=${encodeURIComponent(query)}&limit=10`,
    { signal },
    accessToken,
  );
  return {
    items,
    page: 1,
    pageSize: items.length,
    totalCount: items.length,
    totalPages: items.length === 0 ? 0 : 1,
  };
}
