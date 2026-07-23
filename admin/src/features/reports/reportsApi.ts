import { apiBaseUrl, apiRequest } from '../../core/apiClient';
import type { OperationalReport } from './reportTypes';

export function getOperationalReport(token: string, from: string, to: string): Promise<OperationalReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<OperationalReport>(`/api/reports/operational?${query}`, { token });
}

export async function exportOperationalReport(token: string, from: string, to: string): Promise<Blob> {
  const query = new URLSearchParams({ from, to });
  const response = await fetch(`${apiBaseUrl}/api/reports/operational/export?${query}`, { headers: { Authorization: `Bearer ${token}` } });
  if (!response.ok) throw new Error('Unable to export report');
  return response.blob();
}
