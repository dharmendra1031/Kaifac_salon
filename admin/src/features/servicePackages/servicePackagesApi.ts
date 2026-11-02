import { apiRequest } from '../../core/apiClient';
import type {
  ServicePackage,
  ServicePackageDraft,
  ServicePackageFilters,
  ServicePackageListResponse,
  ServicePackageOptions,
} from './servicePackageTypes';

function nullableText(value: string): string | null {
  return value.trim() || null;
}

function nullableNumber(value: string): number | null {
  return value.trim() === '' ? null : Number(value);
}

function normalizeServicePackage(value: ServicePackage): ServicePackage {
  return {
    ...value,
    items: value.items.filter((item) => item.isActive),
  };
}

function packagePayload(
  draft: ServicePackageDraft,
  versionNumber?: number,
  persistedBranchIds: ReadonlySet<number> = new Set<number>(),
) {
  return {
    code: draft.code.trim(),
    nameEnglish: draft.nameEnglish.trim(),
    nameArabic: draft.nameArabic.trim(),
    bannerImageUrl: nullableText(draft.bannerImageUrl),
    descriptionEnglish: nullableText(draft.descriptionEnglish),
    descriptionArabic: nullableText(draft.descriptionArabic),
    price: Number(draft.price),
    validityDays: Number(draft.validityDays),
    displayOrder: Number(draft.displayOrder),
    ...(versionNumber == null ? {} : { versionNumber }),
    items: draft.items.map((item) => ({
      serviceId: Number(item.serviceId),
      allowedQuantity: Number(item.allowedQuantity),
      validityDaysOverride: nullableNumber(item.validityDaysOverride),
      displayOrder: Number(item.displayOrder),
    })),
    branches: draft.branches
      .filter((branch) => branch.isActive || persistedBranchIds.has(Number(branch.branchId)))
      .map((branch) => ({
        branchId: Number(branch.branchId),
        overridePrice: nullableNumber(branch.overridePrice),
        availableFrom: nullableText(branch.availableFrom),
        availableTo: nullableText(branch.availableTo),
        isActive: branch.isActive,
      })),
  };
}

export function getServicePackageOptions(token: string): Promise<ServicePackageOptions> {
  return apiRequest<ServicePackageOptions>('/api/service-packages/options', {
    token,
  });
}

export function getServicePackages(
  token: string,
  filters: ServicePackageFilters,
): Promise<ServicePackageListResponse> {
  const query = new URLSearchParams();
  query.set('includeInactive', String(filters.includeInactive));
  if (filters.branchId) query.set('branchId', filters.branchId);
  if (filters.search.trim()) query.set('search', filters.search.trim());

  return apiRequest<ServicePackageListResponse>(`/api/service-packages?${query}`, { token }).then(
    (result) => ({
      ...result,
      items: result.items.map(normalizeServicePackage),
    }),
  );
}

export function getServicePackage(token: string, id: number): Promise<ServicePackage> {
  return apiRequest<ServicePackage>(`/api/service-packages/${id}`, { token }).then(
    normalizeServicePackage,
  );
}

export function createServicePackage(
  token: string,
  draft: ServicePackageDraft,
): Promise<ServicePackage> {
  return apiRequest<ServicePackage>('/api/service-packages', {
    token,
    method: 'POST',
    body: JSON.stringify(packagePayload(draft)),
  }).then(normalizeServicePackage);
}

export function updateServicePackage(
  token: string,
  value: ServicePackage,
  draft: ServicePackageDraft,
): Promise<ServicePackage> {
  const persistedBranchIds = new Set(value.branches.map((branch) => branch.branchId));

  return apiRequest<ServicePackage>(`/api/service-packages/${value.id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(packagePayload(draft, value.versionNumber, persistedBranchIds)),
  }).then(normalizeServicePackage);
}

export function changeServicePackageStatus(
  token: string,
  value: ServicePackage,
): Promise<ServicePackage> {
  return apiRequest<ServicePackage>(`/api/service-packages/${value.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !value.isActive,
      versionNumber: value.versionNumber,
    }),
  }).then(normalizeServicePackage);
}
