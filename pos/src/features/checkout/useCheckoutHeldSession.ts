import { useEffect } from 'react';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';

interface CheckoutSessionAdapter {
  capture: () => HeldCheckoutContext;
  reset: (preserveInvoiceReservation?: boolean) => void;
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
  getInvoiceReservationKey: () => string | null;
  reservationOwnerUserId: number;
  reservationPosNo: number;
  lineDiscounts: HeldCheckoutContext['lineDiscounts'];
  lineEmployeeIds: HeldCheckoutContext['lineEmployeeIds'];
  lineOverrides: HeldCheckoutContext['lineOverrides'];
  payments: HeldCheckoutContext['payments'];
  registerAdapter: (adapter: CheckoutSessionAdapter | null) => void;
  resetCheckoutContext: (preserveInvoiceReservation?: boolean) => void;
  resetCustomer: () => void;
  restorePayments: (context: HeldCheckoutContext) => void;
  restoreReservation: (context: HeldCheckoutContext) => void;
  selectedCustomer: HeldCheckoutContext['customer'];
  setAppointmentId: (value: number | null) => void;
  setError: (value: string | null) => void;
  setLineDiscounts: (value: HeldCheckoutContext['lineDiscounts']) => void;
  setLineEmployeeIds: (value: HeldCheckoutContext['lineEmployeeIds']) => void;
  setLineOverrides: (value: HeldCheckoutContext['lineOverrides']) => void;
}

/** Registers the extra checkout context used when a bill is held/restored. */
export function useCheckoutHeldSession({
  appointmentId,
  applyCustomerIdentity,
  isSplitPaymentOpen,
  getInvoiceReservationKey,
  reservationOwnerUserId,
  reservationPosNo,
  lineDiscounts,
  lineEmployeeIds,
  lineOverrides,
  payments,
  registerAdapter,
  resetCheckoutContext,
  resetCustomer,
  restorePayments,
  restoreReservation,
  selectedCustomer,
  setAppointmentId,
  setError,
  setLineDiscounts,
  setLineEmployeeIds,
  setLineOverrides,
}: UseCheckoutHeldSessionOptions) {
  useEffect(() => {
    registerAdapter({
      capture: () => ({
        invoiceReservationKey: getInvoiceReservationKey(),
        reservationOwnerUserId,
        reservationPosNo,
        customer: selectedCustomer,
        appointmentId,
        lineEmployeeIds,
        lineDiscounts,
        lineOverrides,
        payments,
        isSplitPaymentOpen,
      }),
      reset: resetCheckoutContext,
      restore: (context) => {
        restoreReservation(context);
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
      },
    });

    return () => registerAdapter(null);
  }, [
    appointmentId,
    isSplitPaymentOpen,
    getInvoiceReservationKey,
    reservationOwnerUserId,
    reservationPosNo,
    lineDiscounts,
    lineEmployeeIds,
    lineOverrides,
    payments,
    selectedCustomer,
    resetCheckoutContext,
  ]);
}
