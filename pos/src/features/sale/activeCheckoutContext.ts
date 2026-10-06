import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';

const ACTIVE_CHECKOUT_CONTEXT_PREFIX = 'SALON:pos:active-checkout-context:';

export function readActiveCheckoutContext(branchId: number): HeldCheckoutContext | null {
  if (typeof window === 'undefined' || branchId <= 0) return null;

  try {
    const raw = window.localStorage.getItem(storageKey(branchId));
    if (!raw) return null;
    const value = JSON.parse(raw) as unknown;
    if (!isHeldCheckoutContext(value)) {
      window.localStorage.removeItem(storageKey(branchId));
      return null;
    }
    return value;
  } catch {
    return null;
  }
}

export function writeActiveCheckoutContext(branchId: number, context: HeldCheckoutContext): void {
  if (typeof window === 'undefined' || branchId <= 0) return;
  try {
    window.localStorage.setItem(storageKey(branchId), JSON.stringify(context));
  } catch {
    // Checkout remains usable when private browser storage is unavailable or full.
  }
}

function storageKey(branchId: number): string {
  return `${ACTIVE_CHECKOUT_CONTEXT_PREFIX}${branchId}`;
}

function isHeldCheckoutContext(value: unknown): value is HeldCheckoutContext {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return false;
  const context = value as Partial<HeldCheckoutContext>;

  return (
    isCustomer(context.customer) &&
    isNullablePositiveInteger(context.appointmentId) &&
    isPositiveIntegerRecord(context.lineEmployeeIds, 200) &&
    isDiscountRecord(context.lineDiscounts) &&
    isOverrideRecord(context.lineOverrides) &&
    Array.isArray(context.payments) &&
    context.payments.length <= 10 &&
    context.payments.every(isPayment) &&
    typeof context.isSplitPaymentOpen === 'boolean' &&
    (context.invoiceReservationKey === undefined ||
      context.invoiceReservationKey === null ||
      (typeof context.invoiceReservationKey === 'string' &&
        context.invoiceReservationKey.length > 0 &&
        context.invoiceReservationKey.length <= 100)) &&
    (context.reservationOwnerUserId === undefined ||
      context.reservationOwnerUserId === null ||
      isPositiveInteger(context.reservationOwnerUserId)) &&
    (context.reservationPosNo === undefined ||
      context.reservationPosNo === null ||
      isPositiveInteger(context.reservationPosNo))
  );
}

function isCustomer(value: unknown): boolean {
  if (value === null) return true;
  if (!value || typeof value !== 'object' || Array.isArray(value)) return false;
  const customer = value as Record<string, unknown>;
  return (
    isPositiveInteger(customer.id) &&
    typeof customer.code === 'string' &&
    customer.code.trim().length > 0 &&
    customer.code.length <= 100 &&
    typeof customer.fullName === 'string' &&
    customer.fullName.trim().length > 0 &&
    customer.fullName.length <= 200 &&
    typeof customer.mobile === 'string' &&
    customer.mobile.length <= 30
  );
}

function isPositiveIntegerRecord(value: unknown, max: number): value is Record<string, number> {
  if (!isRecord(value)) return false;
  const entries = Object.entries(value);
  return (
    entries.length <= max &&
    entries.every(([key, id]) => key.length <= 160 && isPositiveInteger(id))
  );
}

function isDiscountRecord(value: unknown): value is HeldCheckoutContext['lineDiscounts'] {
  if (!isRecord(value)) return false;
  const entries = Object.entries(value);
  return (
    entries.length <= 200 &&
    entries.every(([key, raw]) => {
      if (key.length > 160 || !isRecord(raw)) return false;
      return (
        (raw.calculationMethod === 'AMOUNT' || raw.calculationMethod === 'PERCENTAGE') &&
        typeof raw.valueText === 'string' &&
        raw.valueText.length <= 50 &&
        typeof raw.reason === 'string' &&
        raw.reason.length <= 1000
      );
    })
  );
}

function isOverrideRecord(value: unknown): value is HeldCheckoutContext['lineOverrides'] {
  if (!isRecord(value)) return false;
  const entries = Object.entries(value);
  return (
    entries.length <= 200 &&
    entries.every(([key, raw]) => {
      if (key.length > 160 || !isRecord(raw)) return false;
      return (
        typeof raw.priceText === 'string' &&
        raw.priceText.length <= 50 &&
        typeof raw.reason === 'string' &&
        raw.reason.length <= 1000
      );
    })
  );
}

function isPayment(value: unknown): value is HeldCheckoutContext['payments'][number] {
  if (!isRecord(value)) return false;
  return (
    typeof value.key === 'string' &&
    value.key.trim().length > 0 &&
    value.key.length <= 120 &&
    isPositiveInteger(value.salonPaymentMethodId) &&
    typeof value.amountText === 'string' &&
    value.amountText.length <= 50 &&
    typeof value.cashTenderedText === 'string' &&
    value.cashTenderedText.length <= 50 &&
    typeof value.externalReference === 'string' &&
    value.externalReference.length <= 200
  );
}

function isNullablePositiveInteger(value: unknown): value is number | null {
  return value === null || isPositiveInteger(value);
}

function isPositiveInteger(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value > 0;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return Boolean(value) && typeof value === 'object' && !Array.isArray(value);
}
