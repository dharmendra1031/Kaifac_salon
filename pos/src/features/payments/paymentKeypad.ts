export type PaymentKey = 'clear' | 'backspace' | '.' | `${number}`;

export function isPaymentAmountText(value: string, digits: number): boolean {
  return new RegExp(`^\\d*(?:\\.\\d{0,${digits}})?$`).test(value);
}

export function applyPaymentKey(
  current: string,
  key: PaymentKey,
  digits: number,
  replaceSelected: boolean,
): string {
  if (key === 'clear') return '';
  if (key === 'backspace') return replaceSelected ? '' : current.slice(0, -1);

  const value = replaceSelected ? '' : current;
  if (key === '.') {
    if (digits === 0 || value.includes('.')) return value;
    return value ? `${value}.` : '0.';
  }

  const next = value === '0' ? key : `${value}${key}`;
  const [whole, fraction] = next.split('.');
  if (!/^\d+$/.test(whole) || (fraction !== undefined && fraction.length > digits)) {
    return value;
  }
  return next;
}
