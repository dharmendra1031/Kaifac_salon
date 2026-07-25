import type { PosDiscountMethod } from '../../core/types';

export const POS_UI_STATE_CHANGED_EVENT = 'kaifac:pos:ui-state-changed';

const UI_STATE_STORAGE_PREFIX = 'kaifac:pos:ui-state:';

export type SelectedCustomer = {
  id: string;
  code: string;
  fullName: string;
  mobile: string;
};

export type LineDiscountDraft = {
  calculationMethod: PosDiscountMethod;
  valueText: string;
  reason: string;
};

export type LineOverrideDraft = {
  priceText: string;
  reason: string;
};

export type PaymentDraft = {
  key: string;
  salonPaymentMethodId: string;
  amountText: string;
  cashTenderedText: string;
  externalReference: string;
};

export type PosSaleUiState = {
  branchId: string;
  selectedCustomer: SelectedCustomer | null;
  selectedAppointmentId: string;
  lineEmployeeIds: Record<string, string>;
  lineDiscounts: Record<string, LineDiscountDraft>;
  lineOverrides: Record<string, LineOverrideDraft>;
  payments: PaymentDraft[];
};

export function posUiStateStorageKey(branchId: string): string {
  return `${UI_STATE_STORAGE_PREFIX}${branchId.trim()}`;
}

export function emptyPosSaleUiState(branchId: string): PosSaleUiState {
  return {
    branchId: branchId.trim(),
    selectedCustomer: null,
    selectedAppointmentId: '',
    lineEmployeeIds: {},
    lineDiscounts: {},
    lineOverrides: {},
    payments: [],
  };
}

export function readStoredPosUiState(branchId: string): PosSaleUiState | null {
  const normalized = branchId.trim();
  if (!normalized || typeof window === 'undefined') return null;

  try {
    const raw = window.localStorage.getItem(posUiStateStorageKey(normalized));
    if (!raw) return null;
    return sanitizeUiState(JSON.parse(raw) as unknown, normalized);
  } catch {
    return null;
  }
}

export function writeStoredPosUiState(state: PosSaleUiState): void {
  if (typeof window === 'undefined' || !state.branchId.trim()) return;
  try {
    window.localStorage.setItem(posUiStateStorageKey(state.branchId), JSON.stringify(state));
    window.dispatchEvent(new CustomEvent<PosSaleUiState>(POS_UI_STATE_CHANGED_EVENT, {
      detail: state,
    }));
  } catch {
    // Billing remains usable when browser storage is blocked or full.
  }
}

export function clearStoredPosUiState(branchId: string): void {
  if (typeof window === 'undefined') return;
  try {
    window.localStorage.removeItem(posUiStateStorageKey(branchId));
    window.dispatchEvent(new CustomEvent<PosSaleUiState>(POS_UI_STATE_CHANGED_EVENT, {
      detail: emptyPosSaleUiState(branchId),
    }));
  } catch {
    // Billing remains usable when browser storage is blocked.
  }
}

function sanitizeUiState(value: unknown, branchId: string): PosSaleUiState | null {
  if (!value || typeof value !== 'object') return null;
  const candidate = value as Partial<PosSaleUiState>;
  if (candidate.branchId !== branchId) return null;

  return {
    branchId,
    selectedCustomer: sanitizeCustomer(candidate.selectedCustomer),
    selectedAppointmentId: stringValue(candidate.selectedAppointmentId),
    lineEmployeeIds: sanitizeStringRecord(candidate.lineEmployeeIds),
    lineDiscounts: sanitizeDiscountRecord(candidate.lineDiscounts),
    lineOverrides: sanitizeOverrideRecord(candidate.lineOverrides),
    payments: sanitizePayments(candidate.payments),
  };
}

function sanitizeCustomer(value: unknown): SelectedCustomer | null {
  if (!value || typeof value !== 'object') return null;
  const customer = value as Partial<SelectedCustomer>;
  if (
    typeof customer.id !== 'string' || !customer.id ||
    typeof customer.code !== 'string' ||
    typeof customer.fullName !== 'string' || !customer.fullName ||
    typeof customer.mobile !== 'string'
  ) return null;
  return {
    id: customer.id,
    code: customer.code,
    fullName: customer.fullName,
    mobile: customer.mobile,
  };
}

function sanitizeStringRecord(value: unknown): Record<string, string> {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return {};
  return Object.fromEntries(Object.entries(value)
    .filter(([key, item]) => Boolean(key) && typeof item === 'string'));
}

function sanitizeDiscountRecord(value: unknown): Record<string, LineDiscountDraft> {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return {};
  return Object.fromEntries(Object.entries(value).flatMap(([key, item]) => {
    if (!item || typeof item !== 'object' || !key) return [];
    const discount = item as Partial<LineDiscountDraft>;
    return [[key, {
      calculationMethod: discount.calculationMethod === 'PERCENTAGE' ? 'PERCENTAGE' : 'AMOUNT',
      valueText: stringValue(discount.valueText),
      reason: stringValue(discount.reason),
    }]];
  }));
}

function sanitizeOverrideRecord(value: unknown): Record<string, LineOverrideDraft> {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return {};
  return Object.fromEntries(Object.entries(value).flatMap(([key, item]) => {
    if (!item || typeof item !== 'object' || !key) return [];
    const override = item as Partial<LineOverrideDraft>;
    return [[key, {
      priceText: stringValue(override.priceText),
      reason: stringValue(override.reason),
    }]];
  }));
}

function sanitizePayments(value: unknown): PaymentDraft[] {
  if (!Array.isArray(value)) return [];
  return value.flatMap((item) => {
    if (!item || typeof item !== 'object') return [];
    const payment = item as Partial<PaymentDraft>;
    if (
      typeof payment.key !== 'string' || !payment.key ||
      typeof payment.salonPaymentMethodId !== 'string' || !payment.salonPaymentMethodId
    ) return [];
    return [{
      key: payment.key,
      salonPaymentMethodId: payment.salonPaymentMethodId,
      amountText: stringValue(payment.amountText),
      cashTenderedText: stringValue(payment.cashTenderedText),
      externalReference: stringValue(payment.externalReference),
    }];
  }).slice(0, 10);
}

function stringValue(value: unknown): string {
  return typeof value === 'string' ? value : '';
}
