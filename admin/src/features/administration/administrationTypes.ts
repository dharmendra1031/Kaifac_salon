export interface AdministrationPermission {
  id: string;
  code: string;
  name: string;
  moduleCode?: string | null;
  description?: string | null;
}

export interface AdministrationBranch {
  id: string;
  code: string;
  name: string;
  coverImageUrl?: string | null;
  galleryImageUrlsJson?: string | null;
  phone?: string | null;
  email?: string | null;
  addressLine1?: string | null;
  addressLine2?: string | null;
  locality?: string | null;
  administrativeArea?: string | null;
  postalCode?: string | null;
  countryCode?: string | null;
  timeZoneId: string;
  isActive: boolean;
  versionNumber: number;
}

export interface AdministrationRole {
  id: string;
  code: string;
  name: string;
  description?: string | null;
  permissionIds: string[];
  isSystemOwnerRole: boolean;
  isActive: boolean;
  versionNumber: number;
}

export interface AdministrationUserBranch {
  branchId: string;
  branchCode: string;
  branchName: string;
  isDefault: boolean;
  isActive: boolean;
}

export interface AdministrationUserRole {
  assignmentId: string;
  roleId: string;
  roleCode: string;
  roleName: string;
  scopeType: 'SALON' | 'BRANCH';
  scopeId: string;
  branchId?: string | null;
  branchName?: string | null;
  isActive: boolean;
}

export interface AdministrationUser {
  id: string;
  fullName: string;
  avatarUrl?: string | null;
  email?: string | null;
  phone?: string | null;
  userType: string;
  isCurrentUser: boolean;
  isActive: boolean;
  versionNumber: number;
  branches: AdministrationUserBranch[];
  roles: AdministrationUserRole[];
}

export interface AdministrationLanguage {
  id: string;
  code: string;
  name: string;
  nativeName: string;
  isRightToLeft: boolean;
  isEnabled: boolean;
  isDefault: boolean;
  isRequired: boolean;
}

export interface AdministrationPaymentMethod {
  id: string;
  code: string;
  catalogName: string;
  displayName: string;
  displayOrder: number;
  isEnabled: boolean;
  providerCode?: string | null;
  secretReference?: string | null;
  versionNumber: number;
}

export interface AdministrationSalonSettings {
  logoUrl?: string | null;
  countryCode: string;
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  timeZoneId: string;
  defaultLanguageCode: string;
  dateFormat: string;
  timeFormat: string;
  weekStartDay: number;
  fiscalYearStartMonth: number;
  fiscalYearStartDay: number;
  invoiceRoundingMode: string;
  invoiceRoundingDecimalDigits: number;
  isTaxEnabled: boolean;
  pricesIncludeTax: boolean;
  versionNumber: number;
}

export interface AdministrationOverview {
  branches: AdministrationBranch[];
  roles: AdministrationRole[];
  permissions: AdministrationPermission[];
  users: AdministrationUser[];
  salonSettings: AdministrationSalonSettings;
  languages: AdministrationLanguage[];
  paymentMethods: AdministrationPaymentMethod[];
}

export interface AdministrationUserBranchInput {
  branchId: string;
  isDefault: boolean;
}

export interface AdministrationUserRoleInput {
  roleId: string;
  scopeType: 'SALON' | 'BRANCH';
  branchId?: string | null;
}

export interface AdministrationUserPayload {
  fullName: string;
  avatarUrl: string | null;
  email: string | null;
  phone: string | null;
  userType: string;
  password?: string;
  newPassword?: string | null;
  branches: AdministrationUserBranchInput[];
  roles: AdministrationUserRoleInput[];
  versionNumber?: number;
}
