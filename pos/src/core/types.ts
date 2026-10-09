export interface AuthenticatedBranch {
  branchId: number;
  code: string;
  name: string;
  posNo: number;
  timeZoneId: string;
  isDefault: boolean;
}

export interface AuthenticatedUser {
  userId: number;
  salonId: number;
  defaultBranchId: number;
  currentBranchId: number;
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
  id: number;
  code: string;
  name: string;
  posNo: number;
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
  cashRegisterRequired: boolean;
  appointmentsEnabled: boolean;
}

export interface PosPaymentMethod {
  salonPaymentMethodId: number;
  code: string;
  name: string;
  displayOrder: number;
  isCash: boolean;
  providerCode: string | null;
}

export interface PosWorkspace {
  enabledModuleCodes: string[];
  discountReasons: string[];
  branch: PosBranch;
  paymentMethods: PosPaymentMethod[];
}

export interface PosCustomerSummary {
  id: number;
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
  id: number;
  appointmentNumber: string;
  branchId: number;
  branchCode: string;
  branchName: string;
  customerId: number | null;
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
  employeeId: number;
  employeeCode: string;
  employeeNameEnglish: string;
  employeeNameArabic: string;
  isPrimary: boolean;
}

export interface PosAppointmentService {
  serviceId: number;
  serviceCode: string;
  serviceNameEnglish: string;
  serviceNameArabic: string;
  quantity: number;
  employees: PosAppointmentServiceEmployee[];
}

export interface PosAppointmentDetails {
  id: number;
  appointmentNumber: string;
  branchId: number;
  customerId: number | null;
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
  serviceId: number;
  isBookable: boolean;
  isActive: boolean;
}

export interface PosEmployeeSummary {
  id: number;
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
  id: number;
  type: PosItemType;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  unitOfMeasure: string;
  unitPrice: number;
  availableQuantity: number;
  trackStock: boolean;
  imageUrl?: string | null;
  categoryId?: number | null;
  categoryNameEnglish?: string | null;
  categoryNameArabic?: string | null;
  categoryDisplayOrder?: number | null;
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
  branchId: number;
  guestName: string;
  guestMobile: string;
  notes: string;
  lines: PosCartLine[];
  discount: PosDiscountDraft;
}

export interface PosEmployeeInput {
  employeeId: number;
  isPrimary: boolean;
  contributionPercentage: number | null;
}

export interface PosSaleRequest {
  branchId: number;
  customerId: number | null;
  guestName: string | null;
  guestMobile: string | null;
  appointmentId: number | null;
  localBusinessDate: string | null;
  notes: string | null;
  lines: Array<{
    type: PosItemType;
    itemId: number;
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
  id: number | null;
  displayOrder: number;
  type: PosItemType;
  itemId: number;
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
  id: number;
  invoiceNumber: string;
  branchId: number;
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
  id: number;
  paymentNumber: string;
  methodCode: string;
  methodName: string;
  amount: number;
  cashTenderedAmount: number | null;
  cashChangeReturnedAmount: number | null;
  status: string;
  salonPaymentMethodId: number;
  refundedAmount: number;
  refundableAmount: number;
}

export interface PosInvoice {
  invoice: PosInvoiceSummary;
  lines: PosSaleLineResult[];
  payments: PosPaymentResult[];
  totals: PosSaleTotals;
}
