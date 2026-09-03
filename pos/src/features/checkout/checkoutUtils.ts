import { ApiError } from '../../shared/api/apiClient';
import type { PosCatalogItem, PosItemType } from '../../core/types';
import type { CheckoutCopy } from './checkoutTypes';

export function formatMoney(value: number, currency: string, digits: number): string {
  try {
    return new Intl.NumberFormat(undefined, {
      style: currency ? 'currency' : 'decimal',
      currency: currency || undefined,
      minimumFractionDigits: digits,
      maximumFractionDigits: digits,
    }).format(value);
  } catch {
    return `${currency} ${value.toFixed(digits)}`.trim();
  }
}

export function safeNumber(value: string): number {
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : 0;
}

export function roundCurrency(value: number, digits: number): number {
  const factor = 10 ** digits;
  return Math.round((value + Number.EPSILON) * factor) / factor;
}

export function createKey(prefix: string): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return `${prefix}-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

export function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    const fieldMessage = Object.values(error.fieldErrors).flat()[0];
    return fieldMessage ?? error.message;
  }
  return error instanceof Error ? error.message : fallback;
}

export function isAbortError(error: unknown): boolean {
  return error instanceof ApiError && (
    error.title === 'Request cancelled' ||
    error.status === 0 && error.message.includes('cancelled')
  );
}

export function omitKey<T extends Record<string, unknown>>(
  record: T,
  key: string | number,
): T {
  const next = { ...record };
  delete next[key];
  return next;
}

export function updateNumberRecord<T extends Record<string, number>>(
  record: T,
  key: number,
  value: number | null,
): T {
  if (value) return { ...record, [key]: value };
  return omitKey(record, key);
}

export function pruneRecord<T extends Record<string, unknown>>(
  record: T,
  allowed: Set<number>,
): T {
  const next = {} as T;
  Object.entries(record).forEach(([key, value]) => {
    if (allowed.has(Number(key))) {
      (next as Record<string, unknown>)[key] = value;
    }
  });
  return next;
}

export function mergeCatalogItems(
  current: PosCatalogItem[],
  incoming: PosCatalogItem[],
): PosCatalogItem[] {
  if (incoming.length === 0) return current;
  const merged = new Map(
    current.map((item) => [`${item.type}:${item.id}`, item] as const),
  );
  incoming.forEach((item) => merged.set(`${item.type}:${item.id}`, item));
  return Array.from(merged.values());
}

export function catalogTypeLabel(type: PosItemType, copy: CheckoutCopy): string {
  if (type === 'SERVICE') return copy.service;
  if (type === 'PRODUCT') return copy.product;
  if (type === 'MEMBERSHIP') return copy.membership;
  return copy.package;
}
