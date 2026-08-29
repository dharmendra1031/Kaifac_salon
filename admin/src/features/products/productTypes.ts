export interface ProductBranchOption {
  id: string;
  code: string;
  name: string;
  canManage: boolean;
}

export interface ProductOptions {
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  branches: ProductBranchOption[];
  canManageMaster: boolean;
}

export interface ProductSummary {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  primaryImageUrl?: string | null;
  brand?: string | null;
  unitOfMeasure: string;
  costPrice: number;
  retailPrice: number;
  displayOrder: number;
  trackStock: boolean;
  primaryBarcode?: string | null;
  activeBranchCount: number;
  totalQuantityOnHand: number;
  isActive: boolean;
  versionNumber: number;
}

export interface ProductBarcode {
  id: string;
  barcode: string;
  barcodeType: string;
  isPrimary: boolean;
  isActive: boolean;
  versionNumber: number;
}

export interface BranchProductSetting {
  id: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  overridePrice?: number | null;
  effectivePrice: number;
  reorderLevel: number;
  isAvailableForSale: boolean;
  isActive: boolean;
  versionNumber: number;
}

export interface BranchStockBalance {
  id: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  quantityOnHand: number;
  quantityReserved: number;
  availableQuantity: number;
  versionNumber: number;
}

export interface ProductDetails extends ProductSummary {
  galleryImageUrlsJson?: string | null;
  descriptionEnglish?: string | null;
  descriptionArabic?: string | null;
  barcodes: ProductBarcode[];
  branchSettings: BranchProductSetting[];
  stockBalances: BranchStockBalance[];
}

export interface SaveProductPayload {
  code: string;
  nameEnglish: string;
  nameArabic: string;
  primaryImageUrl: string | null;
  galleryImageUrlsJson: string | null;
  descriptionEnglish: string | null;
  descriptionArabic: string | null;
  brand: string | null;
  unitOfMeasure: string;
  costPrice: number;
  retailPrice: number;
  displayOrder: number;
  trackStock: boolean;
  versionNumber?: number;
}

export interface SaveBarcodePayload {
  barcode: string;
  barcodeType: string;
  isPrimary: boolean;
  versionNumber?: number;
}

export interface SaveBranchProductSettingPayload {
  overridePrice: number | null;
  reorderLevel: number;
  isAvailableForSale: boolean;
  isActive: boolean;
  versionNumber?: number;
}
