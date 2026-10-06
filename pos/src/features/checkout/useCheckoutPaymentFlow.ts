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
import { loadInvoiceReport, openInvoicePreview } from '../invoices/useInvoiceReport';
import { isUncertainSaleCompletionError } from './completionState';
import { restorableInvoiceReservationKey } from './invoiceReservationPolicy';
import { getCheckoutPaymentSummary } from './checkoutDerivedState';
import {
  postCheckoutSale,
  requestCheckoutQuote,
  reserveCheckoutInvoiceNumber,
} from './checkoutApi';
import {
  clearPendingSaleCompletion,
  readPendingSaleCompletion,
  writePendingSaleCompletion,
} from './pendingSaleRecovery';
import type { CheckoutSaleRequest } from './checkoutTypes';

interface CheckoutPaymentFlowOptions {
  accessToken: string;
  appointmentId: number | null;
  buildSaleRequest: () => CheckoutSaleRequest;
  copy: PosCheckoutCopy;
  draft: PosSaleDraft;
  isDraftHydrated: boolean;
  isCheckoutContextReady: boolean;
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
  userId: number;
  posNo: number;
  setError: Dispatch<SetStateAction<string | null>>;
  setIsPaymentOpen: Dispatch<SetStateAction<boolean>>;
  setIsPaymentReviewOpen: Dispatch<SetStateAction<boolean>>;
  setValidationAttempted: Dispatch<SetStateAction<boolean>>;
  validateAdjustments: () => string[];
  workspace: PosWorkspace | null;
}

interface PendingSaleCompletion {
  accessToken: string;
  heldBillId: number | null;
  heldBillVersionNumber: number | null;
  idempotencyKey: string;
  operationOwner: string;
  payments: Array<{
    salonPaymentMethodId: number;
    amount: number;
    cashTenderedAmount: number | null;
    externalReference: string | null;
    maskedDisplayData: null;
  }>;
  sale: CheckoutSaleRequest;
}

/** Owns quoting, payment editing/review, and idempotent sale completion. */
export function useCheckoutPaymentFlow(options: CheckoutPaymentFlowOptions) {
  const payments = usePayments();
  const [restoredCompletion] = useState(() => readPendingSaleCompletion(options.sessionIdentity));
  const quoteRequestSequenceRef = useRef(0);
  const reservationRequestSequenceRef = useRef(0);
  const lastReservationErrorRef = useRef<string | null>(null);
  const reservationStorageKey = `pos:invoice-number:${options.sessionIdentity}`;
  const saleIdempotencyKeyRef = useRef<string | null>(readReservationKey(reservationStorageKey));
  const reservationBranchIdRef = useRef(options.draft.branchId);
  const reservationSessionIdentityRef = useRef(options.sessionIdentity);
  const sessionIdentityRef = useRef(options.sessionIdentity);
  const pendingCompletionRef = useRef<PendingSaleCompletion | null>(
    restoredCompletion
      ? {
          ...restoredCompletion,
          accessToken: options.accessToken,
          operationOwner: options.sessionIdentity,
        }
      : null,
  );
  const pendingHeldPaymentStateRef = useRef<Pick<
    HeldCheckoutContext,
    'payments' | 'isSplitPaymentOpen'
  > | null>(null);
  const [quote, setQuote] = useState<Awaited<ReturnType<typeof requestCheckoutQuote>> | null>(null);
  const [invoiceNumber, setInvoiceNumber] = useState<string | null>(null);
  const [invoiceReservationError, setInvoiceReservationError] = useState<string | null>(null);
  const [reservationCycle, setReservationCycle] = useState(0);
  const [isQuoting, setIsQuoting] = useState(false);
  const [isCompleting, setIsCompleting] = useState(false);
  const [isCompletionUncertain, setIsCompletionUncertain] = useState(Boolean(restoredCompletion));
  const [completedInvoice, setCompletedInvoice] = useState<PosInvoice | null>(null);
  sessionIdentityRef.current = options.sessionIdentity;

  const isCompletionLocked = isCompleting || isCompletionUncertain;
  const digits =
    quote?.totals.currencyDecimalDigits ?? options.workspace?.branch.currencyDecimalDigits ?? 2;
  const { billTotal, paymentDifference, paymentTotal } = getCheckoutPaymentSummary(
    quote,
    payments.payments,
    digits,
  );

  useEffect(() => {
    const stored = readPendingSaleCompletion(options.sessionIdentity);
    pendingCompletionRef.current = stored
      ? { ...stored, accessToken: options.accessToken, operationOwner: options.sessionIdentity }
      : null;
    setIsCompletionUncertain(Boolean(stored));
  }, [options.accessToken, options.sessionIdentity]);

  useEffect(() => {
    if (
      reservationBranchIdRef.current !== options.draft.branchId ||
      reservationSessionIdentityRef.current !== options.sessionIdentity
    ) {
      saleIdempotencyKeyRef.current = null;
      clearReservationKey(reservationStorageKey);
      setInvoiceNumber(null);
      setInvoiceReservationError(null);
      lastReservationErrorRef.current = null;
    }
    reservationBranchIdRef.current = options.draft.branchId;
    reservationSessionIdentityRef.current = options.sessionIdentity;
    if (
      pendingCompletionRef.current ||
      !options.isDraftHydrated ||
      !options.isCheckoutContextReady ||
      !options.workspace?.branch.canCreateSale ||
      options.workspace.branch.id !== options.draft.branchId
    )
      return;

    const requestSequence = ++reservationRequestSequenceRef.current;
    const key = saleIdempotencyKeyRef.current ?? createKey('pos');
    saleIdempotencyKeyRef.current = key;
    saveReservationKey(reservationStorageKey, key);
    setInvoiceReservationError(null);
    void reserveCheckoutInvoiceNumber(options.accessToken, options.draft.branchId, key)
      .then((reservation) => {
        if (requestSequence !== reservationRequestSequenceRef.current) return;
        setInvoiceNumber(reservation.invoiceNumber);
        setInvoiceReservationError(null);
        const previousError = lastReservationErrorRef.current;
        lastReservationErrorRef.current = null;
        if (previousError)
          options.setError((current) => (current === previousError ? null : current));
      })
      .catch((caught: unknown) => {
        if (requestSequence !== reservationRequestSequenceRef.current) return;
        const message = errorMessage(
          caught,
          'Invoice number could not be reserved. Retry before payment.',
        );
        lastReservationErrorRef.current = message;
        setInvoiceReservationError(message);
        options.setError(message);
      });
    return () => {
      reservationRequestSequenceRef.current += 1;
    };
  }, [
    options.accessToken,
    options.draft.branchId,
    options.isDraftHydrated,
    options.isCheckoutContextReady,
    options.sessionIdentity,
    options.workspace,
    reservationCycle,
  ]);

  useEffect(() => {
    // Unknown payment outcome ko edit/requote karke nayi financial request me convert nahi karte.
    if (pendingCompletionRef.current) return;

    quoteRequestSequenceRef.current += 1;
    setIsQuoting(false);
    setQuote(null);
    payments.resetPayments();
    options.setIsPaymentReviewOpen(false);
    options.setIsPaymentOpen(false);
    if (!options.isCheckoutContextReady || !options.workspace || options.draft.lines.length === 0)
      return;
    if (options.validateAdjustments().length > 0) return;
    const timer = window.setTimeout(() => void calculateQuote(true), 220);
    return () => window.clearTimeout(timer);
  }, [
    options.workspace,
    options.isDraftHydrated,
    options.isCheckoutContextReady,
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
    if (pendingCompletionRef.current) return;

    const requestSequence = ++quoteRequestSequenceRef.current;
    if (!silent) options.setValidationAttempted(true);
    const errors = options.validateAdjustments();
    if (
      !options.isCheckoutContextReady ||
      !options.workspace ||
      options.draft.lines.length === 0 ||
      errors.length > 0
    ) {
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
      if (!lastReservationErrorRef.current) options.setError(null);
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
          payments.hasUniqueMethods &&
          payments.payments.every((payment) => !paymentError(payment)) &&
          roundCurrency(paymentTotal, digits) === roundCurrency(billTotal, digits)),
  );

  function requestPaymentReview() {
    if (isCompletionLocked) return;

    if (!invoiceNumber) {
      options.setError(invoiceReservationError ?? 'Reserve an invoice number before payment.');
      return;
    }

    options.setValidationAttempted(true);
    if (!allPaymentsValid) {
      options.setError(
        !payments.hasUniqueMethods
          ? 'Use a different payment method for each split payment.'
          : paymentDifference !== 0
            ? options.copy.paymentTotalMismatch
            : (payments.payments.map(paymentError).find(Boolean) ??
              options.copy.paymentTotalMismatch),
      );
      return;
    }
    options.setError(null);
    options.setIsPaymentReviewOpen(true);
  }

  function buildPendingCompletion(): PendingSaleCompletion | null {
    if (
      !options.workspace ||
      !options.isDraftHydrated ||
      !options.isCheckoutContextReady ||
      !quote ||
      !allPaymentsValid ||
      !invoiceNumber ||
      !options.workspace.branch.canCreateSale
    ) {
      return null;
    }

    const idempotencyKey = saleIdempotencyKeyRef.current;
    if (!idempotencyKey) return null;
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

    return {
      accessToken: options.accessToken,
      heldBillId: options.heldBillId,
      heldBillVersionNumber: options.heldBillVersionNumber,
      idempotencyKey,
      operationOwner: options.sessionIdentity,
      payments: paymentRows,
      sale: options.buildSaleRequest(),
    };
  }

  async function completeSale() {
    if (isCompleting) return;

    const attempt = pendingCompletionRef.current ?? buildPendingCompletion();
    if (!attempt) return;
    if (attempt.operationOwner !== options.sessionIdentity) {
      pendingCompletionRef.current = null;
      setIsCompletionUncertain(false);
      return;
    }

    if (options.workspace && attempt.sale.branchId !== options.workspace.branch.id) {
      options.setError(
        'The pending sale belongs to a different branch. Sign in to that branch to recover it.',
      );
      return;
    }

    if (
      !writePendingSaleCompletion(options.sessionIdentity, {
        heldBillId: attempt.heldBillId,
        heldBillVersionNumber: attempt.heldBillVersionNumber,
        idempotencyKey: attempt.idempotencyKey,
        payments: attempt.payments,
        sale: attempt.sale,
      })
    ) {
      options.setError(
        'Sale recovery storage is unavailable. Enable session storage before completing this sale.',
      );
      return;
    }

    // The tab must open directly from the Confirm click, before the network request.
    const preview = openInvoicePreview();
    pendingCompletionRef.current = attempt;
    setIsCompleting(true);
    setIsCompletionUncertain(false);
    options.setError(null);

    try {
      const result = await postCheckoutSale(
        attempt.accessToken,
        attempt.sale,
        attempt.payments,
        attempt.idempotencyKey,
        attempt.heldBillId,
        attempt.heldBillVersionNumber,
      );
      if (sessionIdentityRef.current !== attempt.operationOwner) return;

      pendingCompletionRef.current = null;
      clearPendingSaleCompletion(attempt.operationOwner);
      setIsCompletionUncertain(false);
      saleIdempotencyKeyRef.current = null;
      clearReservationKey(reservationStorageKey);
      setInvoiceNumber(null);
      setReservationCycle((value) => value + 1);

      // Server commit confirm hone ke baad hi local checkout clear hota hai.
      options.onSaleCommitted();
      setCompletedInvoice(result);
      options.setIsPaymentReviewOpen(false);
      options.setIsPaymentOpen(false);
      if (preview) {
        void loadInvoiceReport(preview, result.invoice.id, attempt.accessToken).catch(
          (caught: unknown) => {
            options.setError(
              `Sale completed, but the invoice PDF could not be opened: ${errorMessage(caught, 'Please retry with Print.')}`,
            );
          },
        );
      } else {
        options.setError(
          'Sale completed. Allow pop-ups for this POS site, then use Print to open the invoice PDF.',
        );
      }
    } catch (caught: unknown) {
      if (preview && !preview.closed) preview.close();
      if (isUncertainSaleCompletionError(caught)) {
        // Same exact payload aur idempotency key next Confirm par replay hoga.
        setIsCompletionUncertain(true);
      } else {
        pendingCompletionRef.current = null;
        clearPendingSaleCompletion(attempt.operationOwner);
        setIsCompletionUncertain(false);
      }
      options.setError(errorMessage(caught, options.saleFailedMessage));
    } finally {
      setIsCompleting(false);
    }
  }

  function resetPaymentFlow(preserveInvoiceReservation = false) {
    if (pendingCompletionRef.current) return;

    pendingHeldPaymentStateRef.current = null;
    quoteRequestSequenceRef.current += 1;
    setQuote(null);
    if (!preserveInvoiceReservation) {
      reservationRequestSequenceRef.current += 1;
      setInvoiceNumber(null);
      setInvoiceReservationError(null);
      saleIdempotencyKeyRef.current = null;
      clearReservationKey(reservationStorageKey);
      setReservationCycle((value) => value + 1);
    }
    payments.resetPayments();
    setCompletedInvoice(null);
    setIsQuoting(false);
    setIsCompletionUncertain(false);
    options.setIsPaymentReviewOpen(false);
    options.setIsPaymentOpen(false);
  }

  function restoreHeldPayments(context: HeldCheckoutContext) {
    if (pendingCompletionRef.current) return;
    pendingHeldPaymentStateRef.current = {
      payments: context.payments,
      isSplitPaymentOpen: context.isSplitPaymentOpen,
    };
  }

  function restoreHeldReservation(context: HeldCheckoutContext) {
    if (pendingCompletionRef.current) return;
    reservationRequestSequenceRef.current += 1;
    const key = restorableInvoiceReservationKey(
      context.invoiceReservationKey,
      context.reservationOwnerUserId,
      options.userId,
      context.reservationPosNo,
      options.posNo,
    );
    saleIdempotencyKeyRef.current = key;
    if (key) saveReservationKey(reservationStorageKey, key);
    else clearReservationKey(reservationStorageKey);
    setInvoiceNumber(null);
    setInvoiceReservationError(null);
    setReservationCycle((value) => value + 1);
  }

  return {
    ...payments,
    addPayment: () => {
      if (isCompletionLocked) return null;
      return payments.addPayment(options.workspace?.paymentMethods ?? [], paymentDifference, digits);
    },
    allPaymentsValid,
    billTotal,
    calculateQuote,
    completeSale,
    completedInvoice,
    digits,
    isCompleting,
    isCompletionLocked,
    isCompletionUncertain,
    isQuoting,
    invoiceNumber,
    invoiceReservationError,
    paymentDifference,
    paymentError,
    paymentMethod,
    paymentTotal,
    quote,
    requestPaymentReview,
    retryInvoiceReservation: () => setReservationCycle((value) => value + 1),
    resetPaymentFlow,
    selectSinglePayment: (methodId: number) => {
      if (isCompletionLocked) return;
      payments.selectSinglePayment(
        options.workspace?.paymentMethods ?? [],
        methodId,
        billTotal,
        digits,
      );
    },
    restoreHeldPayments,
    restoreHeldReservation,
    getInvoiceReservationKey: () => saleIdempotencyKeyRef.current,
    updatePayment: (key: string, patch: Partial<PaymentDraft>) => {
      if (isCompletionLocked) return;
      payments.updatePayment(options.workspace?.paymentMethods ?? [], key, patch);
    },
    updatePaymentAmount: (key: string, amountText: string) => {
      if (isCompletionLocked) return;
      payments.updatePaymentAmount(options.workspace?.paymentMethods ?? [], key, amountText);
    },
    useRemaining: (key: string, total: number, currencyDigits: number) => {
      if (isCompletionLocked) return;
      payments.useRemaining(options.workspace?.paymentMethods ?? [], key, total, currencyDigits);
    },
    removePayment: (key: string) => {
      if (isCompletionLocked) return;
      payments.removePayment(key);
    },
    setIsSplitPaymentOpen: (open: boolean) => {
      if (isCompletionLocked) return;
      payments.setIsSplitPaymentOpen(open);
    },
    toggleSplitPayment: () => {
      if (isCompletionLocked) return;
      if (payments.isSplitPaymentOpen) {
        payments.closeSplitPayment(options.workspace?.paymentMethods ?? [], billTotal, digits);
      } else {
        payments.setIsSplitPaymentOpen(true);
      }
    },
  };
}

function readReservationKey(storageKey: string): string | null {
  try {
    const key = window.sessionStorage.getItem(storageKey);
    return key && key.length <= 100 ? key : null;
  } catch {
    return null;
  }
}

function saveReservationKey(storageKey: string, key: string) {
  try {
    window.sessionStorage.setItem(storageKey, key);
  } catch {
    // The current sale still works; refreshing may require a new reservation.
  }
}

function clearReservationKey(storageKey: string) {
  try {
    window.sessionStorage.removeItem(storageKey);
  } catch {
    // Storage can be disabled by the browser.
  }
}
