export type CountryCode = 'IN' | 'KW';

export interface HealthResponse {
  status: string;
  database: string;
  timestampUtc: string;
}

export interface InitialSetupStatus {
  isSetupCompleted: boolean;
}

export interface InitializeSalonRequest {
  countryCode: CountryCode;
  salonCode: string;
  salonName: string;
  businessPhone: string | null;
  businessEmail: string | null;
  branchCode: string;
  branchName: string;
  branchPhone: string | null;
  branchEmail: string | null;
  addressLine1: string | null;
  addressLine2: string | null;
  locality: string | null;
  administrativeArea: string | null;
  postalCode: string | null;
  ownerName: string;
  ownerEmail: string | null;
  ownerPhone: string | null;
  password: string;
  enabledLanguageCodes: string[];
  createStarterRoles: boolean;
}

export interface InitializeSalonResponse {
  salonId: number;
  branchId: number;
  ownerUserId: number;
  salonCode: string;
  branchCode: string;
  countryCode: string;
  defaultLanguageCode: string;
}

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

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
