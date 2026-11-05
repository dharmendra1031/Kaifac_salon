import { apiRequest } from '../../shared/api/apiClient.ts';

export function formatDayClosingDate(date: string): string {
  return /^\d{4}-\d{2}-\d{2}$/.test(date) ? date.split('-').reverse().join('-') : date;
}

export function openDayClosingDatePicker(
  picker: (Pick<HTMLInputElement, 'focus' | 'click'> & { showPicker?: () => void }) | null,
): void {
  if (!picker) return;
  try {
    if (typeof picker.showPicker === 'function') {
      picker.showPicker();
      return;
    }
  } catch {
    // Fall back to focusing the input if this browser blocks its native picker.
  }
  picker.focus();
  picker.click();
}

export interface DayClosingPrintSelection {
  branchId: number;
  date: string;
  registerSessionId: string;
  format: 'a4' | '80mm';
  language: 'en' | 'ar';
  view?: 'summary' | 'details';
}

export async function openDayClosingPdf(
  preview: Window,
  selection: DayClosingPrintSelection,
  accessToken: string,
  request: typeof apiRequest = apiRequest,
): Promise<void> {
  const query = new URLSearchParams({
    date: selection.date,
    branchId: String(selection.branchId),
    format: selection.format,
    language: selection.language,
  });
  if (selection.registerSessionId) query.set('registerSessionId', selection.registerSessionId);
  if (selection.view) query.set('view', selection.view);

  try {
    const pdf = await request<Blob>(
      `/api/reports/day-closing/pdf?${query}`,
      { headers: { Accept: 'application/pdf' } },
      accessToken,
    );
    if (preview.closed) return;
    if (!(pdf instanceof Blob) || pdf.type !== 'application/pdf') {
      throw new Error('The server did not return a valid report PDF.');
    }
    const url = URL.createObjectURL(pdf);
    preview.location.replace(url);
    window.setTimeout(() => URL.revokeObjectURL(url), 300000);
  } catch (caught) {
    if (!preview.closed) preview.close();
    throw caught;
  }
}
