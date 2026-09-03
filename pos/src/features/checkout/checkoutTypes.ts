import type {
  PosDiscountMethod,
  PosItemType,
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

export type MobileView = 'catalog' | 'cart';
