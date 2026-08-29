import { apiRequest } from '../../core/apiClient';
import type {
  MembershipPlan,
  MembershipPlanDraft,
  MembershipPlanFilters,
  MembershipPlanListResponse,
  MembershipPlanOptions,
} from './membershipPlanTypes';

function nullableText(value: string): string | null {
  return value.trim() || null;
}

function nullableNumber(value: string): number | null {
  return value.trim() === '' ? null : Number(value);
}

function membershipPlanPayload(
  draft: MembershipPlanDraft,
  versionNumber?: number,
  persistedBranchIds: ReadonlySet<string> = new Set<string>(),
) {
  return {
    code: draft.code.trim(),
    nameEnglish: draft.nameEnglish.trim(),
    nameArabic: draft.nameArabic.trim(),
    artworkUrl: nullableText(draft.artworkUrl),
    descriptionEnglish: nullableText(draft.descriptionEnglish),
    descriptionArabic: nullableText(draft.descriptionArabic),
    price: Number(draft.price),
    validityDays: Number(draft.validityDays),
    discountPercentage: Number(draft.discountPercentage),
    displayOrder: Number(draft.displayOrder),
    ...(versionNumber == null ? {} : { versionNumber }),
    branches: draft.branches
      .filter((branch) => branch.isActive || persistedBranchIds.has(branch.branchId))
      .map((branch) => ({
        branchId: branch.branchId,
        overridePrice: nullableNumber(branch.overridePrice),
        isActive: branch.isActive,
      })),
  };
}

export function getMembershipPlanOptions(
  token: string,
): Promise<MembershipPlanOptions> {
  return apiRequest<MembershipPlanOptions>('/api/membership-plans/options', {
    token,
  });
}

export function getMembershipPlans(
  token: string,
  filters: MembershipPlanFilters,
): Promise<MembershipPlanListResponse> {
  const query = new URLSearchParams();
  query.set('includeInactive', String(filters.includeInactive));
  if (filters.branchId) query.set('branchId', filters.branchId);
  if (filters.search.trim()) query.set('search', filters.search.trim());

  return apiRequest<MembershipPlanListResponse>(
    `/api/membership-plans?${query}`,
    { token },
  );
}

export function getMembershipPlan(
  token: string,
  id: string,
): Promise<MembershipPlan> {
  return apiRequest<MembershipPlan>(`/api/membership-plans/${id}`, { token });
}

export function createMembershipPlan(
  token: string,
  draft: MembershipPlanDraft,
): Promise<MembershipPlan> {
  return apiRequest<MembershipPlan>('/api/membership-plans', {
    token,
    method: 'POST',
    body: JSON.stringify(membershipPlanPayload(draft)),
  });
}

export function updateMembershipPlan(
  token: string,
  value: MembershipPlan,
  draft: MembershipPlanDraft,
): Promise<MembershipPlan> {
  const persistedBranchIds = new Set(
    value.branches.map((branch) => branch.branchId),
  );

  return apiRequest<MembershipPlan>(`/api/membership-plans/${value.id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(
      membershipPlanPayload(draft, value.versionNumber, persistedBranchIds),
    ),
  });
}

export function changeMembershipPlanStatus(
  token: string,
  value: MembershipPlan,
): Promise<MembershipPlan> {
  return apiRequest<MembershipPlan>(
    `/api/membership-plans/${value.id}/status`,
    {
      token,
      method: 'PATCH',
      body: JSON.stringify({
        isActive: !value.isActive,
        versionNumber: value.versionNumber,
      }),
    },
  );
}
