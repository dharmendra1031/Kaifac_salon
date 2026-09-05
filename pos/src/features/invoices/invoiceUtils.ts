import { ApiError } from '../../shared/api/apiClient';
import type { PosLocale } from '../../core/locale';
import type { PosInvoice } from '../../core/types';
import type { InvoiceCopy, RefundRow } from './invoiceTypes';

export function allocateRefunds(
  invoice: PosInvoice,
  amount: number,
  reference: string,
  copy: InvoiceCopy,
): RefundRow[] {
  const digits = invoice.totals.currencyDecimalDigits;
  let remaining = roundCurrency(amount, digits);
  const rows: RefundRow[] = [];

  for (const payment of invoice.payments) {
    if (remaining <= 0) break;
    const refundable = roundCurrency(payment.refundableAmount, digits);
    if (refundable <= 0) continue;
    const rowAmount = roundCurrency(Math.min(remaining, refundable), digits);
    if (rowAmount <= 0) continue;
    const isCash = payment.methodCode.trim().toUpperCase() === 'CASH';
    if (!isCash && !reference.trim()) throw new Error(copy.referenceRequired);
    rows.push({
      parentPaymentId: payment.id,
      salonPaymentMethodId: payment.salonPaymentMethodId,
      amount: rowAmount,
      externalReference: isCash ? null : reference.trim(),
      maskedDisplayData: null,
    });
    remaining = roundCurrency(remaining - rowAmount, digits);
  }

  if (remaining !== 0) throw new Error(copy.paymentMethodUnavailable);
  return rows;
}

export function safeNumber(value: string | undefined): number {
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : 0;
}

export function roundCurrency(value: number, digits: number): number {
  const factor = 10 ** digits;
  return Math.round((value + Number.EPSILON) * factor) / factor;
}

export function shiftDate(date: string, days: number): string {
  const value = new Date(`${date}T00:00:00Z`);
  value.setUTCDate(value.getUTCDate() + days);
  return value.toISOString().slice(0, 10);
}

export function createKey(prefix: string): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return `${prefix}-${crypto.randomUUID()}`;
  }
  return `${prefix}-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

export function formatMoney(value: number, currency: string, locale: PosLocale): string {
  try {
    const numberLocale = locale === 'ar' ? 'ar-KW' : locale === 'hi' ? 'hi-IN' : 'en-KW';
    return new Intl.NumberFormat(numberLocale, {
      style: 'currency',
      currency,
    }).format(value);
  } catch {
    return `${currency} ${value.toFixed(2)}`;
  }
}

export function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    return Object.values(error.fieldErrors).flat()[0] ?? error.message;
  }
  return error instanceof Error ? error.message : fallback;
}

export function focusableElements(container: HTMLElement | null): HTMLElement[] {
  if (!container) return [];
  const selector = [
    'a[href]',
    'button:not([disabled])',
    'input:not([disabled])',
    'select:not([disabled])',
    'textarea:not([disabled])',
    '[tabindex]:not([tabindex="-1"])',
  ].join(',');
  return Array.from(container.querySelectorAll<HTMLElement>(selector)).filter(
    (element) => element.getClientRects().length > 0,
  );
}
