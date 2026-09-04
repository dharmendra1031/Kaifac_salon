import { useMemo, useState } from 'react';
import type { PosPaymentMethod, PosSaleQuote } from '../../core/types';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { createKey } from '../../shared/utils/keys';
import { roundCurrency, safeNumber } from '../../shared/utils/numbers';

export function usePayments() {
  const [payments, setPayments] = useState<PaymentDraft[]>([]);
  const [isSplitPaymentOpen, setSplitPaymentState] = useState(false);

  function initializePayments(quote: PosSaleQuote, methods: PosPaymentMethod[]) {
    if (quote.totals.grandTotalAmount === 0 || methods.length === 0) {
      setPayments([]);
      setSplitPaymentState(false);
      return;
    }
    const method = methods[0];
    const amount = quote.totals.grandTotalAmount.toFixed(quote.totals.currencyDecimalDigits);
    setPayments([
      {
        key: createKey('payment'),
        salonPaymentMethodId: method.salonPaymentMethodId,
        amountText: amount,
        cashTenderedText: method.isCash ? amount : '',
        externalReference: '',
      },
    ]);
    setSplitPaymentState(false);
  }

  function resetPayments() {
    setPayments([]);
    setSplitPaymentState(false);
  }

  function paymentMethod(methods: PosPaymentMethod[], id: number): PosPaymentMethod | null {
    return methods.find((method) => method.salonPaymentMethodId === id) ?? null;
  }

  function updatePayment(methods: PosPaymentMethod[], key: string, patch: Partial<PaymentDraft>) {
    setPayments((current) =>
      current.map((payment) => {
        if (payment.key !== key) return payment;
        const next = { ...payment, ...patch };
        if (patch.salonPaymentMethodId !== undefined) {
          const method = paymentMethod(methods, patch.salonPaymentMethodId);
          next.externalReference = '';
          next.cashTenderedText = method?.isCash ? next.amountText : '';
        }
        return next;
      }),
    );
  }

  function updatePaymentAmount(methods: PosPaymentMethod[], key: string, amountText: string) {
    setPayments((current) =>
      current.map((payment) => {
        if (payment.key !== key) return payment;
        const method = paymentMethod(methods, payment.salonPaymentMethodId);
        const amountChanged = safeNumber(amountText) !== safeNumber(payment.amountText);
        const followsAmount =
          method?.isCash &&
          (!payment.cashTenderedText.trim() ||
            safeNumber(payment.cashTenderedText) === safeNumber(payment.amountText));
        return {
          ...payment,
          amountText,
          cashTenderedText: followsAmount ? amountText : payment.cashTenderedText,
          externalReference: !method?.isCash && amountChanged ? '' : payment.externalReference,
        };
      }),
    );
  }

  function addPayment(methods: PosPaymentMethod[], paymentDifference: number, digits: number) {
    if (payments.length >= 10 || methods.length === 0) return;
    const amount = Math.max(paymentDifference, 0);
    const method = methods[0];
    setPayments((current) => [
      ...current,
      {
        key: createKey('payment'),
        salonPaymentMethodId: method.salonPaymentMethodId,
        amountText: amount > 0 ? amount.toFixed(digits) : '',
        cashTenderedText: method.isCash && amount > 0 ? amount.toFixed(digits) : '',
        externalReference: '',
      },
    ]);
    setSplitPaymentState(true);
  }

  function removePayment(key: string) {
    setPayments((current) => current.filter((payment) => payment.key !== key));
  }

  function useRemaining(key: string, billTotal: number, digits: number) {
    const otherTotal = payments
      .filter((payment) => payment.key !== key)
      .reduce((total, payment) => total + safeNumber(payment.amountText), 0);
    const remaining = Math.max(roundCurrency(billTotal - otherTotal, digits), 0).toFixed(digits);
    setPayments((current) =>
      current.map((payment) => {
        if (payment.key !== key) return payment;
        const amountChanged = safeNumber(remaining) !== safeNumber(payment.amountText);
        const cashTenderFollowsAmount =
          payment.cashTenderedText.trim() !== '' &&
          safeNumber(payment.cashTenderedText) === safeNumber(payment.amountText);
        return {
          ...payment,
          amountText: remaining,
          cashTenderedText: cashTenderFollowsAmount ? remaining : payment.cashTenderedText,
          // Cash rows never carry an external reference. For non-cash rows, changing
          // the amount invalidates the previously entered provider transaction reference.
          externalReference: amountChanged ? '' : payment.externalReference,
        };
      }),
    );
  }

  function setIsSplitPaymentOpen(open: boolean) {
    if (open) {
      setSplitPaymentState(true);
      return;
    }

    // Simple mode must not merely hide active split rows. Preserve the current
    // collected total in the first row so every submitted payment remains visible.
    setPayments((current) => {
      if (current.length <= 1) return current;
      const first = current[0];
      const total = roundCurrency(
        current.reduce((sum, payment) => sum + safeNumber(payment.amountText), 0),
        4,
      );
      const amountText = String(total);
      const tender = safeNumber(first.cashTenderedText);
      return [
        {
          ...first,
          amountText,
          cashTenderedText:
            first.cashTenderedText.trim() && tender < total ? amountText : first.cashTenderedText,
          // A reference captured for a partial non-cash payment cannot prove the new
          // consolidated amount. Force a fresh reference before completion.
          externalReference: '',
        },
      ];
    });
    setSplitPaymentState(false);
  }

  function paymentError(
    methods: PosPaymentMethod[],
    payment: PaymentDraft,
    copy: PaymentCopy,
    digits: number,
  ): string | null {
    const amount = Number(payment.amountText);
    const method = paymentMethod(methods, payment.salonPaymentMethodId);
    if (
      !method ||
      !Number.isFinite(amount) ||
      amount <= 0 ||
      roundCurrency(amount, digits) !== amount
    ) {
      return copy.paymentAmountRequired;
    }
    if (method.isCash) {
      const tender = Number(payment.cashTenderedText);
      if (
        !Number.isFinite(tender) ||
        tender < amount ||
        roundCurrency(tender, digits) !== tender
      ) {
        return copy.cashTenderRequired;
      }
    } else if (!payment.externalReference.trim()) {
      return copy.paymentReferenceRequired;
    }
    return null;
  }

  const paymentCount = payments.length;
  const paymentRawTotal = useMemo(
    () => payments.reduce((total, payment) => total + safeNumber(payment.amountText), 0),
    [payments],
  );

  return {
    addPayment,
    initializePayments,
    isSplitPaymentOpen,
    paymentCount,
    paymentError,
    paymentMethod,
    paymentRawTotal,
    payments,
    removePayment,
    resetPayments,
    setIsSplitPaymentOpen,
    setPayments,
    updatePayment,
    updatePaymentAmount,
    useRemaining,
  };
}
