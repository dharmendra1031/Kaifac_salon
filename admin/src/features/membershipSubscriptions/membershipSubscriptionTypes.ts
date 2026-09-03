export type MembershipSubscriptionStatus = 'SCHEDULED' | 'ACTIVE' | 'EXPIRED' | 'CANCELLED';

export interface MembershipSubscriptionBranchOption {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
  canManage: boolean;
}

export interface MembershipSubscriptionPlanBranchOption {
  branchId: number;
  effectivePrice: number;
}

export interface MembershipSubscriptionPlanOption {
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  defaultPrice: number;
  validityDays: number;
  discountPercentage: number;
  branches: MembershipSubscriptionPlanBranchOption[];
}

export interface MembershipSubscriptionOptions {
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  todayLocalDate: string;
  branches: MembershipSubscriptionBranchOption[];
  plans: MembershipSubscriptionPlanOption[];
}

export interface MembershipSubscriptionCustomerOption {
  id: number;
  code: string;
  fullName: string;
  mobile: string;
}

export interface MembershipSubscription {
  id: number;
  customerId: number;
  customerCode: string;
  customerName: string;
  customerMobile: string;
  membershipPlanId: number;
  planCode: string;
  planNameEnglish: string;
  planNameArabic: string;
  purchaseBranchId: number;
  purchaseBranchCode: string;
  purchaseBranchName: string;
  planPrice: number;
  purchasedPrice: number;
  paidAmount: number;
  validityDays: number;
  discountPercentage: number;
  purchaseDate: string;
  startDate: string;
  expiryDate: string;
  status: MembershipSubscriptionStatus;
  cancelledAtUtc: string | null;
  cancellationReason: string | null;
  renewedFromSubscriptionId: number | null;
  renewalSubscriptionId: number | null;
  versionNumber: number;
}

export interface MembershipSubscriptionListResponse {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  todayLocalDate: string;
  items: MembershipSubscription[];
}

export interface MembershipSubscriptionFilters {
  page: number;
  pageSize: number;
  branchId: string;
  membershipPlanId: string;
  status: '' | MembershipSubscriptionStatus;
  search: string;
}

export interface MembershipSubscriptionDraft {
  customer: MembershipSubscriptionCustomerOption | null;
  membershipPlanId: string;
  purchaseBranchId: string;
  startDate: string;
}

export function emptyMembershipSubscriptionDraft(
  options: MembershipSubscriptionOptions,
): MembershipSubscriptionDraft {
  const purchaseBranchId = options.branches.find(
    (branch) => branch.isActive && branch.canManage,
  )?.id;
  const membershipPlanId = options.plans.find((plan) =>
    plan.branches.some((branch) => branch.branchId === purchaseBranchId),
  )?.id;

  return {
    customer: null,
    membershipPlanId: membershipPlanId ? String(membershipPlanId) : '',
    purchaseBranchId: purchaseBranchId ? String(purchaseBranchId) : '',
    startDate: options.todayLocalDate,
  };
}

export function renewalMembershipSubscriptionDraft(
  value: MembershipSubscription,
  options: MembershipSubscriptionOptions,
): MembershipSubscriptionDraft {
  const plan = options.plans.find((item) => item.id === value.membershipPlanId);
  const availableBranchIds = new Set(plan?.branches.map((branch) => branch.branchId) ?? []);
  const preferredBranch = options.branches.find(
    (branch) =>
      branch.id === value.purchaseBranchId &&
      branch.isActive &&
      branch.canManage &&
      availableBranchIds.has(branch.id),
  );
  const purchaseBranchId =
    preferredBranch?.id ??
    options.branches.find(
      (branch) => branch.isActive && branch.canManage && availableBranchIds.has(branch.id),
    )?.id ??
    '';

  return {
    customer: {
      id: value.customerId,
      code: value.customerCode,
      fullName: value.customerName,
      mobile: value.customerMobile,
    },
    membershipPlanId: String(value.membershipPlanId),
    purchaseBranchId: purchaseBranchId ? String(purchaseBranchId) : '',
    startDate: maxDate(options.todayLocalDate, addDays(value.expiryDate, 1)),
  };
}

export function getSelectedPlan(
  draft: MembershipSubscriptionDraft,
  options: MembershipSubscriptionOptions,
): MembershipSubscriptionPlanOption | undefined {
  return options.plans.find((plan) => plan.id === Number(draft.membershipPlanId));
}

export function getEffectivePrice(
  draft: MembershipSubscriptionDraft,
  options: MembershipSubscriptionOptions,
): number | null {
  const plan = getSelectedPlan(draft, options);
  const branch = plan?.branches.find((item) => item.branchId === Number(draft.purchaseBranchId));
  return branch?.effectivePrice ?? null;
}

export function getExpiryDate(
  draft: MembershipSubscriptionDraft,
  options: MembershipSubscriptionOptions,
): string {
  const plan = getSelectedPlan(draft, options);
  if (!plan || !draft.startDate) return '';
  return addDays(draft.startDate, plan.validityDays - 1);
}

export function addDays(value: string, days: number): string {
  const [year, month, day] = value.split('-').map(Number);
  if (!year || !month || !day) return '';
  const date = new Date(Date.UTC(year, month - 1, day));
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}

function maxDate(first: string, second: string): string {
  return first >= second ? first : second;
}
