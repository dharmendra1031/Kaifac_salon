import type { PosInvoice, PosWorkspace } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import type { PosInvoicePage, RefundRow } from './invoiceTypes';

export interface InvoiceListQuery {
  branchId: number;
  from: string;
  page: number;
  search: string;
  to: string;
}

export interface ReturnInvoiceRequest {
  idempotencyKey: string;
  invoiceId: number;
  lines: Array<{
    disposition: string;
    invoiceLineId: number;
    quantity: number;
    reason: string;
    restockQuantity: number;
  }>;
  reason: string;
  refunds: RefundRow[];
}

export interface VoidInvoiceRequest {
  idempotencyKey: string;
  reason: string;
  refunds: RefundRow[];
  versionNumber: number;
}

export function getInvoiceWorkspace(branchId: number, token: string, signal?: AbortSignal) {
  return apiRequest<PosWorkspace>(
    `/api/pos/workspace?branchId=${encodeURIComponent(branchId)}`,
    { signal },
    token,
  );
}

export function getInvoices(query: InvoiceListQuery, token: string) {
  const params = new URLSearchParams({
    branchId: String(query.branchId),
    from: query.from,
    page: String(query.page),
    pageSize: '30',
    to: query.to,
  });
  if (query.search.trim()) params.set('search', query.search.trim());
  return apiRequest<PosInvoicePage>(`/api/pos/invoices?${params}`, {}, token);
}

export function getInvoice(invoiceId: number, token: string) {
  return apiRequest<PosInvoice>(
    `/api/pos/invoices/${encodeURIComponent(invoiceId)}`,
    {},
    token,
  );
}

export function returnInvoice(request: ReturnInvoiceRequest, token: string) {
  return apiRequest<PosInvoice>(
    '/api/pos/returns',
    { method: 'POST', body: JSON.stringify(request) },
    token,
  );
}

export function voidInvoice(invoiceId: number, request: VoidInvoiceRequest, token: string) {
  return apiRequest<PosInvoice>(
    `/api/pos/invoices/${encodeURIComponent(invoiceId)}/void`,
    { method: 'POST', body: JSON.stringify(request) },
    token,
  );
}
