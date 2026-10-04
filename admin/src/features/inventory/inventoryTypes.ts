export interface InventoryBranchOption {
  id: number;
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
  id: number;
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
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  mobile: string | null;
  isActive: boolean;
}

export interface InventoryPurchaseOptions {
  todayLocalDate: string;
  phoneCountryCode: string;
  phoneMinLength: number | null;
  phoneMaxLength: number | null;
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

export interface InventoryBalancePageResult extends PageResult<InventoryBalance> {
  lowStockCount: number;
  stockValue: number;
}

export interface SupplierSummary {
  id: number;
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
  id: number;
  productId: number;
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
  id: number;
  purchaseOrderNumber: string | null;
  branchId: number;
  branchCode: string;
  branchName: string;
  supplierId: number;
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
    id: number;
    fromStatus: string | null;
    toStatus: string;
    reason: string | null;
    changedAtUtc: string;
    changedByUserId: number | null;
    branchIdSnapshot: number;
    metadataJson: string | null;
  }>;
}

export interface PurchaseOrderLinePayload {
  productId: number;
  orderedQuantity: number;
  unitCost: number;
  discountAmount: number;
  taxAmount: number;
  notes: string | null;
}

export interface SavePurchaseOrderPayload {
  branchId: number;
  supplierId: number;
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
  id: number;
  purchaseOrderLineId: number;
  productId: number;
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
  id: number;
  receiptNumber: string | null;
  branchId: number;
  branchCode: string;
  branchName: string;
  purchaseOrderId: number;
  purchaseOrderNumber: string | null;
  supplierId: number;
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
  postedStockTransactionId: number | null;
  reversalStockTransactionId: number | null;
  lines: GoodsReceiptLine[];
}

export interface SaveGoodsReceiptPayload {
  purchaseOrderId?: number;
  localReceiptDate: string;
  supplierInvoiceNumber: string | null;
  supplierInvoiceDate: string | null;
  notes: string | null;
  lines: Array<{
    purchaseOrderLineId: number;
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
  branchId: number;
  productId: number;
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
  id: number;
  stockTransactionId: number;
  transactionNumber: string;
  transactionType: string;
  branchId: number;
  branchCode: string;
  productId: number;
  productCode: string;
  productName: string;
  quantityDelta: number;
  quantityBefore: number;
  quantityAfter: number;
  unitCost: number;
  averageCostBefore: number;
  averageCostAfter: number;
  sourceReferenceType: string;
  sourceReferenceId: number | null;
  sourceReferenceNumber: string | null;
  reason: string | null;
  occurredAtUtc: string;
}

export interface InventoryTransferLine {
  id: number;
  productId: number;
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
  id: number;
  transferNumber: string | null;
  sourceBranchId: number;
  sourceBranchName: string;
  destinationBranchId: number;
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
  outboundStockTransactionId: number | null;
  inboundStockTransactionId: number | null;
  lines: InventoryTransferLine[];
}

export interface SaveTransferPayload {
  sourceBranchId: number;
  destinationBranchId: number;
  localTransferDate: string;
  notes: string | null;
  lines: Array<{ productId: number; quantity: number; notes: string | null }>;
  idempotencyKey: string | null;
  versionNumber?: number;
}

export interface BarcodeLabel {
  productId: number;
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
