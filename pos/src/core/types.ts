export interface AuthenticatedUser {
  userId: string;
  salonId: string;
  defaultBranchId: string;
  fullName: string;
  userType: string;
  email: string | null;
  phone: string | null;
  roles: string[];
  permissions: string[];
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

export interface PosCustomerSelection {
  id: string;
  code: string;
  fullName: string;
  mobile: string;
}

export interface PosServiceLineDraft {
  lineId: string;
  serviceId: string;
  name: string;
  quantity: number;
}

export interface PosProductLineDraft {
  lineId: string;
  productId: string;
  name: string;
  barcode: string | null;
  quantity: number;
}

export interface PosPaymentDraft {
  paymentId: string;
  methodCode: string;
  amountText: string;
  reference: string;
}

export interface PosSaleDraft {
  branchId: string;
  customer: PosCustomerSelection | null;
  services: PosServiceLineDraft[];
  products: PosProductLineDraft[];
  payments: PosPaymentDraft[];
  discountCode: string;
  notes: string;
}
