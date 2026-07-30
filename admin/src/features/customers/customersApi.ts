import { apiRequest } from '../../core/apiClient';
import type {
  Customer,
  CustomerFilters,
  CustomerListResponse,
  CustomerOptions,
  CustomerSummary,
  CustomerAppActivation,
} from './customerTypes';

export interface SaveCustomerPayload {
  fullName: string;
  photoUrl: string | null;
  mobile: string;
  whatsApp: string | null;
  email: string | null;
  gender: string | null;
  dateOfBirth: string | null;
  preferredLanguageCode: string | null;
  addressLine1: string | null;
  addressLine2: string | null;
  locality: string | null;
  administrativeArea: string | null;
  postalCode: string | null;
  notes: string | null;
  versionNumber?: number;
}

export function issueCustomerAppActivation(
  token: string,
  customerId: string,
): Promise<CustomerAppActivation> {
  return apiRequest<CustomerAppActivation>(
    `/api/customers/${customerId}/app-activation`,
    { token, method: 'POST' },
  );
}

export function getCustomerOptions(token: string): Promise<CustomerOptions> {
  return apiRequest<CustomerOptions>('/api/customers/options', { token });
}

export function getCustomers(
  token: string,
  filters: CustomerFilters,
): Promise<CustomerListResponse> {
  const query = new URLSearchParams();
  query.set('page', String(filters.page));
  query.set('pageSize', String(filters.pageSize));
  query.set('includeInactive', String(filters.includeInactive));
  if (filters.birthdayMonth) {
    query.set('birthdayMonth', filters.birthdayMonth);
  }
  if (filters.search.trim()) {
    query.set('search', filters.search.trim());
  }

  return apiRequest<CustomerListResponse>(`/api/customers?${query}`, { token });
}

export function getCustomer(token: string, customerId: string): Promise<Customer> {
  return apiRequest<Customer>(`/api/customers/${customerId}`, { token });
}

export function createCustomer(
  token: string,
  payload: SaveCustomerPayload,
): Promise<Customer> {
  return apiRequest<Customer>('/api/customers', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateCustomer(
  token: string,
  customerId: string,
  payload: SaveCustomerPayload,
): Promise<Customer> {
  return apiRequest<Customer>(`/api/customers/${customerId}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function changeCustomerStatus(
  token: string,
  customer: CustomerSummary,
): Promise<Customer> {
  return apiRequest<Customer>(`/api/customers/${customer.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !customer.isActive,
      versionNumber: customer.versionNumber,
    }),
  });
}
