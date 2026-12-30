import { formatDate } from '../../../../shared/dateFormat.ts';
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

export function formatPosBusinessDate(date: string): string {
  return formatDate(date);
}
