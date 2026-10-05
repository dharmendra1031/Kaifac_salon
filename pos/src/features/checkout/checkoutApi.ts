import type {
  PosCatalogItem,
  PosCustomerList,
  PosCustomerSummary,
  PosEmployeeSummary,
  PosInvoice,
  PosSaleQuote,
  PosWorkspace,
} from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import type { CheckoutSaleRequest } from './checkoutTypes';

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

export function loadCheckoutEmployees(accessToken: string, branchId: number, signal?: AbortSignal) {
  return apiRequest<PosEmployeeSummary[]>(
    `/api/pos/employees?branchId=${encodeURIComponent(branchId)}`,
    { signal },
    accessToken,
  );
}

export async function searchCheckoutCustomers(
  accessToken: string,
  query: string,
  signal: AbortSignal,
): Promise<PosCustomerList> {
  const items = await apiRequest<PosCustomerSummary[]>(
    `/api/pos/customers?search=${encodeURIComponent(query)}&limit=10`,
    { signal },
    accessToken,
  );
  return customerList(items);
}

export function requestCheckoutQuote(accessToken: string, sale: CheckoutSaleRequest) {
  return apiRequest<PosSaleQuote>(
    '/api/pos/quote',
    { method: 'POST', body: JSON.stringify({ sale }) },
    accessToken,
  );
}

export function reserveCheckoutInvoiceNumber(
  accessToken: string,
  branchId: number,
  idempotencyKey: string,
) {
  return apiRequest<{ invoiceNumber: string }>(
    '/api/pos/invoice-number/reserve',
    { method: 'POST', body: JSON.stringify({ branchId, idempotencyKey }) },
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
  heldBillId: number | null,
  heldBillVersionNumber: number | null,
) {
  return apiRequest<PosInvoice>(
    '/api/pos/sales',
    {
      method: 'POST',
      body: JSON.stringify({
        sale,
        payments,
        idempotencyKey,
        heldBillId,
        heldBillVersionNumber,
      }),
    },
    accessToken,
  );
}

function customerList(items: PosCustomerSummary[]): PosCustomerList {
  return {
    items,
    page: 1,
    pageSize: items.length,
    totalCount: items.length,
    totalPages: items.length === 0 ? 0 : 1,
  };
}
