export interface ServiceCategory {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  displayOrder: number;
  isActive: boolean;
  versionNumber: number;
}

export interface SalonService {
  id: string;
  categoryId: string;
  categoryNameEnglish: string;
  categoryNameArabic: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  imageUrl: string | null;
  descriptionEnglish: string | null;
  descriptionArabic: string | null;
  durationMinutes: number;
  price: number;
  displayOrder: number;
  isActive: boolean;
  versionNumber: number;
}

export interface ServiceListResponse {
  currencyCode: string;
  currencySymbol: string;
  currencyDecimalDigits: number;
  items: SalonService[];
}

export interface ServiceCategoryDraft {
  code: string;
  nameEnglish: string;
  nameArabic: string;
  displayOrder: string;
}

export interface SalonServiceDraft {
  categoryId: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  imageUrl: string;
  descriptionEnglish: string;
  descriptionArabic: string;
  durationMinutes: string;
  price: string;
  displayOrder: string;
}

export interface ServiceFilters {
  categoryId: string;
  includeInactive: boolean;
  search: string;
}

export const emptyCategoryDraft: ServiceCategoryDraft = {
  code: '',
  nameEnglish: '',
  nameArabic: '',
  displayOrder: '0',
};

export const emptyServiceDraft: SalonServiceDraft = {
  categoryId: '',
  code: '',
  nameEnglish: '',
  nameArabic: '',
  imageUrl: '',
  descriptionEnglish: '',
  descriptionArabic: '',
  durationMinutes: '30',
  price: '0.000',
  displayOrder: '0',
};

export function categoryToDraft(category: ServiceCategory): ServiceCategoryDraft {
  return {
    code: category.code,
    nameEnglish: category.nameEnglish,
    nameArabic: category.nameArabic,
    displayOrder: String(category.displayOrder),
  };
}

export function serviceToDraft(service: SalonService): SalonServiceDraft {
  return {
    categoryId: service.categoryId,
    code: service.code,
    nameEnglish: service.nameEnglish,
    nameArabic: service.nameArabic,
    imageUrl: service.imageUrl ?? '',
    descriptionEnglish: service.descriptionEnglish ?? '',
    descriptionArabic: service.descriptionArabic ?? '',
    durationMinutes: String(service.durationMinutes),
    price: String(service.price),
    displayOrder: String(service.displayOrder),
  };
}
