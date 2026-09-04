import { useMemo, useState } from 'react';
import type { PosPaymentMethod, PosSaleQuote } from '../../core/types';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { createKey } from '../../shared/utils/keys';
import { roundCurrency, safeNumber } from '../../shared/utils/numbers';

export function usePayments() {
  const [payments, setPayments] = useState<PaymentDraft[]>([]);
  const [isSplitPaymentOpen, setIsSplitPaymentOpen] = useState(false);

  function initializePayments(quote: PosSaleQuote, methods: PosPaymentMethod[]) {
    if (quote.totals.grandTotalAmount === 0 || methods.length === 0) {
      setPayments([]);
      setIsSplitPaymentOpen(false);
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
    setIsSplitPaymentOpen(false);
  }

  function resetPayments() {
    setPayments([]);
    setIsSplitPaymentOpen(false);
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
        const followsAmount =
          method?.isCash &&
          (!payment.cashTenderedText.trim() ||
            safeNumber(payment.cashTenderedText) === safeNumber(payment.amountText));
        return {
          ...payment,
          amountText,
          cashTenderedText: followsAmount ? amountText : payment.cashTenderedText,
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
    setIsSplitPaymentOpen(true);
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
        const cashTenderFollowsAmount =
          payment.cashTenderedText.trim() !== '' &&
          safeNumber(payment.cashTenderedText) === safeNumber(payment.amountText);
        return {
          ...payment,
          amountText: remaining,
          cashTenderedText: cashTenderFollowsAmount ? remaining : payment.cashTenderedText,
        };
      }),
    );
  }

  function setSplitPaymentOpen(
    open: boolean,
    methods: PosPaymentMethod[],
    billTotal: number,
    digits: number,
  ) {
    if (open) {
      setIsSplitPaymentOpen(true);
      return;
    }

    // Simple-payment mode must never hide active split rows. Collapse the draft to
    // one visible payment and make that row authoritative for the complete bill.
    setPayments((current) => {
      const first = current[0];
      if (!first) return current;

      const amountText = roundCurrency(billTotal, digits).toFixed(digits);
      const method = paymentMethod(methods, first.salonPaymentMethodId);
      const existingTender = safeNumber(first.cashTenderedText);
      return [
        {
          ...first,
          amountText,
          cashTenderedText: method?.isCash
            ? existingTender >= billTotal
              ? first.cashTenderedText
              : amountText
            : '',
          externalReference: method?.isCash ? '' : first.externalReference,
        },
      ];
    });
    setIsSplitPaymentOpen(false);
  }

  function paymentError(
    methods: PosPaymentMethod[],
    payment: PaymentDraft,
    copy: PaymentCopy,
  ): string | null {
    const amount = Number(payment.amountText);
    const method = paymentMethod(methods, payment.salonPaymentMethodId);
    if (!method || !Number.isFinite(amount) || amount <= 0) return copy.paymentAmountRequired;
    if (method.isCash) {
      const tender = Number(payment.cashTenderedText);
      if (!Number.isFinite(tender) || tender < amount) return copy.cashTenderRequired;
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
    setSplitPaymentOpen,
    updatePayment,
    updatePaymentAmount,
    useRemaining,
  };
}
