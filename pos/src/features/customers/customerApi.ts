import type { PosCustomerList } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';

export function searchPosCustomers(accessToken: string, query: string, signal: AbortSignal) {
  return apiRequest<PosCustomerList>(
    `/api/pos/customers?search=${encodeURIComponent(query)}&limit=10`,
    { signal },
    accessToken,
  );
}
