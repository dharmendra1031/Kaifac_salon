import { useEffect, useRef, useState, type Dispatch, type SetStateAction } from 'react';
import type { PosInvoice, PosSaleDraft, PosWorkspace } from '../../core/types';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';
import type { PosCheckoutCopy } from '../../shared/types/posCopy';
import { errorMessage } from '../../shared/utils/errors';
import { createKey } from '../../shared/utils/keys';
import { roundCurrency } from '../../shared/utils/numbers';
import type { LineDiscountDraft, LineOverrideDraft } from '../cart/cartTypes';
import type { PaymentDraft } from '../payments/paymentTypes';
import { usePayments } from '../payments/usePayments';
import { getCheckoutPaymentSummary } from './checkoutDerivedState';
import { postCheckoutSale, requestCheckoutQuote } from './checkoutApi';
import type { CheckoutSaleRequest } from './checkoutTypes';

interface CheckoutPaymentFlowOptions {
  accessToken: string;
  appointmentId: number | null;
  buildSaleRequest: () => CheckoutSaleRequest;
  copy: PosCheckoutCopy;
  draft: PosSaleDraft;
  heldBillId: number | null;
  heldBillVersionNumber: number | null;
  lineDiscounts: Record<string, LineDiscountDraft>;
  lineEmployeeIds: Record<string, number>;
  lineOverrides: Record<string, LineOverrideDraft>;
  onSaleCommitted: () => void;
  quoteFailedMessage: string;
  saleFailedMessage: string;
  selectedCustomerId: number | null;
  sessionIdentity: string;
  setError: Dispatch<SetStateAction<string | null>>;
  setIsPaymentOpen: Dispatch<SetStateAction<boolean>>;
  setIsPaymentReviewOpen: Dispatch<SetStateAction<boolean>>;
  setValidationAttempted: Dispatch<SetStateAction<boolean>>;
  validateAdjustments: () => string[];
  workspace: PosWorkspace | null;
}

/** Owns quoting, payment editing/review, and idempotent sale completion. */
export function useCheckoutPaymentFlow(options: CheckoutPaymentFlowOptions) {
  const payments = usePayments();
  const quoteRequestSequenceRef = useRef(0);
  const saleIdempotencyKeyRef = useRef<string | null>(null);
  const sessionIdentityRef = useRef(options.sessionIdentity);
  const pendingHeldPaymentStateRef = useRef<Pick<
    HeldCheckoutContext,
    'payments' | 'isSplitPaymentOpen'
  > | null>(null);
  const [quote, setQuote] = useState<Awaited<ReturnType<typeof requestCheckoutQuote>> | null>(null);
  const [isQuoting, setIsQuoting] = useState(false);
  const [isCompleting, setIsCompleting] = useState(false);
  const [completedInvoice, setCompletedInvoice] = useState<PosInvoice | null>(null);
  sessionIdentityRef.current = options.sessionIdentity;

  const digits =
    quote?.totals.currencyDecimalDigits ?? options.workspace?.branch.currencyDecimalDigits ?? 2;
  const { billTotal, paymentDifference, paymentTotal } = getCheckoutPaymentSummary(
    quote,
    payments.payments,
    digits,
  );

  useEffect(() => {
    quoteRequestSequenceRef.current += 1;
    setIsQuoting(false);
    setQuote(null);
    payments.resetPayments();
    options.setIsPaymentReviewOpen(false);
    options.setIsPaymentOpen(false);
    saleIdempotencyKeyRef.current = null;

    if (!options.workspace || options.draft.lines.length === 0) return;
    if (options.validateAdjustments().length > 0) return;
    const timer = window.setTimeout(() => void calculateQuote(true), 220);
    return () => window.clearTimeout(timer);
  }, [
    options.workspace,
    options.draft,
    options.selectedCustomerId,
    options.appointmentId,
    options.heldBillId,
    options.heldBillVersionNumber,
    options.lineEmployeeIds,
    options.lineDiscounts,
    options.lineOverrides,
  ]);

  async function calculateQuote(silent = false) {
    const requestSequence = ++quoteRequestSequenceRef.current;
    if (!silent) options.setValidationAttempted(true);
    const errors = options.validateAdjustments();
    if (!options.workspace || options.draft.lines.length === 0 || errors.length > 0) {
      setIsQuoting(false);
      if (!silent && errors.length > 0) options.setError(errors[0]);
      return;
    }

    setIsQuoting(true);
    if (!silent) options.setError(null);
    try {
      const result = await requestCheckoutQuote(options.accessToken, options.buildSaleRequest());
      if (requestSequence !== quoteRequestSequenceRef.current) return;
      setQuote(result);
      const heldPaymentState = pendingHeldPaymentStateRef.current;
      if (heldPaymentState) {
        payments.setPayments(heldPaymentState.payments);
        payments.setIsSplitPaymentOpen(heldPaymentState.isSplitPaymentOpen);
        pendingHeldPaymentStateRef.current = null;
      } else {
        payments.initializePayments(result, options.workspace.paymentMethods);
      }
      saleIdempotencyKeyRef.current = createKey('pos');
      options.setError(null);
    } catch (caught: unknown) {
      if (requestSequence !== quoteRequestSequenceRef.current) return;
      setQuote(null);
      payments.resetPayments();
      options.setError(errorMessage(caught, options.quoteFailedMessage));
    } finally {
      if (requestSequence === quoteRequestSequenceRef.current) setIsQuoting(false);
    }
  }

  function paymentMethod(id: number) {
    return payments.paymentMethod(options.workspace?.paymentMethods ?? [], id);
  }

  function paymentError(payment: PaymentDraft) {
    return payments.paymentError(options.workspace?.paymentMethods ?? [], payment, options.copy);
  }

  const allPaymentsValid = Boolean(
    quote &&
      (billTotal === 0
        ? payments.payments.length === 0
        : payments.payments.length > 0 &&
          payments.payments.length <= 10 &&
          payments.payments.every((payment) => !paymentError(payment)) &&
          roundCurrency(paymentTotal, digits) === roundCurrency(billTotal, digits)),
  );

  function requestPaymentReview() {
    options.setValidationAttempted(true);
    if (!allPaymentsValid) {
      options.setError(
        paymentDifference !== 0
          ? options.copy.paymentTotalMismatch
          : (payments.payments.map(paymentError).find(Boolean) ??
              options.copy.paymentTotalMismatch),
      );
      return;
    }
    options.setError(null);
    options.setIsPaymentReviewOpen(true);
  }

  async function completeSale() {
    if (
      !options.workspace ||
      !quote ||
      !allPaymentsValid ||
      !options.workspace.branch.canCreateSale ||
      isCompleting
    )
      return;

    const idempotencyKey = saleIdempotencyKeyRef.current ?? createKey('pos');
    saleIdempotencyKeyRef.current = idempotencyKey;
    const operationOwner = options.sessionIdentity;
    setIsCompleting(true);
    options.setError(null);

    try {
      const paymentRows = payments.payments.map((payment) => {
        const method = paymentMethod(payment.salonPaymentMethodId)!;
        return {
          salonPaymentMethodId: payment.salonPaymentMethodId,
          amount: Number(payment.amountText),
          cashTenderedAmount: method.isCash ? Number(payment.cashTenderedText) : null,
          externalReference: method.isCash ? null : payment.externalReference.trim(),
          maskedDisplayData: null as null,
        };
      });
      const result = await postCheckoutSale(
        options.accessToken,
        options.buildSaleRequest(),
        paymentRows,
        idempotencyKey,
        options.heldBillId,
        options.heldBillVersionNumber,
      );
      if (sessionIdentityRef.current !== operationOwner) return;

      // Successful commit ke baad local active checkout turant clear hota hai. Invoice
      // result memory me rehta hai, isliye receipt screen safe hai aur page refresh par
      // wahi cart accidentally dobara charge nahi ho sakta.
      options.onSaleCommitted();
      setCompletedInvoice(result);
      options.setIsPaymentReviewOpen(false);
      options.setIsPaymentOpen(false);
      saleIdempotencyKeyRef.current = null;
    } catch (caught: unknown) {
      options.setError(errorMessage(caught, options.saleFailedMessage));
    } finally {
      setIsCompleting(false);
    }
  }

  function resetPaymentFlow() {
    pendingHeldPaymentStateRef.current = null;
    quoteRequestSequenceRef.current += 1;
    setQuote(null);
    payments.resetPayments();
    setCompletedInvoice(null);
    setIsQuoting(false);
    options.setIsPaymentReviewOpen(false);
    options.setIsPaymentOpen(false);
  }

  function restoreHeldPayments(context: HeldCheckoutContext) {
    pendingHeldPaymentStateRef.current = {
      payments: context.payments,
      isSplitPaymentOpen: context.isSplitPaymentOpen,
    };
  }

  return {
    ...payments,
    addPayment: () =>
      payments.addPayment(options.workspace?.paymentMethods ?? [], paymentDifference, digits),
    allPaymentsValid,
    billTotal,
    calculateQuote,
    completeSale,
    completedInvoice,
    digits,
    isCompleting,
    isQuoting,
    paymentDifference,
    paymentError,
    paymentMethod,
    paymentTotal,
    quote,
    requestPaymentReview,
    resetPaymentFlow,
    restoreHeldPayments,
    updatePayment: (key: string, patch: Partial<PaymentDraft>) =>
      payments.updatePayment(options.workspace?.paymentMethods ?? [], key, patch),
    updatePaymentAmount: (key: string, amountText: string) =>
      payments.updatePaymentAmount(options.workspace?.paymentMethods ?? [], key, amountText),
  };
}
