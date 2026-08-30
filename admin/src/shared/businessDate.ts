// Business dates ko browser timezone se nahi, selected salon branch timezone se nikalna hai.
// Isse Kuwait branch ko India/remote browser se use karne par date boundary galat nahi hogi.
export function businessDateValue(timeZoneId: string, instant = new Date()): string {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: timeZoneId,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(instant);

  const year = parts.find((part) => part.type === 'year')?.value;
  const month = parts.find((part) => part.type === 'month')?.value;
  const day = parts.find((part) => part.type === 'day')?.value;
  if (!year || !month || !day) {
    throw new Error(`Unable to resolve business date for timezone '${timeZoneId}'.`);
  }

  return `${year}-${month}-${day}`;
}

export function addBusinessDays(value: string, days: number): string {
  const [year, month, day] = value.split('-').map(Number);
  if (!year || !month || !day) throw new Error(`Invalid business date '${value}'.`);

  const date = new Date(Date.UTC(year, month - 1, day));
  date.setUTCDate(date.getUTCDate() + days);
  return `${date.getUTCFullYear()}-${String(date.getUTCMonth() + 1).padStart(2, '0')}-${String(date.getUTCDate()).padStart(2, '0')}`;
}

export function businessMonthStart(value: string): string {
  const [year, month] = value.split('-');
  if (!year || !month) throw new Error(`Invalid business date '${value}'.`);
  return `${year}-${month}-01`;
}
