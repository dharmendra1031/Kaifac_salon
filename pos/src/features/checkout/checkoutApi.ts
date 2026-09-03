import type {
  PosAppointmentDetails,
  PosAppointmentPage,
  PosCatalogItem,
  PosCustomerList,
  PosEmployeeSummary,
  PosInvoice,
  PosSaleQuote,
  PosWorkspace,
} from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import type { CheckoutSaleRequest, PaymentDraft } from './checkoutTypes';

export async function loadCheckoutWorkspace(
  accessToken: string,
  branchId: number,
  signal?: AbortSignal,
): Promise<{ catalog: PosCatalogItem[]; workspace: PosWorkspace }> {
  const encodedBranchId = encodeURIComponent(branchId);
  const [workspace, catalog] = await Promise.all([
    apiRequest<PosWorkspace>(
      `/api/pos/workspace?branchId=${encodedBranchId}`,
      { signal },
      accessToken,
    ),
    apiRequest<PosCatalogItem[]>(
      `/api/pos/catalog?branchId=${encodedBranchId}&limit=200`,
      { signal },
      accessToken,
    ),
  ]);
  return { catalog, workspace };
}

export function loadCheckoutAppointments(
  accessToken: string,
  branchId: number,
  localDate: string,
  signal?: AbortSignal,
) {
  const encodedBranchId = encodeURIComponent(branchId);
  const encodedDate = encodeURIComponent(localDate);
  return apiRequest<PosAppointmentPage>(
    `/api/appointments/?branchId=${encodedBranchId}&from=${encodedDate}&to=${encodedDate}&page=1&pageSize=100`,
    { signal },
    accessToken,
  );
}

export function loadCheckoutEmployees(
  accessToken: string,
  branchId: number,
  signal?: AbortSignal,
) {
  return apiRequest<PosEmployeeSummary[]>(
    `/api/employees/?branchId=${encodeURIComponent(branchId)}&includeInactive=false`,
    { signal },
    accessToken,
  );
}

export function searchCheckoutCustomers(
  accessToken: string,
  query: string,
  signal: AbortSignal,
) {
  return apiRequest<PosCustomerList>(
    `/api/customers/?page=1&pageSize=10&search=${encodeURIComponent(query)}`,
    { signal },
    accessToken,
  );
}

export function loadCheckoutAppointment(
  accessToken: string,
  appointmentId: string,
) {
  return apiRequest<PosAppointmentDetails>(
    `/api/appointments/${encodeURIComponent(appointmentId)}`,
    {},
    accessToken,
  );
}

export function searchCheckoutCatalog(
  accessToken: string,
  branchId: number,
  search: string,
) {
  return apiRequest<PosCatalogItem[]>(
    `/api/pos/catalog?branchId=${encodeURIComponent(branchId)}&limit=20&search=${encodeURIComponent(search)}`,
    {},
    accessToken,
  );
}

export function requestCheckoutQuote(
  accessToken: string,
  sale: CheckoutSaleRequest,
) {
  return apiRequest<PosSaleQuote>(
    '/api/pos/quote',
    { method: 'POST', body: JSON.stringify({ sale }) },
    accessToken,
  );
}

export function postCheckoutSale(
  accessToken: string,
  sale: CheckoutSaleRequest,
  payments: Array<{
    salonPaymentMethodId: number;
    amount: number;
    cashTenderedAmount: number | null;
    externalReference: string | null;
    maskedDisplayData: null;
  }>,
  idempotencyKey: string,
) {
  return apiRequest<PosInvoice>('/api/pos/sales', {
    method: 'POST',
    body: JSON.stringify({ sale, payments, idempotencyKey }),
  }, accessToken);
}

/** Keeps the payment draft import visible at this boundary for future API model extraction. */
export type CheckoutPaymentDraft = PaymentDraft;
