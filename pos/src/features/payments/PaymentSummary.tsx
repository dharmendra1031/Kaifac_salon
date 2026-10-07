import type { PaymentCopy } from './paymentTypes';
import { formatMoney } from '../../shared/utils/formatters';

interface PaymentSummaryProps {
  billTotal: number;
  copy: PaymentCopy;
  currency: string;
  digits: number;
  paymentDifference: number;
  paymentTotal: number;
}

export function PaymentSummary({
  billTotal,
  copy,
  currency,
  digits,
  paymentDifference,
  paymentTotal,
}: PaymentSummaryProps) {
  return (
    <dl className="modern-payment-balance">
      <div>
        <dt>{copy.total}</dt>
        <dd>{formatMoney(billTotal, currency, digits)}</dd>
      </div>
      <div>
        <dt>{copy.paymentTotal}</dt>
        <dd>{formatMoney(paymentTotal, currency, digits)}</dd>
      </div>
      <div>
        <dt>{paymentDifference >= 0 ? copy.remaining : copy.overpaid}</dt>
        <dd>{formatMoney(Math.abs(paymentDifference), currency, digits)}</dd>
      </div>
    </dl>
  );
}
