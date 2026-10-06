export interface HeldCheckoutContext {
  invoiceReservationKey?: string | null;
  reservationOwnerUserId?: number | null;
  reservationPosNo?: number | null;
  customer: {
    id: number;
    code: string;
    fullName: string;
    mobile: string;
  } | null;
  appointmentId: number | null;
  lineEmployeeIds: Record<string, number>;
  lineDiscounts: Record<
    string,
    {
      calculationMethod: 'AMOUNT' | 'PERCENTAGE';
      valueText: string;
      reason: string;
    }
  >;
  lineOverrides: Record<
    string,
    {
      priceText: string;
      reason: string;
    }
  >;
  payments: Array<{
    key: string;
    salonPaymentMethodId: number;
    amountText: string;
    cashTenderedText: string;
    externalReference: string;
  }>;
  isSplitPaymentOpen: boolean;
}
