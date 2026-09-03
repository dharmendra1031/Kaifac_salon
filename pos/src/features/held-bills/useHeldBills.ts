import { useEffect, useMemo, useState } from 'react';
import type { PosSaleDraft, PosSession } from '../../core/types';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import { posItemKey } from '../../shared/utils/itemTypes';
import { usePosSale } from '../sale/PosSaleProvider';

export type HeldBill = {
  schemaVersion: number;
  id: string;
  branchId: number;
  label: string;
  createdAtUtc: string;
  draft: PosSaleDraft;
  context?: HeldCheckoutContext;
};

const HELD_BILL_SCHEMA_VERSION = 4;
const HELD_BILLS_STORAGE_PREFIX = 'SALON:pos:held-bills:';

export function useHeldBills(session: PosSession, branchId: number, copy: PosOperationsCopy) {
  const sale = usePosSale();
  const storageKey = useMemo(
    () => `${HELD_BILLS_STORAGE_PREFIX}${session.user.salonId}:${branchId}`,
    [branchId, session.user.salonId],
  );
  const [heldBills, setHeldBills] = useState<HeldBill[]>(() => readHeldBills(storageKey, branchId));
  const [holdLabel, setHoldLabel] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const activeHasData = Boolean(
    sale.draft.lines.length ||
      sale.draft.guestMobile.trim() ||
      sale.draft.notes.trim() ||
      sale.draft.discount.valueText.trim(),
  );

  useEffect(() => {
    setHeldBills(readHeldBills(storageKey, branchId));
    setHoldLabel('');
    setError(null);
    setNotice(null);
  }, [branchId, storageKey]);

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
    const draft = sale.draft;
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
      label:
        holdLabel.trim() || draft.guestName.trim() || `${copy.currentBill} ${heldBills.length + 1}`,
      createdAtUtc: new Date().toISOString(),
      draft,
      context: sale.captureCheckoutContext() ?? undefined,
    };
    if (!save([nextBill, ...heldBills])) return;

    sale.reset();
    setNotice(copy.heldSuccess);
  }

  function restoreHeldBill(bill: HeldBill): boolean {
    if (activeHasData && !window.confirm(copy.replaceBill)) return false;
    if (!save(heldBills.filter((item) => item.id !== bill.id))) return false;

    sale.replaceDraft(bill.draft);
    if (bill.context) {
      sale.restoreCheckoutContext(bill.context);
    } else {
      sale.resetCheckoutContext();
    }
    setNotice(copy.heldSuccess);
    return true;
  }

  function deleteHeldBill(bill: HeldBill) {
    if (!window.confirm(copy.deleteBill)) return;
    save(heldBills.filter((item) => item.id !== bill.id));
  }

  return {
    activeDraft: sale.draft,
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

    return value
      .flatMap((candidate) => {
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
        )
          return [];

        const schemaVersion = typeof bill.schemaVersion === 'number' ? bill.schemaVersion : 1;
        const context = isHeldCheckoutContext(bill.context)
          ? normalizeHeldCheckoutContext(bill.context, bill.draft)
          : undefined;
        return [
          {
            ...bill,
            schemaVersion: Math.max(
              schemaVersion,
              context ? HELD_BILL_SCHEMA_VERSION : schemaVersion,
            ),
            context,
          } as HeldBill,
        ];
      })
      .slice(0, 25);
  } catch {
    return [];
  }
}

function normalizeHeldCheckoutContext(
  context: HeldCheckoutContext,
  draft: PosSaleDraft,
): HeldCheckoutContext {
  return {
    ...context,
    lineEmployeeIds: normalizeLineRecord(context.lineEmployeeIds, draft),
    lineDiscounts: normalizeLineRecord(context.lineDiscounts, draft),
    lineOverrides: normalizeLineRecord(context.lineOverrides, draft),
  };
}

function normalizeLineRecord<T>(record: Record<string, T>, draft: PosSaleDraft): Record<string, T> {
  const next: Record<string, T> = {};
  const idCounts = new Map<number, number>();
  draft.lines.forEach((line) => idCounts.set(line.id, (idCounts.get(line.id) ?? 0) + 1));

  draft.lines.forEach((line) => {
    const typedKey = posItemKey(line);
    if (Object.prototype.hasOwnProperty.call(record, typedKey)) {
      next[typedKey] = record[typedKey];
      return;
    }

    // Schema <= 3 stored numeric-only keys. Map only when the ID is unambiguous.
    const legacyKey = String(line.id);
    if (idCounts.get(line.id) === 1 && Object.prototype.hasOwnProperty.call(record, legacyKey)) {
      next[typedKey] = record[legacyKey];
    }
  });
  return next;
}

function isHeldCheckoutContext(value: unknown): value is HeldCheckoutContext {
  if (!value || typeof value !== 'object') return false;
  const context = value as Partial<HeldCheckoutContext>;
  return (
    (context.customer === null ||
      (typeof context.customer === 'object' &&
        typeof context.customer?.id === 'number' &&
        typeof context.customer?.code === 'string' &&
        typeof context.customer?.fullName === 'string' &&
        typeof context.customer?.mobile === 'string')) &&
    (context.appointmentId === null || typeof context.appointmentId === 'number') &&
    isRecord(context.lineEmployeeIds) &&
    isRecord(context.lineDiscounts) &&
    isRecord(context.lineOverrides) &&
    Array.isArray(context.payments) &&
    typeof context.isSplitPaymentOpen === 'boolean'
  );
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return Boolean(value) && typeof value === 'object' && !Array.isArray(value);
}

function createKey(prefix: string): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return `${prefix}-${crypto.randomUUID()}`;
  }
  return `${prefix}-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}
