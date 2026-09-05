import { apiRequest } from '../../core/apiClient';
import type {
  BranchProductSetting,
  ProductBarcode,
  ProductDetails,
  ProductOptions,
  ProductSummary,
  SaveBarcodePayload,
  SaveBranchProductSettingPayload,
  SaveProductPayload,
} from './productTypes';

export function getProductOptions(token: string): Promise<ProductOptions> {
  return apiRequest<ProductOptions>('/api/products/options', { token });
}

export function getProducts(
  token: string,
  filters: { branchId: string; includeInactive: boolean; search: string },
): Promise<ProductSummary[]> {
  const query = new URLSearchParams();
  query.set('includeInactive', String(filters.includeInactive));
  if (filters.branchId) query.set('branchId', filters.branchId);
  if (filters.search.trim()) query.set('search', filters.search.trim());
  return apiRequest<ProductSummary[]>(`/api/products?${query}`, { token });
}

export function getProduct(token: string, id: number): Promise<ProductDetails> {
  return apiRequest<ProductDetails>(`/api/products/${id}`, { token });
}

export function createProduct(token: string, payload: SaveProductPayload): Promise<ProductDetails> {
  return apiRequest<ProductDetails>('/api/products', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateProduct(
  token: string,
  id: number,
  payload: SaveProductPayload,
): Promise<ProductDetails> {
  return apiRequest<ProductDetails>(`/api/products/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function changeProductStatus(
  token: string,
  product: ProductDetails,
): Promise<ProductDetails> {
  return apiRequest<ProductDetails>(`/api/products/${product.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !product.isActive,
      versionNumber: product.versionNumber,
    }),
  });
}

export function createProductBarcode(
  token: string,
  productId: number,
  payload: SaveBarcodePayload,
): Promise<ProductBarcode> {
  return apiRequest<ProductBarcode>(`/api/products/${productId}/barcodes`, {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateProductBarcode(
  token: string,
  productId: number,
  id: number,
  payload: SaveBarcodePayload,
): Promise<ProductBarcode> {
  return apiRequest<ProductBarcode>(`/api/products/${productId}/barcodes/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function changeProductBarcodeStatus(
  token: string,
  productId: number,
  barcode: ProductBarcode,
): Promise<ProductBarcode> {
  return apiRequest<ProductBarcode>(`/api/products/${productId}/barcodes/${barcode.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !barcode.isActive,
      versionNumber: barcode.versionNumber,
    }),
  });
}

export function saveBranchProductSetting(
  token: string,
  productId: number,
  branchId: number,
  payload: SaveBranchProductSettingPayload,
): Promise<BranchProductSetting> {
  return apiRequest<BranchProductSetting>(`/api/products/${productId}/branches/${branchId}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}
