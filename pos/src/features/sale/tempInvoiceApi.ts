import type { PosSaleDraft } from '../../core/types';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';
import { apiRequest } from '../../shared/api/apiClient';
import { posItemKey } from '../../shared/utils/itemTypes';

interface TempInvoiceResponse {
  branchId: number;
  posNo: number;
  draftContextJson: string;
  lines: Array<{ lineKey: string; lineJson: string }>;
}

export async function loadTempInvoice(accessToken: string, branchId: number, posNo: number) {
  const result = await apiRequest<TempInvoiceResponse>(
    `/api/pos/temp-invoice-lines?branchId=${encodeURIComponent(branchId)}&posNo=${encodeURIComponent(posNo)}`,
    { method: 'GET' },
    accessToken,
  );
  if (result.branchId !== branchId || result.posNo !== posNo) {
    throw new Error('The temporary bill does not match the selected branch and POS.');
  }
  if (result.lines.length === 0) return null;
  const context = JSON.parse(result.draftContextJson) as {
    guestName?: string;
    guestMobile?: string;
    notes?: string;
    discount?: PosSaleDraft['discount'];
    checkout?: HeldCheckoutContext | null;
  };
  return {
    draft: {
      branchId,
      guestName: context.guestName ?? '',
      guestMobile: context.guestMobile ?? '',
      notes: context.notes ?? '',
      discount: context.discount ?? {
        calculationMethod: 'AMOUNT' as const,
        valueText: '',
        reason: '',
      },
      lines: result.lines.map((line) => JSON.parse(line.lineJson)),
    } satisfies PosSaleDraft,
    checkout: context.checkout ?? null,
  };
}

export async function saveTempInvoice(
  accessToken: string,
  branchId: number,
  posNo: number,
  draft: PosSaleDraft,
  checkout: HeldCheckoutContext | null,
) {
  if (draft.branchId !== branchId) {
    throw new Error(
      'The bill belongs to a different branch. Reload the selected branch before saving.',
    );
  }

  return apiRequest<void>(
    '/api/pos/temp-invoice-lines',
    {
      method: 'PUT',
      body: JSON.stringify({
        branchId,
        posNo,
        draftContextJson: JSON.stringify({
          guestName: draft.guestName,
          guestMobile: draft.guestMobile,
          notes: draft.notes,
          discount: draft.discount,
          checkout,
        }),
        lines: draft.lines.map((line) => ({
          lineKey: posItemKey(line),
          lineJson: JSON.stringify(line),
        })),
      }),
    },
    accessToken,
  );
}
