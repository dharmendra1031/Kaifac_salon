import { apiRequest } from '../../core/apiClient';
import type {
  LoyaltyAccountDetail,
  LoyaltyCustomerOption,
  LoyaltyMovementDraft,
  LoyaltyMovementType,
  LoyaltyOptions,
  LoyaltyReversalDraft,
  LoyaltyTransaction,
} from './loyaltyTypes';

export function getLoyaltyOptions(token: string): Promise<LoyaltyOptions> {
  return apiRequest<LoyaltyOptions>('/api/loyalty/options', { token });
}

export function searchLoyaltyCustomers(
  token: string,
  search: string,
): Promise<LoyaltyCustomerOption[]> {
  const query = new URLSearchParams({
    search: search.trim(),
    limit: '20',
  });
  return apiRequest<LoyaltyCustomerOption[]>(`/api/loyalty/customers?${query}`, {
    token,
  });
}

export function getLoyaltyAccount(
  token: string,
  customerId: number,
  page: number,
  pageSize = 25,
): Promise<LoyaltyAccountDetail> {
  const query = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  });
  return apiRequest<LoyaltyAccountDetail>(`/api/loyalty/accounts/${customerId}?${query}`, {
    token,
  });
}

export function postLoyaltyMovement(
  token: string,
  customerId: number,
  type: LoyaltyMovementType,
  draft: LoyaltyMovementDraft,
  idempotencyKey: string,
): Promise<LoyaltyTransaction> {
  const points = Number(draft.points);
  if (!Number.isSafeInteger(points)) {
    throw new Error('Loyalty points must be a whole number.');
  }

  const isAdjustment = type === 'ADJUSTMENT';
  const endpoint = type.toLowerCase();

  return apiRequest<LoyaltyTransaction>(`/api/loyalty/transactions/${endpoint}`, {
    token,
    method: 'POST',
    body: JSON.stringify({
      customerId,
      branchId: Number(draft.branchId),
      ...(isAdjustment ? { pointsDelta: points } : { points }),
      reason: draft.reason.trim(),
      idempotencyKey,
      referenceType: draft.referenceType.trim() || null,
      // References are business identifiers (case/ticket/import IDs), not entity PKs.
      // Keep the exact text so audit traceability is never silently lost.
      referenceId: draft.referenceId.trim() || null,
    }),
  });
}

export function reverseLoyaltyTransaction(
  token: string,
  transactionId: number,
  draft: LoyaltyReversalDraft,
  idempotencyKey: string,
): Promise<LoyaltyTransaction> {
  return apiRequest<LoyaltyTransaction>(`/api/loyalty/transactions/${transactionId}/reverse`, {
    token,
    method: 'POST',
    body: JSON.stringify({
      branchId: Number(draft.branchId),
      reason: draft.reason.trim(),
      idempotencyKey,
    }),
  });
}
