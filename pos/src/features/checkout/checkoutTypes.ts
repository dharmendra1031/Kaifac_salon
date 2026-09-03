import { checkoutTranslations } from '../../core/i18n';
import type {
  PosCustomerSummary,
  PosDiscountMethod,
  PosItemType,
  PosSaleDraft,
} from '../../core/types';

export type CheckoutSaleRequest = {
  branchId: number;
  customerId: number | null;
  guestName: string | null;
  guestMobile: string | null;
  appointmentId: number | null;
  localBusinessDate: string | null;
  notes: string | null;
  lines: Array<{
    type: PosItemType;
    itemId: number;
    quantity: number;
    chargedUnitPrice: number | null;
    priceOverrideReason: string | null;
    notes: null;
    employees: Array<{
      employeeId: number;
      isPrimary: boolean;
      contributionPercentage: number | null;
    }>;
  }>;
  discounts: Array<{
    lineIndex: number | null;
    calculationMethod: PosDiscountMethod;
    value: number;
    reason: string;
  }>;
};

export type SelectedCustomer = Pick<
  PosCustomerSummary,
  'id' | 'code' | 'fullName' | 'mobile'
>;

export type LineDiscountDraft = {
  calculationMethod: PosDiscountMethod;
  valueText: string;
  reason: string;
};

export type LineOverrideDraft = {
  priceText: string;
  reason: string;
};

export type BillOptionsDraft = {
  discount: LineDiscountDraft;
  notes: string;
};

export type PaymentDraft = {
  key: string;
  salonPaymentMethodId: number;
  amountText: string;
  cashTenderedText: string;
  externalReference: string;
};

export type MobileView = 'catalog' | 'cart';
export type CheckoutCopy = (typeof checkoutTranslations)['en'];
export type CartLine = PosSaleDraft['lines'][number];

export const emptyLineDiscount: LineDiscountDraft = {
  calculationMethod: 'AMOUNT',
  valueText: '',
  reason: '',
};

export const emptyLineOverride: LineOverrideDraft = {
  priceText: '',
  reason: '',
};
