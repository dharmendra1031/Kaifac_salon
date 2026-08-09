export interface BranchSettingsOverride {
  branchId: string;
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
  id: string;
  taxComponentId: string;
  branchId?: string | null;
  scopeType: 'SALON' | 'BRANCH';
  scopeId: string;
  percentage: number;
  effectiveFrom: string;
  effectiveTo?: string | null;
  isEnabled: boolean;
  versionNumber: number;
}

export interface TaxComponentSetting {
  id: string;
  taxSchemeId: string;
  code: string;
  name: string;
  calculationOrder: number;
  isActive: boolean;
  versionNumber: number;
  rates: TaxRateSetting[];
}

export interface TaxSchemeSetting {
  id: string;
  code: string;
  name: string;
  countryCode: string;
  pricesIncludeTax: boolean;
  isActive: boolean;
  versionNumber: number;
  components: TaxComponentSetting[];
}

export interface NotificationTemplateSetting {
  id: string;
  branchId?: string | null;
  scopeType: 'SALON' | 'BRANCH';
  scopeId: string;
  languageId: string;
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
}

export interface BookingPolicySettings {
  branchId: string;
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
