import type { PosDiscountMethod, PosSaleDraft } from '../../core/types';

export type CartLine = PosSaleDraft['lines'][number];

export interface LineDiscountDraft {
  calculationMethod: PosDiscountMethod;
  valueText: string;
  reason: string;
}

export interface LineOverrideDraft {
  priceText: string;
  reason: string;
}

export interface BillOptionsDraft {
  discount: LineDiscountDraft;
  notes: string;
}

export const emptyLineDiscount: LineDiscountDraft = {
  calculationMethod: 'AMOUNT',
  valueText: '',
  reason: '',
};

export const emptyLineOverride: LineOverrideDraft = { priceText: '', reason: '' };
