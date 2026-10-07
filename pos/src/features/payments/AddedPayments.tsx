import type { PosPaymentMethod } from '../../core/types';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { formatMoney } from '../../shared/utils/formatters';

interface AddedPaymentsProps {
  copy: PaymentCopy;
  currency: string;
  digits: number;
  disabled: boolean;
  methods: PosPaymentMethod[];
  onRemove: (payment: PaymentDraft) => void;
  payments: PaymentDraft[];
}

export function AddedPayments({
  copy,
  currency,
  digits,
  disabled,
  methods,
  onRemove,
  payments,
}: AddedPaymentsProps) {
  if (payments.length === 0) return <p>{copy.addPayment}</p>;
  return (
    <div className="payment-added-list">
      {payments.map((payment, index) => (
        <div className="payment-added-row" key={payment.key}>
          <span>
            {index + 1} ·{' '}
            {
              methods.find((method) => method.salonPaymentMethodId === payment.salonPaymentMethodId)
                ?.name
            }
          </span>
          <strong>{formatMoney(Number(payment.amountText), currency, digits)}</strong>
          <button
            aria-label={`Remove payment ${index + 1}`}
            disabled={disabled}
            onClick={() => onRemove(payment)}
            type="button"
          >
            ×
          </button>
        </div>
      ))}
    </div>
  );
}
