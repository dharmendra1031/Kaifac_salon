export interface PaymentDraft {
  key: string;
  salonPaymentMethodId: number;
  amountText: string;
  cashTenderedText: string;
  externalReference: string;
}

import { checkoutTranslations } from '../../core/i18n';

export type PaymentCopy = (typeof checkoutTranslations)['en'];
