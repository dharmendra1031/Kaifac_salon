export function formatDate(value: string | null | undefined): string {
  if (!value) return '';
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  return match ? `${match[3]}-${match[2]}-${match[1]}` : value;
}

// Keep the original timezone and change only how its date is displayed.
export function formatTimestamp(value: string, timeZone?: string, includeTime = true): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  const parts = new Intl.DateTimeFormat('en-GB', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    timeZone,
    ...(includeTime ? { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' } : {}),
  }).formatToParts(date);
  const part = (name: Intl.DateTimeFormatPartTypes) =>
    parts.find((item) => item.type === name)?.value ?? '';
  const formatted = `${part('day')}-${part('month')}-${part('year')}`;
  return includeTime ? `${formatted} ${part('hour')}:${part('minute')}` : formatted;
}

export function formatDateInput(value: string, withTime = false): string {
  if (!value) return '';
  return withTime ? `${formatDate(value.slice(0, 10))} ${value.slice(11, 16)}` : formatDate(value);
}

export function parseDateInput(value: string, withTime = false): string | null {
  const match = (
    withTime ? /^(\d{2})-(\d{2})-(\d{4}) (\d{2}):(\d{2})$/ : /^(\d{2})-(\d{2})-(\d{4})$/
  ).exec(value);
  if (!match) return null;
  const [, day = '', month = '', year = '', hour = '00', minute = '00'] = match;
  const date = new Date(0);
  date.setUTCFullYear(Number(year), Number(month) - 1, Number(day));
  if (
    Number(year) < 1 ||
    date.getUTCFullYear() !== Number(year) ||
    date.getUTCMonth() + 1 !== Number(month) ||
    date.getUTCDate() !== Number(day) ||
    Number(hour) > 23 ||
    Number(minute) > 59
  )
    return null;
  const iso = `${year}-${month}-${day}`;
  return withTime ? `${iso}T${hour}:${minute}` : iso;
}

export function maskDateInput(value: string, withTime = false): string {
  const digits = value
    .replace(/[٠-٩]/g, (digit) => String(digit.charCodeAt(0) - 1632))
    .replace(/[۰-۹]/g, (digit) => String(digit.charCodeAt(0) - 1776))
    .replace(/\D/g, '')
    .slice(0, withTime ? 12 : 8);
  let result = digits.slice(0, 2);
  if (digits.length > 2) result += '-' + digits.slice(2, 4);
  if (digits.length > 4) result += '-' + digits.slice(4, 8);
  if (digits.length > 8) result += ' ' + digits.slice(8, 10);
  if (digits.length > 10) result += ':' + digits.slice(10, 12);
  return result;
}
