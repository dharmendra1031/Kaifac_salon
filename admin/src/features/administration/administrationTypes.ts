export interface AdministrationPermission {
  id: number;
  code: string;
  name: string;
  moduleCode?: string | null;
  description?: string | null;
  requiredPermissionCodes: string[];
  isAvailable?: boolean;
}

export interface AdministrationBranch {
  id: number;
  code: string;
  name: string;
  posNo: number;
  monthlySalesTarget?: number | null;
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
  id: number;
  code: string;
  name: string;
  description?: string | null;
  permissionIds: number[];
  isSystemOwnerRole: boolean;
  isActive: boolean;
  versionNumber: number;
}

export interface AdministrationEmployeeOption {
  id: number;
  code: string;
  name: string;
  email?: string | null;
  phone?: string | null;
  isActive: boolean;
  branchIds: number[];
  linkedUserId?: number | null;
}

export interface AdministrationUserBranch {
  branchId: number;
  branchCode: string;
  branchName: string;
  isDefault: boolean;
  isActive: boolean;
}

export interface AdministrationUserRole {
  assignmentId: number;
  roleId: number;
  roleCode: string;
  roleName: string;
  scopeType: 'SALON' | 'BRANCH';
  scopeId: number;
  branchId?: number | null;
  branchName?: string | null;
  isActive: boolean;
}

export interface AdministrationUser {
  id: number;
  fullName: string;
  avatarUrl?: string | null;
  email?: string | null;
  phone?: string | null;
  userType: string;
  employeeId?: number | null;
  isCurrentUser: boolean;
  isActive: boolean;
  versionNumber: number;
  branches: AdministrationUserBranch[];
  roles: AdministrationUserRole[];
}

export interface AdministrationLanguage {
  id: number;
  code: string;
  name: string;
  nativeName: string;
  isRightToLeft: boolean;
  isEnabled: boolean;
  isDefault: boolean;
  isRequired: boolean;
}

export interface AdministrationPaymentMethod {
  id: number;
  code: string;
  catalogName: string;
  displayName: string;
  displayOrder: number;
  isEnabled: boolean;
  providerCode?: string | null;
  secretReference?: string | null;
  versionNumber: number;
}

export interface AdministrationModule {
  id: number;
  code: string;
  name: string;
  description?: string | null;
  isCore: boolean;
  isAllowed: boolean;
  isEnabled: boolean;
  requiredModuleCodes: string[];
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
  employees: AdministrationEmployeeOption[];
  phoneCountryCode: string;
  phoneMinLength: number | null;
  phoneMaxLength: number | null;
}

export interface AdministrationUserBranchInput {
  branchId: number;
  isDefault: boolean;
}

export interface AdministrationUserRoleInput {
  roleId: number;
  scopeType: 'SALON' | 'BRANCH';
  branchId?: number | null;
}

export interface AdministrationUserPayload {
  fullName: string;
  avatarUrl: string | null;
  email: string | null;
  phone: string | null;
  userType: string;
  employeeId?: number | null;
  password?: string;
  newPassword?: string | null;
  branches: AdministrationUserBranchInput[];
  roles: AdministrationUserRoleInput[];
  versionNumber?: number;
}
