import { apiRequest } from '../../core/apiClient';
import type {
  SalonService,
  ServiceCategory,
  ServiceFilters,
  ServiceListResponse,
} from './serviceTypes';

export interface SaveCategoryPayload {
  code: string;
  nameEnglish: string;
  nameArabic: string;
  displayOrder: number;
  versionNumber?: number;
}

export interface SaveServicePayload {
  categoryId: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  imageUrl: string | null;
  descriptionEnglish: string | null;
  descriptionArabic: string | null;
  durationMinutes: number;
  price: number;
  displayOrder: number;
  branchIds: number[];
  branchPrices: { branchId: number; price: number }[];
  versionNumber?: number;
}

export function getServiceCategories(
  token: string,
  includeInactive: boolean,
): Promise<ServiceCategory[]> {
  return apiRequest<ServiceCategory[]>(
    `/api/service-categories?includeInactive=${includeInactive}`,
    { token },
  );
}

export function getServices(token: string, filters: ServiceFilters): Promise<ServiceListResponse> {
  const query = new URLSearchParams();
  query.set('includeInactive', String(filters.includeInactive));
  query.set('page', String(filters.page));
  query.set('pageSize', String(filters.pageSize));
  if (filters.branchId) query.set('branchId', filters.branchId);
  if (filters.categoryId) query.set('categoryId', filters.categoryId);
  if (filters.search.trim()) query.set('search', filters.search.trim());

  return apiRequest<ServiceListResponse>(`/api/services?${query}`, { token });
}

export function createServiceCategory(
  token: string,
  payload: SaveCategoryPayload,
): Promise<ServiceCategory> {
  return apiRequest<ServiceCategory>('/api/service-categories', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateServiceCategory(
  token: string,
  categoryId: number,
  payload: SaveCategoryPayload,
): Promise<ServiceCategory> {
  return apiRequest<ServiceCategory>(`/api/service-categories/${categoryId}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function changeServiceCategoryStatus(
  token: string,
  category: ServiceCategory,
): Promise<ServiceCategory> {
  return apiRequest<ServiceCategory>(`/api/service-categories/${category.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !category.isActive,
      versionNumber: category.versionNumber,
    }),
  });
}

export function createSalonService(
  token: string,
  payload: SaveServicePayload,
): Promise<SalonService> {
  return apiRequest<SalonService>('/api/services', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateSalonService(
  token: string,
  serviceId: number,
  payload: SaveServicePayload,
): Promise<SalonService> {
  return apiRequest<SalonService>(`/api/services/${serviceId}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function updateCurrentBranchServicePrice(
  token: string,
  serviceId: number,
  versionNumber: number,
  price: number | null,
): Promise<SalonService> {
  return apiRequest<SalonService>(`/api/services/${serviceId}/branch-price`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({ price, versionNumber }),
  });
}

export function changeSalonServiceStatus(
  token: string,
  service: SalonService,
): Promise<SalonService> {
  return apiRequest<SalonService>(`/api/services/${service.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !service.isActive,
      versionNumber: service.versionNumber,
    }),
  });
}
