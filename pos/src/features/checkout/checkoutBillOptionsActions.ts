import { checkoutTranslations } from '../../core/i18n';
import type { PosDiscountDraft } from '../../core/types';
import type { BillOptionsDraft } from '../cart/cartTypes';

type CheckoutCopy = (typeof checkoutTranslations)['en'];

interface CheckoutBillOptionsActionsOptions {
  canAdjust: boolean;
  copy: CheckoutCopy;
  currentDiscount: PosDiscountDraft;
  currentNotes: string;
  draft: BillOptionsDraft;
  setDiscount: (value: PosDiscountDraft) => void;
  setDraft: (value: BillOptionsDraft) => void;
  setError: (value: string | null) => void;
  setNotes: (value: string) => void;
  setOpen: (value: boolean) => void;
}

/** Encapsulates the bill-level discount/notes dialog workflow. */
export function createCheckoutBillOptionsActions({
  canAdjust,
  copy,
  currentDiscount,
  currentNotes,
  draft,
  setDiscount,
  setDraft,
  setError,
  setNotes,
  setOpen,
}: CheckoutBillOptionsActionsOptions) {
  function open() {
    setDraft({ discount: { ...currentDiscount }, notes: currentNotes });
    setError(null);
    setOpen(true);
  }

  function close() {
    setError(null);
    setOpen(false);
  }

  function apply() {
    const valueText = draft.discount.valueText.trim();
    const reason = draft.discount.reason.trim();
    if (canAdjust && valueText) {
      const value = Number(valueText);
      if (
        !Number.isFinite(value) ||
        value <= 0 ||
        (draft.discount.calculationMethod === 'PERCENTAGE' && value > 100)
      ) {
        setError(copy.invalidDiscount);
        return;
      }
      if (!reason) {
        setError(copy.reasonRequired);
        return;
      }
    }

    if (canAdjust) {
      setDiscount({
        ...draft.discount,
        valueText,
        reason: valueText ? reason : '',
      });
    }
    setNotes(draft.notes.trim());
    setError(null);
    setOpen(false);
  }

  return { apply, close, open };
}
