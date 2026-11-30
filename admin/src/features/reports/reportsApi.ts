import { apiBlobRequest, apiRequest } from '../../core/apiClient';
import type {
  BranchPerformanceReport,
  DiscountPerformanceReport,
  DayClosingReport,
  OperationalReport,
  PaymentReconciliationReport,
  RefundReconciliationReport,
  ReportCategory,
  ReportFilterOptions,
  ReportFilterSelection,
  SalesPerformanceReport,
  TabularReport,
  TaxSummaryReport,
} from './reportTypes';

export function getDayClosingReport(
  token: string,
  date: string,
  branchId: number,
  registerSessionId: number | null,
): Promise<DayClosingReport> {
  const query = new URLSearchParams({ date, branchId: String(branchId) });
  if (registerSessionId !== null) query.set('registerSessionId', String(registerSessionId));
  return apiRequest<DayClosingReport>(`/api/reports/day-closing?${query}`, { token });
}

export function getDayClosingPdf(
  token: string,
  date: string,
  branchId: number,
  registerSessionId: number | null,
  language: 'en' | 'ar',
): Promise<Blob> {
  const query = new URLSearchParams({ date, branchId: String(branchId), language });
  if (registerSessionId !== null) query.set('registerSessionId', String(registerSessionId));
  return apiBlobRequest(`/api/reports/day-closing/pdf?${query}`, { token });
}

export function getReportCatalog(token: string): Promise<ReportCategory[]> {
  return apiRequest<ReportCategory[]>('/api/reports/catalog', { token });
}

export function getReportFilterOptions(
  token: string,
  reportKey: string,
  from: string,
  to: string,
  asOfUtc: string,
  branchId: number | null = null,
): Promise<ReportFilterOptions> {
  const query = new URLSearchParams({ reportKey, from, to, asOfUtc });
  if (branchId !== null) query.set('branchId', String(branchId));
  return apiRequest<ReportFilterOptions>(`/api/reports/filter-options?${query}`, { token });
}

function appendReportFilters(
  query: URLSearchParams,
  filters: ReportFilterSelection = {},
): void {
  if (filters.invoiceId != null) query.set('invoiceId', String(filters.invoiceId));
  if (filters.serviceId != null) query.set('serviceId', String(filters.serviceId));
  if (filters.employeeId != null) query.set('employeeId', String(filters.employeeId));
  if (filters.customerId != null) query.set('customerId', String(filters.customerId));
  if (filters.productId != null) query.set('productId', String(filters.productId));
  if (filters.paymentMethodCode) query.set('paymentMethodCode', filters.paymentMethodCode);
}
export function getBranchPerformance(
  token: string,
  from: string,
  to: string,
): Promise<BranchPerformanceReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<BranchPerformanceReport>(`/api/reports/branch-performance?${query}`, { token });
}
export function getTaxSummary(token: string, from: string, to: string): Promise<TaxSummaryReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<TaxSummaryReport>(`/api/reports/tax-summary?${query}`, { token });
}
export function getDiscountPerformance(
  token: string,
  from: string,
  to: string,
): Promise<DiscountPerformanceReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<DiscountPerformanceReport>(`/api/reports/discount-performance?${query}`, {
    token,
  });
}
export function getPaymentReconciliation(
  token: string,
  from: string,
  to: string,
): Promise<PaymentReconciliationReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<PaymentReconciliationReport>(`/api/reports/payment-reconciliation?${query}`, {
    token,
  });
}
export function getRefundReconciliation(
  token: string,
  from: string,
  to: string,
): Promise<RefundReconciliationReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<RefundReconciliationReport>(`/api/reports/refund-reconciliation?${query}`, {
    token,
  });
}
export function getSalesPerformance(
  token: string,
  from: string,
  to: string,
): Promise<SalesPerformanceReport> {
  const query = new URLSearchParams({ from, to });
  return apiRequest<SalesPerformanceReport>(`/api/reports/sales-performance?${query}`, { token });
}
export function getTabularReport(
  token: string,
  reportKey: string,
  from: string,
  to: string,
  asOfUtc: string,
  page: number,
  pageSize: number,
  view: 'summary' | 'details' = 'summary',
  branchId: number | null = null,
  filters: ReportFilterSelection = {},
): Promise<TabularReport> {
  const query = new URLSearchParams({
    from,
    to,
    asOfUtc,
    page: String(page),
    pageSize: String(pageSize),
    view,
  });
  if (branchId !== null) query.set('branchId', String(branchId));
  appendReportFilters(query, filters);
  return apiRequest<TabularReport>(
    `/api/reports/detail/${encodeURIComponent(reportKey)}?${query}`,
    { token },
  );
}

export function getOperationalReport(
  token: string,
  from: string,
  to: string,
  branchId: number | null = null,
  signal?: AbortSignal,
): Promise<OperationalReport> {
  const query = new URLSearchParams({ from, to });
  if (branchId !== null) query.set('branchId', String(branchId));
  return apiRequest<OperationalReport>(`/api/reports/operational?${query}`, { token, signal });
}

export function exportOperationalReport(token: string, from: string, to: string): Promise<Blob> {
  const query = new URLSearchParams({ from, to });
  return apiBlobRequest(`/api/reports/operational/export?${query}`, { token });
}

export function exportReport(
  token: string,
  reportKey: string,
  from: string,
  to: string,
  asOfUtc: string,
  view: 'summary' | 'details' = 'summary',
  branchId: number | null = null,
  filters: ReportFilterSelection = {},
): Promise<Blob> {
  const query = new URLSearchParams({ from, to, asOfUtc, view });
  if (branchId !== null) query.set('branchId', String(branchId));
  appendReportFilters(query, filters);
  return apiBlobRequest(`/api/reports/export/${encodeURIComponent(reportKey)}?${query}`, { token });
}

export function printReport(
  token: string,
  reportKey: string,
  from: string,
  to: string,
  asOfUtc: string,
  view: 'summary' | 'details',
  language: 'en' | 'ar',
  branchId: number | null = null,
  filters: ReportFilterSelection = {},
): Promise<Blob> {
  const query = new URLSearchParams({
    from,
    to,
    asOfUtc,
    view,
    language,
  });
  if (branchId !== null) query.set('branchId', String(branchId));
  appendReportFilters(query, filters);

  return apiBlobRequest(`/api/reports/print/${encodeURIComponent(reportKey)}?${query}`, { token });
}
