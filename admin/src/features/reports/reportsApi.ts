import { apiBaseUrl, apiRequest } from '../../core/apiClient';
import type { BranchPerformanceReport, DiscountPerformanceReport, OperationalReport, PaymentReconciliationReport, RefundReconciliationReport, ReportCategory, SalesPerformanceReport, TabularReport, TaxSummaryReport } from './reportTypes';

export function getReportCatalog(token: string): Promise<ReportCategory[]> {
  return apiRequest<ReportCategory[]>('/api/reports/catalog', { token });
}
export function getBranchPerformance(token: string, from: string, to: string): Promise<BranchPerformanceReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<BranchPerformanceReport>(`/api/reports/branch-performance?${query}`, { token });
}
export function getTaxSummary(token: string, from: string, to: string): Promise<TaxSummaryReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<TaxSummaryReport>(`/api/reports/tax-summary?${query}`, { token });
}
export function getDiscountPerformance(token: string, from: string, to: string): Promise<DiscountPerformanceReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<DiscountPerformanceReport>(`/api/reports/discount-performance?${query}`, { token });
}
export function getPaymentReconciliation(token: string, from: string, to: string): Promise<PaymentReconciliationReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<PaymentReconciliationReport>(`/api/reports/payment-reconciliation?${query}`, { token });
}
export function getRefundReconciliation(token: string, from: string, to: string): Promise<RefundReconciliationReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<RefundReconciliationReport>(`/api/reports/refund-reconciliation?${query}`, { token });
}
export function getSalesPerformance(token: string, from: string, to: string): Promise<SalesPerformanceReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<SalesPerformanceReport>(`/api/reports/sales-performance?${query}`, { token });
}
export function getTabularReport(token: string, reportKey: string, from: string, to: string, page: number, pageSize: number): Promise<TabularReport> {
  const query = new URLSearchParams({ from, to, page: String(page), pageSize: String(pageSize) });
  return apiRequest<TabularReport>(`/api/reports/detail/${encodeURIComponent(reportKey)}?${query}`, { token });
}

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
export async function exportReport(token: string, reportKey: string, from: string, to: string): Promise<Blob> {
  const query = new URLSearchParams({ from, to });
  const response = await fetch(`${apiBaseUrl}/api/reports/export/${encodeURIComponent(reportKey)}?${query}`, { headers: { Authorization: `Bearer ${token}` } });
  if (!response.ok) throw new Error('Unable to export report');
  return response.blob();
}
