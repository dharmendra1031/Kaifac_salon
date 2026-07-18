export interface InventoryBranchOption {
  id: string;
  code: string;
  name: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  timeZoneId: string;
  canViewInventory: boolean;
  canAdjust: boolean;
  canTransfer: boolean;
  canManagePurchases: boolean;
  canApprovePurchases: boolean;
  canReceivePurchases: boolean;
}

export interface InventoryProductOption {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  unitOfMeasure: string;
  primaryBarcode: string | null;
  retailPrice: number;
  branchPrice: number | null;
  reorderLevel: number;
  quantityOnHand: number;
  quantityReserved: number;
  availableQuantity: number;
  averageUnitCost: number;
  isAvailableForSale: boolean;
  trackStock: boolean;
}

export interface SupplierOption {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  mobile: string | null;
  isActive: boolean;
}

export interface InventoryPurchaseOptions {
  todayLocalDate: string;
  branches: InventoryBranchOption[];
  products: InventoryProductOption[];
  suppliers: SupplierOption[];
}

export interface PageResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface SupplierSummary {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  contactPerson: string | null;
  mobile: string | null;
  email: string | null;
  paymentTermsDays: number;
  isActive: boolean;
  versionNumber: number;
}

export interface SupplierDetails extends SupplierSummary {
  taxRegistrationNumber: string | null;
  addressEnglish: string | null;
  addressArabic: string | null;
  notes: string | null;
}

export interface SaveSupplierPayload {
  code: string;
  nameEnglish: string;
  nameArabic: string;
  contactPerson: string | null;
  mobile: string | null;
  email: string | null;
  taxRegistrationNumber: string | null;
  addressEnglish: string | null;
  addressArabic: string | null;
  paymentTermsDays: number;
  notes: string | null;
  versionNumber?: number;
}

export interface PurchaseOrderLine {
  id: string;
  productId: string;
  productCode: string;
  productNameEnglish: string;
  productNameArabic: string;
  unitOfMeasure: string;
  orderedQuantity: number;
  receivedQuantity: number;
  remainingQuantity: number;
  unitCost: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
  displayOrder: number;
  notes: string | null;
  versionNumber: number;
}

export interface PurchaseOrderSummary {
  id: string;
  purchaseOrderNumber: string | null;
  branchId: string;
  branchCode: string;
  branchName: string;
  supplierId: string;
  supplierCode: string;
  supplierName: string;
  status: string;
  localOrderDate: string;
  expectedDeliveryDate: string | null;
  currencyCode: string;
  totalAmount: number;
  lineCount: number;
  versionNumber: number;
}

export interface PurchaseOrderDetails extends PurchaseOrderSummary {
  supplierNameEnglish: string;
  supplierNameArabic: string;
  supplierMobile: string | null;
  supplierTaxRegistration: string | null;
  currencyDecimalDigits: number;
  timeZoneId: string;
  subtotalAmount: number;
  discountAmount: number;
  taxAmount: number;
  notes: string | null;
  rejectionReason: string | null;
  cancellationReason: string | null;
  closeReason: string | null;
  submittedAtUtc: string | null;
  approvedAtUtc: string | null;
  rejectedAtUtc: string | null;
  cancelledAtUtc: string | null;
  closedAtUtc: string | null;
  lines: PurchaseOrderLine[];
  statusHistory: Array<{
    id: string;
    fromStatus: string | null;
    toStatus: string;
    reason: string | null;
    changedAtUtc: string;
    changedByUserId: string | null;
    branchIdSnapshot: string;
    metadataJson: string | null;
  }>;
}

export interface PurchaseOrderLinePayload {
  productId: string;
  orderedQuantity: number;
  unitCost: number;
  discountAmount: number;
  taxAmount: number;
  notes: string | null;
}

export interface SavePurchaseOrderPayload {
  branchId: string;
  supplierId: string;
  localOrderDate: string;
  expectedDeliveryDate: string | null;
  discountAmount: number;
  taxAmount: number;
  notes: string | null;
  lines: PurchaseOrderLinePayload[];
  idempotencyKey: string | null;
  versionNumber?: number;
}

export interface GoodsReceiptLine {
  id: string;
  purchaseOrderLineId: string;
  productId: string;
  productCode: string;
  productNameEnglish: string;
  productNameArabic: string;
  unitOfMeasure: string;
  acceptedQuantity: number;
  rejectedQuantity: number;
  unitCost: number;
  taxAmount: number;
  totalAmount: number;
  displayOrder: number;
  rejectionReason: string | null;
  notes: string | null;
  versionNumber: number;
}

export interface GoodsReceiptSummary {
  id: string;
  receiptNumber: string | null;
  branchId: string;
  branchCode: string;
  branchName: string;
  purchaseOrderId: string;
  purchaseOrderNumber: string | null;
  supplierId: string;
  supplierName: string;
  status: string;
  localReceiptDate: string;
  currencyCode: string;
  totalAmount: number;
  versionNumber: number;
}

export interface GoodsReceiptDetails extends GoodsReceiptSummary {
  supplierInvoiceNumber: string | null;
  supplierInvoiceDate: string | null;
  currencyDecimalDigits: number;
  timeZoneId: string;
  subtotalAmount: number;
  taxAmount: number;
  notes: string | null;
  voidReason: string | null;
  postedAtUtc: string | null;
  voidedAtUtc: string | null;
  postedStockTransactionId: string | null;
  reversalStockTransactionId: string | null;
  lines: GoodsReceiptLine[];
}

export interface SaveGoodsReceiptPayload {
  purchaseOrderId?: string;
  localReceiptDate: string;
  supplierInvoiceNumber: string | null;
  supplierInvoiceDate: string | null;
  notes: string | null;
  lines: Array<{
    purchaseOrderLineId: string;
    acceptedQuantity: number;
    rejectedQuantity: number;
    unitCost: number;
    taxAmount: number;
    rejectionReason: string | null;
    notes: string | null;
  }>;
  idempotencyKey: string | null;
  versionNumber?: number;
}

export interface InventoryBalance {
  branchId: string;
  productId: string;
  productCode: string;
  productNameEnglish: string;
  productNameArabic: string;
  unitOfMeasure: string;
  primaryBarcode: string | null;
  quantityOnHand: number;
  quantityReserved: number;
  availableQuantity: number;
  reorderLevel: number;
  averageUnitCost: number;
  stockValue: number;
  isLowStock: boolean;
  lastMovementAtUtc: string | null;
  versionNumber: number;
}

export interface StockMovement {
  id: string;
  stockTransactionId: string;
  transactionNumber: string;
  transactionType: string;
  branchId: string;
  branchCode: string;
  productId: string;
  productCode: string;
  productName: string;
  quantityDelta: number;
  quantityBefore: number;
  quantityAfter: number;
  unitCost: number;
  averageCostBefore: number;
  averageCostAfter: number;
  sourceReferenceType: string;
  sourceReferenceId: string | null;
  sourceReferenceNumber: string | null;
  reason: string | null;
  occurredAtUtc: string;
}

export interface InventoryTransferLine {
  id: string;
  productId: string;
  productCode: string;
  productNameEnglish: string;
  productNameArabic: string;
  unitOfMeasure: string;
  requestedQuantity: number;
  shippedQuantity: number;
  receivedQuantity: number;
  unitCost: number;
  displayOrder: number;
  notes: string | null;
  versionNumber: number;
}

export interface InventoryTransferSummary {
  id: string;
  transferNumber: string | null;
  sourceBranchId: string;
  sourceBranchName: string;
  destinationBranchId: string;
  destinationBranchName: string;
  status: string;
  localTransferDate: string;
  lineCount: number;
  versionNumber: number;
}

export interface InventoryTransferDetails extends InventoryTransferSummary {
  sourceBranchCode: string;
  destinationBranchCode: string;
  timeZoneId: string;
  notes: string | null;
  cancellationReason: string | null;
  approvedAtUtc: string | null;
  shippedAtUtc: string | null;
  receivedAtUtc: string | null;
  cancelledAtUtc: string | null;
  outboundStockTransactionId: string | null;
  inboundStockTransactionId: string | null;
  lines: InventoryTransferLine[];
}

export interface SaveTransferPayload {
  sourceBranchId: string;
  destinationBranchId: string;
  localTransferDate: string;
  notes: string | null;
  lines: Array<{ productId: string; quantity: number; notes: string | null }>;
  idempotencyKey: string | null;
  versionNumber?: number;
}

export interface BarcodeLabel {
  productId: string;
  productCode: string;
  productNameEnglish: string;
  productNameArabic: string;
  barcode: string;
  barcodeType: string;
  price: number;
  currencyCode: string;
  branchName: string;
  copies: number;
}
