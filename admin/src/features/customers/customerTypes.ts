export interface CustomerLanguageOption {
  code: string;
  name: string;
  nativeName: string;
  isRightToLeft: boolean;
}

export interface CustomerOptions {
  countryCode: string;
  phoneCountryCode: string;
  phoneMinLength: number | null;
  phoneMaxLength: number | null;
  timeZoneId: string;
  todayLocalDate: string;
  languages: CustomerLanguageOption[];
}

export interface CustomerSummary {
  id: string;
  code: string;
  fullName: string;
  photoUrl: string | null;
  mobile: string;
  email: string | null;
  dateOfBirth: string | null;
  lastVisitAtUtc: string | null;
  isActive: boolean;
  versionNumber: number;
}

export interface Customer extends CustomerSummary {
  whatsApp: string | null;
  gender: string | null;
  preferredLanguageCode: string | null;
  addressLine1: string | null;
  addressLine2: string | null;
  locality: string | null;
  administrativeArea: string | null;
  postalCode: string | null;
  notes: string | null;
}

export interface CustomerAppActivation {
  customerId: string;
  customerName: string;
  activationCode: string;
  expiresAtUtc: string;
}

export interface CustomerListResponse {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  items: CustomerSummary[];
}

export interface CustomerFilters {
  page: number;
  pageSize: number;
  includeInactive: boolean;
  birthdayMonth: string;
  search: string;
}

export interface CustomerDraft {
  fullName: string;
  photoUrl: string;
  mobile: string;
  whatsApp: string;
  email: string;
  gender: string;
  dateOfBirth: string;
  preferredLanguageCode: string;
  addressLine1: string;
  addressLine2: string;
  locality: string;
  administrativeArea: string;
  postalCode: string;
  notes: string;
}

export const emptyCustomerDraft: CustomerDraft = {
  fullName: '',
  photoUrl: '',
  mobile: '',
  whatsApp: '',
  email: '',
  gender: '',
  dateOfBirth: '',
  preferredLanguageCode: '',
  addressLine1: '',
  addressLine2: '',
  locality: '',
  administrativeArea: '',
  postalCode: '',
  notes: '',
};

export function customerToDraft(customer: Customer): CustomerDraft {
  return {
    fullName: customer.fullName,
    photoUrl: customer.photoUrl ?? '',
    mobile: customer.mobile,
    whatsApp: customer.whatsApp ?? '',
    email: customer.email ?? '',
    gender: customer.gender ?? '',
    dateOfBirth: customer.dateOfBirth ?? '',
    preferredLanguageCode: customer.preferredLanguageCode ?? '',
    addressLine1: customer.addressLine1 ?? '',
    addressLine2: customer.addressLine2 ?? '',
    locality: customer.locality ?? '',
    administrativeArea: customer.administrativeArea ?? '',
    postalCode: customer.postalCode ?? '',
    notes: customer.notes ?? '',
  };
}
