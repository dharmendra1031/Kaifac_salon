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
  salonName?: string;
  phone?: string | null;
  email?: string | null;
  addressLine1?: string | null;
  addressLine2?: string | null;
  locality?: string | null;
  administrativeArea?: string | null;
  postalCode?: string | null;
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

export interface PosCustomerSummary {
  id: string;
  code: string;
  fullName: string;
  mobile: string;
  email: string | null;
  dateOfBirth: string | null;
  lastVisitAtUtc: string | null;
  isActive: boolean;
  versionNumber: number;
}

export interface PosCustomerList {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  items: PosCustomerSummary[];
}

export interface PosAppointmentSummary {
  id: string;
  appointmentNumber: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  customerId: string | null;
  customerDisplayName: string;
  customerMobile: string | null;
  source: string;
  status: string;
  localAppointmentDate: string;
  localStartTime: string;
  localEndTime: string;
  startAtUtc: string;
  endAtUtc: string;
  serviceCount: number;
  employeeNames: string[];
  versionNumber: number;
}

export interface PosAppointmentPage {
  items: PosAppointmentSummary[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface PosAppointmentServiceEmployee {
  employeeId: string;
  employeeCode: string;
  employeeNameEnglish: string;
  employeeNameArabic: string;
  isPrimary: boolean;
}

export interface PosAppointmentService {
  serviceId: string;
  serviceCode: string;
  serviceNameEnglish: string;
  serviceNameArabic: string;
  quantity: number;
  employees: PosAppointmentServiceEmployee[];
}

export interface PosAppointmentDetails {
  id: string;
  appointmentNumber: string;
  branchId: string;
  customerId: string | null;
  customerCode: string | null;
  customerDisplayName: string;
  customerMobile: string | null;
  guestName: string | null;
  guestMobileNormalized: string | null;
  status: string;
  localAppointmentDate: string;
  localStartTime: string;
  localEndTime: string;
  services: PosAppointmentService[];
}

export interface PosEmployeeSkill {
  serviceId: string;
  isBookable: boolean;
  isActive: boolean;
}

export interface PosEmployeeSummary {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  jobTitleEnglish: string | null;
  jobTitleArabic: string | null;
  isBookable: boolean;
  isActive: boolean;
  skills: PosEmployeeSkill[];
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
  durationMinutes?: number | null;
  validityDays?: number | null;
  discountPercentage?: number | null;
  includedServiceCount?: number | null;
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

export interface PosEmployeeInput {
  employeeId: string;
  isPrimary: boolean;
  contributionPercentage: number | null;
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
    employees: PosEmployeeInput[];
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
  returnedQuantity: number;
  returnableQuantity: number;
  returnedAmount: number;
  returnableAmount: number;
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
  cashierName?: string | null;
  salonName?: string | null;
  branchCode?: string | null;
  branchName?: string | null;
  branchPhone?: string | null;
  branchEmail?: string | null;
  branchAddressLine1?: string | null;
  branchAddressLine2?: string | null;
  branchLocality?: string | null;
  branchAdministrativeArea?: string | null;
  branchPostalCode?: string | null;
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
  salonPaymentMethodId: string;
  refundedAmount: number;
  refundableAmount: number;
}

export interface PosInvoice {
  invoice: PosInvoiceSummary;
  lines: PosSaleLineResult[];
  payments: PosPaymentResult[];
  totals: PosSaleTotals;
}
