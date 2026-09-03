import type { PosCustomerList } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';

export function searchPosCustomers(
  accessToken: string,
  query: string,
  signal: AbortSignal,
) {
  return apiRequest<PosCustomerList>(
    `/api/customers/?page=1&pageSize=10&search=${encodeURIComponent(query)}`,
    { signal },
    accessToken,
  );
}
