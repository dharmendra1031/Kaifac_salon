import type {
  PosCatalogItem,
  PosCustomerList,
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
    `/api/employees/?branchId=${encodeURIComponent(branchId)}&includeInactive=false`,
    { signal },
    accessToken,
  );
}

export function searchCheckoutCustomers(accessToken: string, query: string, signal: AbortSignal) {
  return apiRequest<PosCustomerList>(
    `/api/customers/?page=1&pageSize=10&search=${encodeURIComponent(query)}`,
    { signal },
    accessToken,
  );
}

export function requestCheckoutQuote(accessToken: string, sale: CheckoutSaleRequest) {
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
