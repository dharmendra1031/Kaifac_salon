export interface MembershipPlanBranchOption {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
  canManage: boolean;
}

export interface MembershipPlanOptions {
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  canManagePlanMaster: boolean;
  branches: MembershipPlanBranchOption[];
}

export interface MembershipPlanBranch {
  id: number;
  branchId: number;
  branchCode: string;
  branchName: string;
  overridePrice: number | null;
  isActive: boolean;
  isBranchActive: boolean;
  versionNumber: number;
}

export interface MembershipPlan {
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  artworkUrl: string | null;
  descriptionEnglish: string | null;
  descriptionArabic: string | null;
  price: number;
  validityDays: number;
  discountPercentage: number;
  displayOrder: number;
  isActive: boolean;
  isOperational: boolean;
  operationalBlockReason: string | null;
  versionNumber: number;
  branches: MembershipPlanBranch[];
}

export interface MembershipPlanListResponse {
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  items: MembershipPlan[];
}

export interface MembershipPlanFilters {
  branchId: string;
  includeInactive: boolean;
  search: string;
}

export interface MembershipPlanBranchDraft {
  branchId: string;
  overridePrice: string;
  isActive: boolean;
}

export interface MembershipPlanDraft {
  code: string;
  nameEnglish: string;
  nameArabic: string;
  artworkUrl: string;
  descriptionEnglish: string;
  descriptionArabic: string;
  price: string;
  validityDays: string;
  discountPercentage: string;
  displayOrder: string;
  branches: MembershipPlanBranchDraft[];
}

export function emptyMembershipPlanDraft(options: MembershipPlanOptions): MembershipPlanDraft {
  const firstActiveBranchId = options.branches.find(
    (branch) => branch.isActive && branch.canManage,
  )?.id;

  return {
    code: '',
    nameEnglish: '',
    nameArabic: '',
    artworkUrl: '',
    descriptionEnglish: '',
    descriptionArabic: '',
    price: '',
    validityDays: '365',
    discountPercentage: '0',
    displayOrder: '0',
    branches: options.branches.map((branch) => ({
      branchId: String(branch.id),
      overridePrice: '',
      isActive: branch.id === firstActiveBranchId,
    })),
  };
}

export function membershipPlanToDraft(value: MembershipPlan): MembershipPlanDraft {
  return {
    code: value.code,
    nameEnglish: value.nameEnglish,
    nameArabic: value.nameArabic,
    artworkUrl: value.artworkUrl ?? '',
    descriptionEnglish: value.descriptionEnglish ?? '',
    descriptionArabic: value.descriptionArabic ?? '',
    price: String(value.price),
    validityDays: String(value.validityDays),
    discountPercentage: String(value.discountPercentage),
    displayOrder: String(value.displayOrder),
    branches: value.branches.map((branch) => ({
      branchId: String(branch.branchId),
      overridePrice: branch.overridePrice == null ? '' : String(branch.overridePrice),
      isActive: branch.isActive && branch.isBranchActive,
    })),
  };
}
