export interface BranchSettingsOverride {
  branchId: number;
  branchCode: string;
  branchName: string;
  branchIsActive: boolean;
  salonCurrencyCode: string;
  salonCurrencySymbol: string;
  salonCurrencyDecimalDigits: number;
  salonTimeZoneId: string;
  salonDateFormat: string;
  salonTimeFormat: string;
  salonInvoiceRoundingMode: string;
  salonInvoiceRoundingDecimalDigits: number;
  salonIsTaxEnabled: boolean;
  salonPricesIncludeTax: boolean;
  currencyCode?: string | null;
  currencySymbol?: string | null;
  currencyDecimalDigits?: number | null;
  timeZoneId?: string | null;
  dateFormat?: string | null;
  timeFormat?: string | null;
  invoiceRoundingMode?: string | null;
  invoiceRoundingDecimalDigits?: number | null;
  isTaxEnabled?: boolean | null;
  pricesIncludeTax?: boolean | null;
  versionNumber: number;
}

export interface TaxRateSetting {
  id: number;
  taxComponentId: number;
  branchId?: number | null;
  scopeType: 'SALON' | 'BRANCH';
  scopeId: number;
  percentage: number;
  effectiveFrom: string;
  effectiveTo?: string | null;
  isEnabled: boolean;
  versionNumber: number;
}

export interface TaxComponentSetting {
  id: number;
  taxSchemeId: number;
  code: string;
  name: string;
  calculationOrder: number;
  isActive: boolean;
  versionNumber: number;
  rates: TaxRateSetting[];
}

export interface TaxSchemeSetting {
  id: number;
  code: string;
  name: string;
  countryCode: string;
  pricesIncludeTax: boolean;
  isActive: boolean;
  versionNumber: number;
  components: TaxComponentSetting[];
}

export interface NotificationTemplateSetting {
  id: number;
  branchId?: number | null;
  scopeType: 'SALON' | 'BRANCH';
  scopeId: number;
  languageId: number;
  languageCode: string;
  languageName: string;
  code: string;
  channel: 'WHATSAPP' | 'SMS' | 'PUSH';
  subject?: string | null;
  bannerImageUrl?: string | null;
  body: string;
  isActive: boolean;
  versionNumber: number;
}

export interface FoundationSettingsOverview {
  branchSettings: BranchSettingsOverride[];
  taxSchemes: TaxSchemeSetting[];
  notificationTemplates: NotificationTemplateSetting[];
  bookingPolicies: BookingPolicySettings[];
  branchFeatures: BranchFeatureSettings[];
}

export interface BranchFeatureSettings {
  branchId: number;
  branchCode: string;
  branchName: string;
  cashRegisterRequired: boolean;
  appointmentsEnabled: boolean;
  employeeAvailabilityEnabled: boolean;
  employeeShiftsEnabled: boolean;
  discountReasons: string[];
}

export interface BookingPolicySettings {
  branchId: number;
  branchCode: string;
  branchName: string;
  onlineBookingEnabled: boolean;
  staffSelectionMode: 'REQUIRED' | 'OPTIONAL' | 'HIDDEN';
  allowAnyEmployee: boolean;
  paymentMode: 'PAY_AT_SALON' | 'ONLINE' | 'BOTH';
  depositType: 'NONE' | 'PERCENTAGE' | 'FIXED';
  depositValue: number;
  confirmationMode: 'AUTOMATIC' | 'APPROVAL_REQUIRED';
  minimumNoticeMinutes: number;
  maximumAdvanceDays: number;
  cancellationNoticeMinutes: number;
  rescheduleNoticeMinutes: number;
  couponsEnabled: boolean;
  loyaltyEnabled: boolean;
}

export interface CustomerSignupSettings {
  mobileOtpEnabled: boolean;
  activationCodeEnabled: boolean;
}
