import type { CheckoutSaleRequest } from './checkoutTypes';

export interface StoredPendingSaleCompletion {
  heldBillId: number | null;
  heldBillVersionNumber: number | null;
  idempotencyKey: string;
  payments: Array<{
    salonPaymentMethodId: number;
    amount: number;
    cashTenderedAmount: number | null;
    externalReference: string | null;
    maskedDisplayData: null;
  }>;
  sale: CheckoutSaleRequest;
}

const PENDING_SALE_COMPLETION_PREFIX = 'SALON:pos:pending-sale-completion:';

export function readPendingSaleCompletion(
  sessionIdentity: string,
): StoredPendingSaleCompletion | null {
  if (typeof window === 'undefined') return null;

  try {
    const raw = window.sessionStorage.getItem(storageKey(sessionIdentity));
    if (!raw) return null;
    const value = JSON.parse(raw) as unknown;
    if (!isStoredPendingSaleCompletion(value)) {
      window.sessionStorage.removeItem(storageKey(sessionIdentity));
      return null;
    }
    return value;
  } catch {
    return null;
  }
}

export function writePendingSaleCompletion(
  sessionIdentity: string,
  value: StoredPendingSaleCompletion,
): void {
  if (typeof window === 'undefined') return;
  try {
    window.sessionStorage.setItem(storageKey(sessionIdentity), JSON.stringify(value));
  } catch {
    // Financial request still uses server-side idempotency when browser storage is unavailable.
  }
}

export function clearPendingSaleCompletion(sessionIdentity: string): void {
  if (typeof window === 'undefined') return;
  try {
    window.sessionStorage.removeItem(storageKey(sessionIdentity));
  } catch {
    // Checkout cleanup must continue when browser storage is unavailable.
  }
}

function storageKey(sessionIdentity: string): string {
  return `${PENDING_SALE_COMPLETION_PREFIX}${sessionIdentity}`;
}

function isStoredPendingSaleCompletion(value: unknown): value is StoredPendingSaleCompletion {
  if (!value || typeof value !== 'object') return false;
  const candidate = value as Partial<StoredPendingSaleCompletion>;
  if (
    typeof candidate.idempotencyKey !== 'string' ||
    !candidate.idempotencyKey.trim() ||
    candidate.idempotencyKey.length > 100 ||
    !isNullablePositiveInteger(candidate.heldBillId) ||
    !isNullablePositiveInteger(candidate.heldBillVersionNumber) ||
    !candidate.sale ||
    typeof candidate.sale !== 'object' ||
    !Number.isInteger(candidate.sale.branchId) ||
    candidate.sale.branchId <= 0 ||
    !Array.isArray(candidate.sale.lines) ||
    candidate.sale.lines.length === 0 ||
    candidate.sale.lines.length > 200 ||
    !Array.isArray(candidate.sale.discounts) ||
    candidate.sale.discounts.length > 200 ||
    !Array.isArray(candidate.payments) ||
    candidate.payments.length > 10
  ) {
    return false;
  }

  if ((candidate.heldBillId === null) !== (candidate.heldBillVersionNumber === null)) return false;

  return candidate.payments.every((payment) => {
    if (!payment || typeof payment !== 'object') return false;
    return (
      Number.isInteger(payment.salonPaymentMethodId) &&
      payment.salonPaymentMethodId > 0 &&
      Number.isFinite(payment.amount) &&
      payment.amount > 0 &&
      (payment.cashTenderedAmount === null ||
        (Number.isFinite(payment.cashTenderedAmount) && payment.cashTenderedAmount >= 0)) &&
      (payment.externalReference === null || typeof payment.externalReference === 'string') &&
      payment.maskedDisplayData === null
    );
  });
}

function isNullablePositiveInteger(value: unknown): value is number | null {
  return value === null || (Number.isInteger(value) && Number(value) > 0);
}
