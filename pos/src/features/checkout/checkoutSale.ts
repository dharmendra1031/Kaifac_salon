import type { PosSaleDraft } from '../../core/types';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import { posItemKey } from '../../shared/utils/itemTypes';
import type { LineDiscountDraft, LineOverrideDraft } from '../cart/cartTypes';
import type { CheckoutSaleRequest } from './checkoutTypes';

export type CheckoutSaleContext = {
  appointmentId: number | null;
  customerId: number | null;
  lineDiscounts: Record<string, LineDiscountDraft>;
  lineEmployeeIds: Record<string, number>;
  lineOverrides: Record<string, LineOverrideDraft>;
  localBusinessDate: string | null;
  walkInCustomer: string;
};

/** Pure mapping from editable POS state to the backend sale contract. */
export function buildCheckoutSaleRequest(
  draft: PosSaleDraft,
  context: CheckoutSaleContext,
): CheckoutSaleRequest {
  const discounts: CheckoutSaleRequest['discounts'] = [];
  const invoiceDiscountValue = Number(draft.discount.valueText);

  if (
    draft.discount.valueText.trim() &&
    Number.isFinite(invoiceDiscountValue) &&
    invoiceDiscountValue > 0
  ) {
    discounts.push({
      lineIndex: null,
      calculationMethod: draft.discount.calculationMethod,
      value: invoiceDiscountValue,
      reason: draft.discount.reason.trim(),
    });
  }

  draft.lines.forEach((line, lineIndex) => {
    const lineDiscount = context.lineDiscounts[posItemKey(line)];
    const value = Number(lineDiscount?.valueText);
    if (lineDiscount?.valueText.trim() && Number.isFinite(value) && value > 0) {
      discounts.push({
        lineIndex,
        calculationMethod: lineDiscount.calculationMethod,
        value,
        reason: lineDiscount.reason.trim(),
      });
    }
  });

  return {
    branchId: draft.branchId,
    customerId: context.customerId,
    guestName: context.customerId ? null : draft.guestName.trim() || context.walkInCustomer,
    guestMobile: context.customerId ? null : draft.guestMobile.trim() || null,
    appointmentId: context.appointmentId,
    localBusinessDate: context.localBusinessDate,
    notes: draft.notes.trim() || null,
    lines: draft.lines.map((line) => {
      const lineKey = posItemKey(line);
      const override = context.lineOverrides[lineKey];
      const overrideValue = Number(override?.priceText);
      const hasOverride =
        Boolean(override?.priceText.trim()) &&
        Number.isFinite(overrideValue) &&
        overrideValue !== line.unitPrice;
      const employeeId = line.type === 'SERVICE' ? context.lineEmployeeIds[lineKey] : null;

      return {
        type: line.type,
        itemId: line.id,
        quantity: line.quantity,
        chargedUnitPrice: hasOverride ? overrideValue : null,
        priceOverrideReason: hasOverride ? override.reason.trim() || null : null,
        notes: null,
        employees: employeeId
          ? [{ employeeId, isPrimary: true, contributionPercentage: null }]
          : [],
      };
    }),
    discounts,
  };
}

/** Validation used before quote/sale calls. No React or browser state is touched here. */
export function checkoutAdjustmentErrors(
  draft: PosSaleDraft,
  lineDiscounts: Record<string, LineDiscountDraft>,
  lineOverrides: Record<string, LineOverrideDraft>,
  copy: CheckoutCopy,
): string[] {
  const errors: string[] = [];

  if (draft.discount.valueText.trim()) {
    const value = Number(draft.discount.valueText);
    if (
      !Number.isFinite(value) ||
      value <= 0 ||
      (draft.discount.calculationMethod === 'PERCENTAGE' && value > 100)
    )
      errors.push(copy.invalidDiscount);
    if (!draft.discount.reason.trim()) errors.push(copy.reasonRequired);
  }

  draft.lines.forEach((line) => {
    const lineKey = posItemKey(line);
    const discount = lineDiscounts[lineKey];
    if (discount?.valueText.trim()) {
      const value = Number(discount.valueText);
      if (
        !Number.isFinite(value) ||
        value <= 0 ||
        (discount.calculationMethod === 'PERCENTAGE' && value > 100)
      )
        errors.push(copy.invalidDiscount);
      if (!discount.reason.trim()) errors.push(copy.reasonRequired);
    }

    const override = lineOverrides[lineKey];
    if (override?.priceText.trim()) {
      const value = Number(override.priceText);
      if (!Number.isFinite(value) || value < 0) errors.push(copy.invalidPrice);
      if (value !== line.unitPrice && !override.reason.trim()) errors.push(copy.reasonRequired);
    }
  });

  return [...new Set(errors)];
}
