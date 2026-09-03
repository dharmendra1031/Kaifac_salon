import { useEffect, useMemo, useState } from 'react';
import type { PosSaleDraft, PosSession } from '../../core/types';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import {
  POS_DRAFT_CHANGED_EVENT,
  clearStoredPosDraft,
  readStoredPosDraft,
  writeStoredPosDraft,
} from '../sale/PosSaleProvider';
import {
  captureHeldSaleContext,
  queueHeldSaleContextRestore,
  type HeldSaleContext,
} from '../sale/PosFullStateBridge';

export type HeldBill = {
  schemaVersion: number;
  id: string;
  branchId: number;
  label: string;
  createdAtUtc: string;
  draft: PosSaleDraft;
  context?: HeldSaleContext;
};

const HELD_BILL_SCHEMA_VERSION = 2;
const HELD_BILLS_STORAGE_PREFIX = 'SALON:pos:held-bills:';

export function useHeldBills(session: PosSession, branchId: number, copy: PosOperationsCopy) {
  const storageKey = useMemo(
    () => `${HELD_BILLS_STORAGE_PREFIX}${session.user.salonId}:${branchId}`,
    [branchId, session.user.salonId],
  );
  const [activeDraft, setActiveDraft] = useState<PosSaleDraft | null>(() => readStoredPosDraft(branchId));
  const [heldBills, setHeldBills] = useState<HeldBill[]>(() => readHeldBills(storageKey, branchId));
  const [holdLabel, setHoldLabel] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const activeHasData = Boolean(
    activeDraft?.lines.length ||
    activeDraft?.guestMobile.trim() ||
    activeDraft?.notes.trim() ||
    activeDraft?.discount.valueText.trim(),
  );

  useEffect(() => {
    setActiveDraft(readStoredPosDraft(branchId));
    setHeldBills(readHeldBills(storageKey, branchId));
    setHoldLabel('');
    setError(null);
    setNotice(null);
  }, [branchId, storageKey]);

  useEffect(() => {
    const handleDraftChanged = (event: Event) => {
      const next = (event as CustomEvent<PosSaleDraft>).detail;
      if (next?.branchId === branchId) setActiveDraft(next);
    };
    window.addEventListener(POS_DRAFT_CHANGED_EVENT, handleDraftChanged);
    return () => window.removeEventListener(POS_DRAFT_CHANGED_EVENT, handleDraftChanged);
  }, [branchId]);

  function save(next: HeldBill[]): boolean {
    try {
      window.localStorage.setItem(storageKey, JSON.stringify(next));
      setHeldBills(next);
      return true;
    } catch {
      setError(copy.holdStorageFailed);
      return false;
    }
  }

  function holdCurrentBill() {
    const draft = readStoredPosDraft(branchId) ?? activeDraft;
    if (!draft || draft.lines.length === 0) {
      setError(copy.noActiveBill);
      return;
    }
    if (heldBills.length >= 25) {
      setError(copy.holdLimit);
      return;
    }

    const nextBill: HeldBill = {
      schemaVersion: HELD_BILL_SCHEMA_VERSION,
      id: createKey('held'),
      branchId,
      label: holdLabel.trim() || draft.guestName.trim() || `${copy.currentBill} ${heldBills.length + 1}`,
      createdAtUtc: new Date().toISOString(),
      draft,
      context: captureHeldSaleContext(branchId),
    };
    if (!save([nextBill, ...heldBills])) return;

    clearStoredPosDraft(branchId);
    setNotice(copy.heldSuccess);
    window.location.reload();
  }

  function restoreHeldBill(bill: HeldBill) {
    if (activeHasData && !window.confirm(copy.replaceBill)) return;
    if (bill.context && !queueHeldSaleContextRestore(session, bill.id, bill.context)) {
      setError(copy.holdStorageFailed);
      return;
    }
    if (!save(heldBills.filter((item) => item.id !== bill.id))) return;
    writeStoredPosDraft(bill.draft);
    window.location.reload();
  }

  function deleteHeldBill(bill: HeldBill) {
    if (!window.confirm(copy.deleteBill)) return;
    save(heldBills.filter((item) => item.id !== bill.id));
  }

  return {
    activeDraft,
    deleteHeldBill,
    error,
    heldBills,
    holdCurrentBill,
    holdLabel,
    notice,
    restoreHeldBill,
    setHoldLabel,
  };
}

function readHeldBills(storageKey: string, branchId: number): HeldBill[] {
  try {
    const raw = window.localStorage.getItem(storageKey);
    if (!raw) return [];
    const value = JSON.parse(raw) as unknown;
    if (!Array.isArray(value)) return [];

    return value.flatMap((candidate) => {
      if (!candidate || typeof candidate !== 'object') return [];
      const bill = candidate as Partial<HeldBill>;
      if (
        typeof bill.id !== 'string' ||
        bill.branchId !== branchId ||
        typeof bill.label !== 'string' ||
        typeof bill.createdAtUtc !== 'string' ||
        !bill.draft ||
        bill.draft.branchId !== branchId ||
        !Array.isArray(bill.draft.lines)
      ) return [];

      return [{
        ...bill,
        schemaVersion: typeof bill.schemaVersion === 'number' ? bill.schemaVersion : 1,
        context: isHeldSaleContext(bill.context) ? bill.context : undefined,
      } as HeldBill];
    }).slice(0, 25);
  } catch {
    return [];
  }
}

function isHeldSaleContext(value: unknown): value is HeldSaleContext {
  if (!value || typeof value !== 'object') return false;
  const context = value as Partial<HeldSaleContext>;
  return typeof context.customerCode === 'string'
    && typeof context.customerName === 'string'
    && typeof context.appointmentId === 'string'
    && Array.isArray(context.lines)
    && Array.isArray(context.payments);
}

function createKey(prefix: string): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return `${prefix}-${crypto.randomUUID()}`;
  }
  return `${prefix}-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}
