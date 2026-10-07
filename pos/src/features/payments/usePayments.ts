import { useMemo, useState } from 'react';
import type { PosPaymentMethod, PosSaleQuote } from '../../core/types';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { createKey } from '../../shared/utils/keys';
import { safeNumber } from '../../shared/utils/numbers';
import { hasDistinctPaymentMethods } from './paymentMethods';

export function usePayments() {
  const [payments, setPayments] = useState<PaymentDraft[]>([]);
  const [preferredMethodId, setPreferredMethodId] = useState<number | null>(null);

  function initializePayments(quote: PosSaleQuote, methods: PosPaymentMethod[]) {
    if (quote.totals.grandTotalAmount === 0 || methods.length === 0) {
      setPayments([]);
      return;
    }
    setPayments([]);
    setPreferredMethodId(methods[0].salonPaymentMethodId);
  }

  function resetPayments() {
    setPayments([]);
    setPreferredMethodId(null);
  }

  function paymentMethod(methods: PosPaymentMethod[], id: number): PosPaymentMethod | null {
    return methods.find((method) => method.salonPaymentMethodId === id) ?? null;
  }

  function addPayment(payment: Omit<PaymentDraft, 'key'>) {
    setPayments((current) =>
      current.length >= 10 ||
      current.some((item) => item.salonPaymentMethodId === payment.salonPaymentMethodId)
        ? current
        : [...current, { ...payment, key: createKey('payment') }],
    );
  }

  function removePayment(key: string) {
    setPayments((current) => current.filter((payment) => payment.key !== key));
  }

  function selectSinglePayment(methods: PosPaymentMethod[], methodId: number) {
    const method = paymentMethod(methods, methodId);
    if (method) setPreferredMethodId(methodId);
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
    }
    return null;
  }

  const paymentCount = payments.length;
  const paymentRawTotal = useMemo(
    () => payments.reduce((total, payment) => total + safeNumber(payment.amountText), 0),
    [payments],
  );

  const hasUniqueMethods = hasDistinctPaymentMethods(
    payments.map((payment) => payment.salonPaymentMethodId),
  );

  return {
    addPayment,
    initializePayments,
    paymentCount,
    paymentError,
    paymentMethod,
    paymentRawTotal,
    preferredMethodId,
    hasUniqueMethods,
    payments,
    removePayment,
    selectSinglePayment,
    resetPayments,
    setPayments,
  };
}
