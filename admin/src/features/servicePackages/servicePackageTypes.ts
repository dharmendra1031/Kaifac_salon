export interface PackageServiceOption {
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  defaultPrice: number;
  isActive: boolean;
  isCategoryActive: boolean;
  branchIds?: number[];
}

export interface PackageBranchOption {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
  canManage: boolean;
}

export interface ServicePackageOptions {
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  todayLocalDate: string;
  canManagePackageMaster: boolean;
  services: PackageServiceOption[];
  branches: PackageBranchOption[];
}

export interface ServicePackageItem {
  id: number;
  serviceId: number;
  serviceCode: string;
  serviceNameEnglish: string;
  serviceNameArabic: string;
  serviceDefaultPrice: number;
  allowedQuantity: number;
  validityDaysOverride: number | null;
  displayOrder: number;
  isActive: boolean;
  isServiceActive: boolean;
  versionNumber: number;
}

export interface ServicePackageBranch {
  id: number;
  branchId: number;
  branchCode: string;
  branchName: string;
  overridePrice: number | null;
  availableFrom: string | null;
  availableTo: string | null;
  isActive: boolean;
  isBranchActive: boolean;
  versionNumber: number;
}

export interface ServicePackage {
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  bannerImageUrl: string | null;
  descriptionEnglish: string | null;
  descriptionArabic: string | null;
  price: number;
  validityDays: number;
  displayOrder: number;
  isActive: boolean;
  isOperational: boolean;
  operationalBlockReason: string | null;
  versionNumber: number;
  items: ServicePackageItem[];
  branches: ServicePackageBranch[];
}

export interface ServicePackageListResponse {
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  items: ServicePackage[];
}

export interface ServicePackageFilters {
  branchId: string;
  includeInactive: boolean;
  search: string;
}

export interface PackageItemDraft {
  key: string;
  serviceId: string;
  allowedQuantity: string;
  validityDaysOverride: string;
  displayOrder: string;
}

export interface PackageBranchDraft {
  branchId: string;
  overridePrice: string;
  availableFrom: string;
  availableTo: string;
  isActive: boolean;
}

export interface ServicePackageDraft {
  code: string;
  nameEnglish: string;
  nameArabic: string;
  bannerImageUrl: string;
  descriptionEnglish: string;
  descriptionArabic: string;
  price: string;
  validityDays: string;
  displayOrder: string;
  items: PackageItemDraft[];
  branches: PackageBranchDraft[];
}

export interface BranchServicePrice {
  id: number;
  branchId: number;
  branchCode: string;
  branchName: string;
  serviceId: number;
  serviceCode: string;
  serviceNameEnglish: string;
  serviceNameArabic: string;
  defaultPrice: number;
  price: number;
  effectiveFrom: string;
  effectiveTo: string | null;
  isActive: boolean;
  versionNumber: number;
}

export interface BranchServicePriceListResponse {
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  items: BranchServicePrice[];
}

export interface BranchServicePriceDraft {
  branchId: string;
  serviceId: string;
  price: string;
  effectiveFrom: string;
  effectiveTo: string;
}

export function emptyPackageDraft(options: ServicePackageOptions): ServicePackageDraft {
  const firstActiveBranchId = options.branches.find((branch) => branch.isActive)?.id;
  return {
    code: '',
    nameEnglish: '',
    nameArabic: '',
    bannerImageUrl: '',
    descriptionEnglish: '',
    descriptionArabic: '',
    price: '',
    validityDays: '30',
    displayOrder: '0',
    items: [newPackageItem(0)],
    branches: options.branches.map((branch) => ({
      branchId: String(branch.id),
      overridePrice: '',
      availableFrom: '',
      availableTo: '',
      isActive: branch.id === firstActiveBranchId,
    })),
  };
}

export function packageToDraft(value: ServicePackage): ServicePackageDraft {
  return {
    code: value.code,
    nameEnglish: value.nameEnglish,
    nameArabic: value.nameArabic,
    bannerImageUrl: value.bannerImageUrl ?? '',
    descriptionEnglish: value.descriptionEnglish ?? '',
    descriptionArabic: value.descriptionArabic ?? '',
    price: String(value.price),
    validityDays: String(value.validityDays),
    displayOrder: String(value.displayOrder),
    items: value.items.map((item, index) => ({
      key: item.id.toString() || `item-${index}`,
      serviceId: String(item.serviceId),
      allowedQuantity: String(item.allowedQuantity),
      validityDaysOverride:
        item.validityDaysOverride == null ? '' : String(item.validityDaysOverride),
      displayOrder: String(item.displayOrder),
    })),
    branches: value.branches.map((branch) => ({
      branchId: String(branch.branchId),
      overridePrice: branch.overridePrice == null ? '' : String(branch.overridePrice),
      availableFrom: branch.availableFrom ?? '',
      availableTo: branch.availableTo ?? '',
      isActive: branch.isActive && branch.isBranchActive,
    })),
  };
}

export function newPackageItem(index: number): PackageItemDraft {
  return {
    key: `new-${Date.now()}-${index}-${Math.random().toString(36).slice(2)}`,
    serviceId: '',
    allowedQuantity: '1',
    validityDaysOverride: '',
    displayOrder: String(index),
  };
}

export function isServiceAssignedToBranch(
  service: PackageServiceOption,
  branchId: number,
): boolean {
  return Array.isArray(service.branchIds) && service.branchIds.includes(branchId);
}

export function emptyBranchPriceDraft(options: ServicePackageOptions): BranchServicePriceDraft {
  const branchId = options.branches.find((branch) => branch.isActive && branch.canManage)?.id;
  return {
    branchId: branchId?.toString() ?? '',
    serviceId:
      options.services
        .find((service) =>
          service.isActive &&
          service.isCategoryActive &&
          branchId !== undefined &&
          isServiceAssignedToBranch(service, branchId),
        )
        ?.id.toString() ?? '',
    price: '',
    effectiveFrom: options.todayLocalDate,
    effectiveTo: '',
  };
}

export function branchPriceToDraft(value: BranchServicePrice): BranchServicePriceDraft {
  return {
    branchId: String(value.branchId),
    serviceId: String(value.serviceId),
    price: String(value.price),
    effectiveFrom: value.effectiveFrom,
    effectiveTo: value.effectiveTo ?? '',
  };
}
