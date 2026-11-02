import type { PosSaleDraft } from '../../core/types';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';
import { posItemKey } from '../../shared/utils/itemTypes.ts';

export interface LegacyHeldBill {
  id: string;
  label: string;
  draft: PosSaleDraft;
  context: HeldCheckoutContext | null;
}

export interface InvalidLegacyHeldBill {
  id: string;
  label: string;
  reason: string;
}

function storageKey(salonId: number, branchId: number): string {
  return `SALON:pos:held-bills:${salonId}:${branchId}`;
}

export function readLegacyHeldBills(salonId: number, branchId: number): LegacyHeldBill[] {
  try {
    const raw = window.localStorage.getItem(storageKey(salonId, branchId));
    if (!raw) return [];
    const value = JSON.parse(raw) as unknown;
    if (!Array.isArray(value)) return [];

    return value.flatMap((candidate) => {
      if (!candidate || typeof candidate !== 'object') return [];
      const bill = candidate as {
        id?: unknown;
        branchId?: unknown;
        label?: unknown;
        draft?: unknown;
        context?: unknown;
      };
      if (
        typeof bill.id !== 'string' ||
        bill.branchId !== branchId ||
        typeof bill.label !== 'string' ||
        !isPosSaleDraft(bill.draft, branchId)
      ) {
        return [];
      }

      return [
        {
          id: bill.id,
          label: bill.label.trim() || 'Held bill',
          draft: bill.draft,
          context: isHeldCheckoutContext(bill.context)
            ? normalizeHeldCheckoutContext(bill.context, bill.draft)
            : null,
        },
      ];
    });
  } catch {
    return [];
  }
}

export function readInvalidLegacyHeldBills(
  salonId: number,
  branchId: number,
): InvalidLegacyHeldBill[] {
  try {
    const raw = window.localStorage.getItem(storageKey(salonId, branchId));
    if (!raw) return [];
    const value = JSON.parse(raw) as unknown;
    if (!Array.isArray(value)) return [];
    return value.flatMap((candidate) => {
      if (!candidate || typeof candidate !== 'object') return [];
      const bill = candidate as Record<string, unknown>;
      if (bill.branchId !== branchId || typeof bill.id !== 'string') return [];
      if (typeof bill.label === 'string' && isPosSaleDraft(bill.draft, branchId)) return [];
      return [
        {
          id: bill.id,
          label: typeof bill.label === 'string' ? bill.label : 'Older held bill',
          reason: 'This older bill has invalid checkout data and cannot be moved to the server.',
        },
      ];
    });
  } catch {
    return [];
  }
}

/** Remove only the server-confirmed legacy record; untouched records keep their original JSON. */
export function removeLegacyHeldBill(salonId: number, branchId: number, legacyId: string): boolean {
  try {
    const key = storageKey(salonId, branchId);
    const raw = window.localStorage.getItem(key);
    if (!raw) return false;
    const value = JSON.parse(raw) as unknown;
    if (!Array.isArray(value)) return false;

    const remaining = value.filter((candidate) => {
      if (!candidate || typeof candidate !== 'object') return true;
      const bill = candidate as { id?: unknown; branchId?: unknown };
      return bill.id !== legacyId || bill.branchId !== branchId;
    });
    if (remaining.length === value.length) return false;
    if (remaining.length === 0) window.localStorage.removeItem(key);
    else window.localStorage.setItem(key, JSON.stringify(remaining));
    return true;
  } catch {
    // Server create is idempotent, so failed local cleanup is safe to retry next launch.
    return false;
  }
}

export function legacyHeldBillIdempotencyKey(
  salonId: number,
  branchId: number,
  legacyId: string,
): string {
  return `legacy-held:${salonId}:${branchId}:${legacyId.slice(0, 96)}`;
}

function isPosSaleDraft(value: unknown, branchId: number): value is PosSaleDraft {
  if (!value || typeof value !== 'object') return false;
  const draft = value as Partial<PosSaleDraft>;
  if (draft.branchId !== branchId || !Array.isArray(draft.lines) || draft.lines.length === 0) {
    return false;
  }
  if (
    typeof draft.guestName !== 'string' ||
    typeof draft.guestMobile !== 'string' ||
    typeof draft.notes !== 'string' ||
    !draft.discount ||
    typeof draft.discount !== 'object'
  ) {
    return false;
  }

  return draft.lines.every((line) =>
    Boolean(
      line &&
        typeof line === 'object' &&
        typeof line.id === 'number' &&
        line.id > 0 &&
        ['SERVICE', 'PRODUCT', 'MEMBERSHIP', 'PACKAGE'].includes(line.type) &&
        typeof line.quantity === 'number' &&
        line.quantity > 0,
    ),
  );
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

    // Schema <= 3 numeric-only keys ko sirf unambiguous item IDs par migrate karte hain.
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
    isCustomerContext(context.customer) &&
    (context.appointmentId === null ||
      (typeof context.appointmentId === 'number' && context.appointmentId > 0)) &&
    isEmployeeRecord(context.lineEmployeeIds) &&
    isDiscountRecord(context.lineDiscounts) &&
    isOverrideRecord(context.lineOverrides) &&
    Array.isArray(context.payments) &&
    context.payments.length <= 10 &&
    context.payments.every(isPaymentDraft) &&
    typeof context.isSplitPaymentOpen === 'boolean'
  );
}

function isCustomerContext(value: unknown): boolean {
  if (value === null) return true;
  if (!value || typeof value !== 'object') return false;
  const customer = value as Record<string, unknown>;
  return (
    typeof customer.id === 'number' &&
    customer.id > 0 &&
    typeof customer.code === 'string' &&
    customer.code.trim().length > 0 &&
    typeof customer.fullName === 'string' &&
    customer.fullName.trim().length > 0 &&
    typeof customer.mobile === 'string'
  );
}

function isEmployeeRecord(value: unknown): value is Record<string, number> {
  return (
    isRecord(value) &&
    Object.entries(value).every(
      ([key, employeeId]) =>
        key.length <= 160 &&
        typeof employeeId === 'number' &&
        Number.isFinite(employeeId) &&
        employeeId > 0,
    )
  );
}

function isDiscountRecord(value: unknown): value is HeldCheckoutContext['lineDiscounts'] {
  return (
    isRecord(value) &&
    Object.entries(value).every(([key, raw]) => {
      if (key.length > 160 || !raw || typeof raw !== 'object') return false;
      const discount = raw as Record<string, unknown>;
      return (
        (discount.calculationMethod === 'AMOUNT' || discount.calculationMethod === 'PERCENTAGE') &&
        typeof discount.valueText === 'string' &&
        discount.valueText.length <= 50 &&
        typeof discount.reason === 'string' &&
        discount.reason.length <= 1000
      );
    })
  );
}

function isOverrideRecord(value: unknown): value is HeldCheckoutContext['lineOverrides'] {
  return (
    isRecord(value) &&
    Object.entries(value).every(([key, raw]) => {
      if (key.length > 160 || !raw || typeof raw !== 'object') return false;
      const override = raw as Record<string, unknown>;
      return (
        typeof override.priceText === 'string' &&
        override.priceText.length <= 50 &&
        typeof override.reason === 'string' &&
        override.reason.length <= 1000
      );
    })
  );
}

function isPaymentDraft(value: unknown): value is HeldCheckoutContext['payments'][number] {
  if (!value || typeof value !== 'object') return false;
  const payment = value as Record<string, unknown>;
  return (
    typeof payment.key === 'string' &&
    payment.key.trim().length > 0 &&
    payment.key.length <= 120 &&
    typeof payment.salonPaymentMethodId === 'number' &&
    Number.isFinite(payment.salonPaymentMethodId) &&
    payment.salonPaymentMethodId > 0 &&
    typeof payment.amountText === 'string' &&
    payment.amountText.length <= 50 &&
    typeof payment.cashTenderedText === 'string' &&
    payment.cashTenderedText.length <= 50 &&
    typeof payment.externalReference === 'string' &&
    payment.externalReference.length <= 200
  );
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return Boolean(value) && typeof value === 'object' && !Array.isArray(value);
}
