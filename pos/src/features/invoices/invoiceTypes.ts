import { posTranslations } from '../../core/i18n';
import type { PosInvoiceSummary } from '../../core/types';

export type InvoiceCopy = (typeof posTranslations)['en'];
export type InvoiceActionMode = 'refund' | 'void' | null;

export type PosInvoicePage = {
  items: PosInvoiceSummary[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};

export type RefundRow = {
  parentPaymentId: number;
  salonPaymentMethodId: number;
  amount: number;
  externalReference: string | null;
  maskedDisplayData: null;
};
