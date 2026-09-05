import { useEffect, useState } from 'react';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';
import {
  readActiveCheckoutContext,
  writeActiveCheckoutContext,
} from '../sale/activeCheckoutContext';
import { usePosSale } from '../sale/PosSaleProvider';

interface CheckoutSessionAdapter {
  capture: () => HeldCheckoutContext;
  reset: () => void;
  restore: (context: HeldCheckoutContext) => void;
}

interface UseCheckoutHeldSessionOptions {
  appointmentId: number | null;
  applyCustomerIdentity: (
    customerId: number | null,
    code: string,
    name: string,
    mobile: string | null,
  ) => void;
  isSplitPaymentOpen: boolean;
  lineDiscounts: HeldCheckoutContext['lineDiscounts'];
  lineEmployeeIds: HeldCheckoutContext['lineEmployeeIds'];
  lineOverrides: HeldCheckoutContext['lineOverrides'];
  payments: HeldCheckoutContext['payments'];
  registerAdapter: (adapter: CheckoutSessionAdapter | null) => void;
  resetCheckoutContext: () => void;
  resetCustomer: () => void;
  restorePayments: (context: HeldCheckoutContext) => void;
  selectedCustomer: HeldCheckoutContext['customer'];
  setAppointmentId: (value: number | null) => void;
  setError: (value: string | null) => void;
  setLineDiscounts: (value: HeldCheckoutContext['lineDiscounts']) => void;
  setLineEmployeeIds: (value: HeldCheckoutContext['lineEmployeeIds']) => void;
  setLineOverrides: (value: HeldCheckoutContext['lineOverrides']) => void;
}

/** Registers and persists the extra checkout context used by held bills and refresh recovery. */
export function useCheckoutHeldSession({
  appointmentId,
  applyCustomerIdentity,
  isSplitPaymentOpen,
  lineDiscounts,
  lineEmployeeIds,
  lineOverrides,
  payments,
  registerAdapter,
  resetCheckoutContext,
  resetCustomer,
  restorePayments,
  selectedCustomer,
  setAppointmentId,
  setError,
  setLineDiscounts,
  setLineEmployeeIds,
  setLineOverrides,
}: UseCheckoutHeldSessionOptions) {
  const sale = usePosSale();
  const branchId = sale.draft.branchId;
  const [recoveredBranchId, setRecoveredBranchId] = useState<number | null>(null);

  function currentContext(): HeldCheckoutContext {
    return {
      customer: selectedCustomer,
      appointmentId,
      lineEmployeeIds,
      lineDiscounts,
      lineOverrides,
      payments,
      isSplitPaymentOpen,
    };
  }

  function restoreContext(context: HeldCheckoutContext) {
    if (context.customer) {
      applyCustomerIdentity(
        context.customer.id,
        context.customer.code,
        context.customer.fullName,
        context.customer.mobile,
      );
    } else {
      resetCustomer();
    }
    setAppointmentId(context.appointmentId);
    setLineEmployeeIds(context.lineEmployeeIds);
    setLineDiscounts(context.lineDiscounts);
    setLineOverrides(context.lineOverrides);
    restorePayments(context);
    setError(null);
  }

  useEffect(() => {
    setRecoveredBranchId(null);
    const stored = readActiveCheckoutContext(branchId);

    // Parent checkout branch-reset effect isi commit me run hota hai. Recovery ko next task
    // me apply karo taki reset stored customer/staff/payment context ko dobara wipe na kare.
    const timer = window.setTimeout(() => {
      if (stored) restoreContext(stored);
      setRecoveredBranchId(branchId);
    }, 0);

    return () => window.clearTimeout(timer);
  }, [branchId]);

  useEffect(() => {
    if (recoveredBranchId !== branchId) return;
    writeActiveCheckoutContext(branchId, currentContext());
  }, [
    appointmentId,
    branchId,
    isSplitPaymentOpen,
    lineDiscounts,
    lineEmployeeIds,
    lineOverrides,
    payments,
    recoveredBranchId,
    selectedCustomer,
  ]);

  useEffect(() => {
    registerAdapter({
      capture: currentContext,
      reset: resetCheckoutContext,
      restore: restoreContext,
    });

    return () => registerAdapter(null);
  }, [
    appointmentId,
    isSplitPaymentOpen,
    lineDiscounts,
    lineEmployeeIds,
    lineOverrides,
    payments,
    selectedCustomer,
    resetCheckoutContext,
  ]);
}
