import { apiRequest } from '../../core/apiClient';
import type {
  BarcodeLabel,
  GoodsReceiptDetails,
  GoodsReceiptSummary,
  InventoryBalancePageResult,
  InventoryPurchaseOptions,
  InventoryTransferDetails,
  InventoryTransferSummary,
  PageResult,
  PurchaseOrderDetails,
  PurchaseOrderSummary,
  SaveGoodsReceiptPayload,
  SavePurchaseOrderPayload,
  SaveSupplierPayload,
  SaveTransferPayload,
  StockMovement,
  SupplierDetails,
  SupplierSummary,
} from './inventoryTypes';

function queryString(values: Record<string, string | number | boolean | null | undefined>): string {
  const query = new URLSearchParams();
  Object.entries(values).forEach(([key, value]) => {
    if (value !== null && value !== undefined && String(value).length > 0) {
      query.set(key, String(value));
    }
  });
  return query.toString();
}

export function getInventoryOptions(
  token: string,
  branchId: string,
): Promise<InventoryPurchaseOptions> {
  return apiRequest(`/api/purchase/options?${queryString({ branchId })}`, { token });
}

export function getSuppliers(
  token: string,
  filters: { search?: string; isActive?: boolean; page?: number; pageSize?: number },
): Promise<PageResult<SupplierSummary>> {
  return apiRequest(
    `/api/purchase/suppliers?${queryString({
      search: filters.search?.trim(),
      isActive: filters.isActive,
      page: filters.page ?? 1,
      pageSize: filters.pageSize ?? 100,
    })}`,
    { token },
  );
}

export function getSupplier(token: string, id: number): Promise<SupplierDetails> {
  return apiRequest(`/api/purchase/suppliers/${id}`, { token });
}

export function createSupplier(
  token: string,
  payload: SaveSupplierPayload,
): Promise<SupplierDetails> {
  return apiRequest('/api/purchase/suppliers', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateSupplier(
  token: string,
  id: number,
  payload: SaveSupplierPayload,
): Promise<SupplierDetails> {
  return apiRequest(`/api/purchase/suppliers/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function setSupplierStatus(
  token: string,
  supplier: SupplierDetails,
): Promise<SupplierDetails> {
  return apiRequest(`/api/purchase/suppliers/${supplier.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !supplier.isActive,
      versionNumber: supplier.versionNumber,
    }),
  });
}

export function getPurchaseOrders(
  token: string,
  filters: {
    branchId?: string | number;
    supplierId?: string | number;
    from: string;
    to: string;
    status?: string;
    search?: string;
    page?: number;
    pageSize?: number;
  },
): Promise<PageResult<PurchaseOrderSummary>> {
  return apiRequest(
    `/api/purchase/orders?${queryString({
      ...filters,
      page: filters.page ?? 1,
      pageSize: filters.pageSize ?? 100,
    })}`,
    { token },
  );
}

export function getPurchaseOrder(token: string, id: number): Promise<PurchaseOrderDetails> {
  return apiRequest(`/api/purchase/orders/${id}`, { token });
}

export function createPurchaseOrder(
  token: string,
  payload: SavePurchaseOrderPayload,
): Promise<PurchaseOrderDetails> {
  return apiRequest('/api/purchase/orders', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updatePurchaseOrder(
  token: string,
  id: number,
  payload: SavePurchaseOrderPayload,
): Promise<PurchaseOrderDetails> {
  return apiRequest(`/api/purchase/orders/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export type PurchaseOrderAction = 'submit' | 'approve' | 'reject' | 'cancel' | 'close';

export function changePurchaseOrderStatus(
  token: string,
  order: PurchaseOrderDetails,
  action: PurchaseOrderAction,
  reason: string | null = null,
): Promise<PurchaseOrderDetails> {
  return apiRequest(`/api/purchase/orders/${order.id}/${action}`, {
    token,
    method: 'POST',
    body: JSON.stringify({ versionNumber: order.versionNumber, reason }),
  });
}

export function getGoodsReceipts(
  token: string,
  filters: {
    branchId?: string | number;
    purchaseOrderId?: string | number;
    supplierId?: string | number;
    from: string;
    to: string;
    status?: string;
    search?: string;
    page?: number;
    pageSize?: number;
  },
): Promise<PageResult<GoodsReceiptSummary>> {
  return apiRequest(
    `/api/purchase/receipts?${queryString({
      ...filters,
      page: filters.page ?? 1,
      pageSize: filters.pageSize ?? 100,
    })}`,
    { token },
  );
}

export function getGoodsReceipt(token: string, id: number): Promise<GoodsReceiptDetails> {
  return apiRequest(`/api/purchase/receipts/${id}`, { token });
}

export function createGoodsReceipt(
  token: string,
  payload: SaveGoodsReceiptPayload,
): Promise<GoodsReceiptDetails> {
  return apiRequest('/api/purchase/receipts', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateGoodsReceipt(
  token: string,
  id: number,
  payload: SaveGoodsReceiptPayload,
): Promise<GoodsReceiptDetails> {
  return apiRequest(`/api/purchase/receipts/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function postGoodsReceipt(
  token: string,
  receipt: GoodsReceiptDetails,
): Promise<GoodsReceiptDetails> {
  return apiRequest(`/api/purchase/receipts/${receipt.id}/post`, {
    token,
    method: 'POST',
    body: JSON.stringify({
      versionNumber: receipt.versionNumber,
      idempotencyKey: `admin-receipt-post-${receipt.id}`,
    }),
  });
}

export function voidGoodsReceipt(
  token: string,
  receipt: GoodsReceiptDetails,
  reason: string,
): Promise<GoodsReceiptDetails> {
  return apiRequest(`/api/purchase/receipts/${receipt.id}/void`, {
    token,
    method: 'POST',
    body: JSON.stringify({
      versionNumber: receipt.versionNumber,
      reason,
      idempotencyKey: `admin-receipt-void-${receipt.id}`,
    }),
  });
}

export function getInventoryBalances(
  token: string,
  filters: {
    branchId: number;
    search?: string;
    lowStockOnly?: boolean;
    activeOnly?: boolean;
    page?: number;
    pageSize?: number;
  },
  signal?: AbortSignal,
): Promise<InventoryBalancePageResult> {
  return apiRequest(
    `/api/inventory/balances?${queryString({
      ...filters,
      page: filters.page ?? 1,
      pageSize: filters.pageSize ?? 200,
    })}`,
    { token, signal },
  );
}

export function getStockMovements(
  token: string,
  filters: {
    branchId?: string | number;
    productId?: string | number;
    from: string;
    to: string;
    transactionType?: string;
    search?: string;
    page?: number;
    pageSize?: number;
  },
): Promise<PageResult<StockMovement>> {
  return apiRequest(
    `/api/inventory/movements?${queryString({
      ...filters,
      page: filters.page ?? 1,
      pageSize: filters.pageSize ?? 100,
    })}`,
    { token },
  );
}

export function postInventoryAdjustment(
  token: string,
  payload: {
    branchId: number;
    localBusinessDate: string;
    transactionType: string;
    reason: string;
    lines: Array<{
      productId: number;
      quantityDelta: number;
      unitCost: number | null;
      notes: string | null;
    }>;
    idempotencyKey: string;
  },
): Promise<PageResult<StockMovement>> {
  return apiRequest('/api/inventory/adjustments', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function getTransfers(
  token: string,
  filters: {
    branchId?: string | number;
    from: string;
    to: string;
    status?: string;
    search?: string;
    page?: number;
    pageSize?: number;
  },
): Promise<PageResult<InventoryTransferSummary>> {
  return apiRequest(
    `/api/inventory/transfers?${queryString({
      ...filters,
      page: filters.page ?? 1,
      pageSize: filters.pageSize ?? 100,
    })}`,
    { token },
  );
}

export function getTransfer(token: string, id: number): Promise<InventoryTransferDetails> {
  return apiRequest(`/api/inventory/transfers/${id}`, { token });
}

export function createTransfer(
  token: string,
  payload: SaveTransferPayload,
): Promise<InventoryTransferDetails> {
  return apiRequest('/api/inventory/transfers', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateTransfer(
  token: string,
  id: number,
  payload: SaveTransferPayload,
): Promise<InventoryTransferDetails> {
  return apiRequest(`/api/inventory/transfers/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export type TransferAction = 'approve' | 'ship' | 'receive' | 'cancel';

export function changeTransferStatus(
  token: string,
  transfer: InventoryTransferDetails,
  action: TransferAction,
  reason: string | null = null,
): Promise<InventoryTransferDetails> {
  return apiRequest(`/api/inventory/transfers/${transfer.id}/${action}`, {
    token,
    method: 'POST',
    body: JSON.stringify({
      versionNumber: transfer.versionNumber,
      reason,
      idempotencyKey: `admin-transfer-${action}-${transfer.id}`,
    }),
  });
}

export function getBarcodeLabels(
  token: string,
  payload: {
    branchId: number;
    productIds: number[];
    copiesPerProduct: number;
    usePrimaryBarcode: boolean;
  },
): Promise<BarcodeLabel[]> {
  return apiRequest('/api/inventory/barcode-labels', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}
