import { apiRequest } from '../../core/apiClient';
import type {
  MembershipSubscription,
  MembershipSubscriptionCustomerOption,
  MembershipSubscriptionDraft,
  MembershipSubscriptionFilters,
  MembershipSubscriptionListResponse,
  MembershipSubscriptionOptions,
} from './membershipSubscriptionTypes';
import { getEffectivePrice } from './membershipSubscriptionTypes';

export function getMembershipSubscriptionOptions(
  token: string,
): Promise<MembershipSubscriptionOptions> {
  return apiRequest<MembershipSubscriptionOptions>(
    '/api/membership-subscriptions/options',
    { token },
  );
}

export function searchMembershipSubscriptionCustomers(
  token: string,
  search: string,
): Promise<MembershipSubscriptionCustomerOption[]> {
  const query = new URLSearchParams({ search: search.trim(), limit: '20' });
  return apiRequest<MembershipSubscriptionCustomerOption[]>(
    `/api/membership-subscriptions/customers?${query}`,
    { token },
  );
}

export function getMembershipSubscriptions(
  token: string,
  filters: MembershipSubscriptionFilters,
): Promise<MembershipSubscriptionListResponse> {
  const query = new URLSearchParams({
    page: String(filters.page),
    pageSize: String(filters.pageSize),
  });
  if (filters.branchId) query.set('branchId', filters.branchId);
  if (filters.membershipPlanId) {
    query.set('membershipPlanId', filters.membershipPlanId);
  }
  if (filters.status) query.set('status', filters.status);
  if (filters.search.trim()) query.set('search', filters.search.trim());

  return apiRequest<MembershipSubscriptionListResponse>(
    `/api/membership-subscriptions?${query}`,
    { token },
  );
}

export function getMembershipSubscription(
  token: string,
  id: string,
): Promise<MembershipSubscription> {
  return apiRequest<MembershipSubscription>(
    `/api/membership-subscriptions/${id}`,
    { token },
  );
}

export function createMembershipSubscription(
  token: string,
  draft: MembershipSubscriptionDraft,
  options: MembershipSubscriptionOptions,
): Promise<MembershipSubscription> {
  const paidAmount = getEffectivePrice(draft, options);
  if (!draft.customer || paidAmount == null) {
    throw new Error('Customer, plan and branch are required.');
  }

  return apiRequest<MembershipSubscription>('/api/membership-subscriptions', {
    token,
    method: 'POST',
    body: JSON.stringify({
      customerId: draft.customer.id,
      membershipPlanId: draft.membershipPlanId,
      purchaseBranchId: draft.purchaseBranchId,
      startDate: draft.startDate,
      paidAmount,
    }),
  });
}

export function renewMembershipSubscription(
  token: string,
  value: MembershipSubscription,
  draft: MembershipSubscriptionDraft,
  options: MembershipSubscriptionOptions,
): Promise<MembershipSubscription> {
  const paidAmount = getEffectivePrice(draft, options);
  if (paidAmount == null) {
    throw new Error('The membership plan is not available in this branch.');
  }

  return apiRequest<MembershipSubscription>(
    `/api/membership-subscriptions/${value.id}/renew`,
    {
      token,
      method: 'POST',
      body: JSON.stringify({
        purchaseBranchId: draft.purchaseBranchId,
        startDate: draft.startDate,
        paidAmount,
        versionNumber: value.versionNumber,
      }),
    },
  );
}

export function cancelMembershipSubscription(
  token: string,
  value: MembershipSubscription,
  reason: string,
): Promise<MembershipSubscription> {
  return apiRequest<MembershipSubscription>(
    `/api/membership-subscriptions/${value.id}/cancel`,
    {
      token,
      method: 'PATCH',
      body: JSON.stringify({
        reason: reason.trim(),
        versionNumber: value.versionNumber,
      }),
    },
  );
}
