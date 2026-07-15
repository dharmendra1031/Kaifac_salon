export type LoyaltyTransactionType =
  | 'EARN'
  | 'REDEEM'
  | 'EXPIRE'
  | 'ADJUSTMENT'
  | 'REVERSAL';

export type LoyaltyMovementType = Exclude<LoyaltyTransactionType, 'REVERSAL'>;

export interface LoyaltyBranchOption {
  id: string;
  code: string;
  name: string;
  isActive: boolean;
  canAdjust: boolean;
}

export interface LoyaltyOptions {
  branches: LoyaltyBranchOption[];
}

export interface LoyaltyCustomerOption {
  id: string;
  code: string;
  fullName: string;
  mobile: string;
  currentPoints: number;
}

export interface LoyaltyAccountSummary {
  accountId: string | null;
  customerId: string;
  customerCode: string;
  customerName: string;
  customerMobile: string;
  currentPoints: number;
  lifetimeEarnedPoints: number;
  lifetimeRedeemedPoints: number;
  lifetimeExpiredPoints: number;
  lifetimeAdjustmentPoints: number;
  lifetimeReversalPoints: number;
  lastTransactionAtUtc: string | null;
  versionNumber: number;
}

export interface LoyaltyTransaction {
  id: string;
  loyaltyAccountId: string;
  customerId: string;
  customerCode: string;
  customerName: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  transactionType: LoyaltyTransactionType;
  pointsDelta: number;
  balanceBefore: number;
  balanceAfter: number;
  sourceType: string;
  referenceType: string | null;
  referenceId: string | null;
  reason: string;
  idempotencyKey: string;
  reversesTransactionId: string | null;
  reversalTransactionId: string | null;
  occurredAtUtc: string;
  versionNumber: number;
}

export interface LoyaltyAccountDetail {
  account: LoyaltyAccountSummary;
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  transactions: LoyaltyTransaction[];
}

export interface LoyaltyTransactionList {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  items: LoyaltyTransaction[];
}

export interface LoyaltyMovementDraft {
  branchId: string;
  points: string;
  reason: string;
  referenceType: string;
  referenceId: string;
}

export interface LoyaltyReversalDraft {
  branchId: string;
  reason: string;
}

export function createMovementDraft(options: LoyaltyOptions): LoyaltyMovementDraft {
  return {
    branchId: options.branches.find(
      (branch) => branch.isActive && branch.canAdjust,
    )?.id ?? '',
    points: '',
    reason: '',
    referenceType: '',
    referenceId: '',
  };
}

export function createReversalDraft(options: LoyaltyOptions): LoyaltyReversalDraft {
  return {
    branchId: options.branches.find(
      (branch) => branch.isActive && branch.canAdjust,
    )?.id ?? '',
    reason: '',
  };
}

export function createLoyaltyIdempotencyKey(prefix: string): string {
  const randomValue = typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `${Date.now()}-${Math.random().toString(36).slice(2)}`;
  return `${prefix.toLowerCase()}-${randomValue}`;
}
