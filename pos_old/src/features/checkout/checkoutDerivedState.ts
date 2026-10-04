import type { PosSaleDraft, PosSaleQuote } from '../../core/types';
import type { LineDiscountDraft, LineOverrideDraft } from '../cart/cartTypes';
import type { PaymentDraft } from '../payments/paymentTypes';
import { roundCurrency, safeNumber } from '../../shared/utils/numbers';

type DraftDataContext = {
  appointmentId: number | null;
  hasSelectedCustomer: boolean;
  isDefaultWalkIn: boolean;
  lineDiscounts: Record<string, LineDiscountDraft>;
  lineEmployeeIds: Record<string, number>;
  lineOverrides: Record<string, LineOverrideDraft>;
};

/** Central definition of whether resetting checkout could discard operator work. */
export function hasCheckoutDraftData(draft: PosSaleDraft, context: DraftDataContext): boolean {
  const hasLineAdjustments =
    Object.values(context.lineDiscounts).some((item) => item.valueText.trim()) ||
    Object.values(context.lineOverrides).some((item) => item.priceText.trim());

  return Boolean(
    draft.lines.length ||
      (!context.isDefaultWalkIn && draft.guestName.trim()) ||
      draft.guestMobile.trim() ||
      draft.notes.trim() ||
      draft.discount.valueText.trim() ||
      context.hasSelectedCustomer ||
      context.appointmentId ||
      Object.values(context.lineEmployeeIds).some(Boolean) ||
      hasLineAdjustments,
  );
}

export function getCheckoutPaymentSummary(
  quote: PosSaleQuote | null,
  payments: PaymentDraft[],
  digits: number,
) {
  const paymentTotal = roundCurrency(
    payments.reduce((total, payment) => total + safeNumber(payment.amountText), 0),
    digits,
  );
  const billTotal = quote?.totals.grandTotalAmount ?? 0;

  return {
    billTotal,
    paymentTotal,
    paymentDifference: roundCurrency(billTotal - paymentTotal, digits),
  };
}
