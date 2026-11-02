import type { PosSaleDraft } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';

export interface HeldBillSummary {
  id: number;
  branchId: number;
  label: string;
  itemCount: number;
  guestName: string | null;
  guestMobile: string | null;
  createdAtUtc: string;
  createdByUserId: number | null;
  versionNumber: number;
  servicePreviews?: HeldBillServicePreview[] | null;
}

export interface HeldBillServicePreview {
  nameEnglish: string;
  nameArabic: string;
  hasAssignedEmployee: boolean;
  employeeNameEnglish: string | null;
  employeeNameArabic: string | null;
}

export interface HeldBillDetails {
  summary: HeldBillSummary;
  schemaVersion: number;
  draft: PosSaleDraft;
  context: HeldCheckoutContext | null;
}

export interface HeldBillPayload {
  branchId: number;
  label: string;
  schemaVersion: number;
  draft: PosSaleDraft;
  context: HeldCheckoutContext | null;
}

export function loadHeldBills(accessToken: string, branchId: number) {
  return apiRequest<HeldBillSummary[]>(
    `/api/pos/held-bills?branchId=${encodeURIComponent(branchId)}`,
    {},
    accessToken,
  );
}

export function createHeldBill(
  accessToken: string,
  payload: HeldBillPayload,
  idempotencyKey: string,
) {
  return apiRequest<HeldBillDetails>(
    '/api/pos/held-bills',
    {
      method: 'POST',
      body: JSON.stringify({ ...payload, idempotencyKey }),
    },
    accessToken,
  );
}

export function updateHeldBill(
  accessToken: string,
  id: number,
  versionNumber: number,
  payload: HeldBillPayload,
) {
  return apiRequest<HeldBillDetails>(
    `/api/pos/held-bills/${encodeURIComponent(id)}`,
    {
      method: 'PUT',
      body: JSON.stringify({ ...payload, versionNumber }),
    },
    accessToken,
  );
}

export function restoreHeldBill(accessToken: string, id: number) {
  return apiRequest<HeldBillDetails>(
    `/api/pos/held-bills/${encodeURIComponent(id)}/restore`,
    { method: 'POST' },
    accessToken,
  );
}

export function discardHeldBill(accessToken: string, id: number, versionNumber: number) {
  return apiRequest<void>(
    `/api/pos/held-bills/${encodeURIComponent(id)}?versionNumber=${encodeURIComponent(versionNumber)}`,
    { method: 'DELETE' },
    accessToken,
  );
}

export function discardActiveBranchHeldBills(accessToken: string, branchId: number) {
  return apiRequest<{ discardedCount: number }>(
    `/api/pos/held-bills/active-branch?branchId=${encodeURIComponent(branchId)}`,
    { method: 'DELETE' },
    accessToken,
  );
}
