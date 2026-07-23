export interface AuthenticatedBranch {
  branchId: string;
  code: string;
  name: string;
  timeZoneId: string;
  isDefault: boolean;
}

export interface AuthenticatedUser {
  userId: string;
  salonId: string;
  defaultBranchId: string;
  currentBranchId: string;
  fullName: string;
  userType: string;
  email: string | null;
  phone: string | null;
  roles: string[];
  permissions: string[];
  branches: AuthenticatedBranch[];
}

export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  user: AuthenticatedUser;
}

export interface PosSession {
  accessToken: string;
  expiresAtUtc: string;
  user: AuthenticatedUser;
}

export interface PosBranch {
  id: string;
  code: string;
  name: string;
  countryCode: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  timeZoneId: string;
  todayLocalDate: string;
  canCreateSale: boolean;
  canApplyDiscount: boolean;
  canRefund: boolean;
  canVoid: boolean;
}

export interface PosPaymentMethod {
  salonPaymentMethodId: string;
  code: string;
  name: string;
  displayOrder: number;
  isCash: boolean;
  providerCode: string | null;
}

export interface PosWorkspace {
  branch: PosBranch;
  paymentMethods: PosPaymentMethod[];
}

export type PosItemType = 'SERVICE' | 'PRODUCT' | 'MEMBERSHIP' | 'PACKAGE';

export interface PosCatalogItem {
  id: string;
  type: PosItemType;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  unitOfMeasure: string;
  unitPrice: number;
  availableQuantity: number;
  trackStock: boolean;
}

export interface PosCartLine extends PosCatalogItem {
  quantity: number;
}

export type PosDiscountMethod = 'AMOUNT' | 'PERCENTAGE';

export interface PosDiscountDraft {
  calculationMethod: PosDiscountMethod;
  valueText: string;
  reason: string;
}

export interface PosSaleDraft {
  branchId: string;
  guestName: string;
  guestMobile: string;
  notes: string;
  lines: PosCartLine[];
  discount: PosDiscountDraft;
}

export interface PosSaleRequest {
  branchId: string;
  customerId: string | null;
  guestName: string | null;
  guestMobile: string | null;
  appointmentId: string | null;
  localBusinessDate: string | null;
  notes: string | null;
  lines: Array<{
    type: PosItemType;
    itemId: string;
    quantity: number;
    chargedUnitPrice: null;
    priceOverrideReason: null;
    notes: null;
    employees: never[];
  }>;
  discounts: Array<{
    lineIndex: null;
    calculationMethod: PosDiscountMethod;
    value: number;
    reason: string;
  }>;
}

export interface PosSaleLineResult {
  id: string | null;
  displayOrder: number;
  type: PosItemType;
  itemId: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  quantity: number;
  unitPrice: number;
  grossAmount: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
}

export interface PosSaleTotals {
  grossAmount: number;
  discountAmount: number;
  taxableAmount: number;
  taxAmount: number;
  roundingAmount: number;
  grandTotalAmount: number;
  currencyCode: string;
  currencyDecimalDigits: number;
}

export interface PosSaleQuote {
  localBusinessDate: string;
  lines: PosSaleLineResult[];
  totals: PosSaleTotals;
}

export interface PosInvoiceSummary {
  id: string;
  invoiceNumber: string;
  branchId: string;
  customerDisplayName: string;
  localBusinessDate: string;
  status: string;
  settlementStatus: string;
  grandTotalAmount: number;
  refundedAmount: number;
  currencyCode: string;
  versionNumber: number;
}

export interface PosPaymentResult {
  id: string;
  paymentNumber: string;
  methodCode: string;
  methodName: string;
  amount: number;
  cashTenderedAmount: number | null;
  cashChangeReturnedAmount: number | null;
  status: string;
}

export interface PosInvoice {
  invoice: PosInvoiceSummary;
  lines: PosSaleLineResult[];
  payments: PosPaymentResult[];
  totals: PosSaleTotals;
}
