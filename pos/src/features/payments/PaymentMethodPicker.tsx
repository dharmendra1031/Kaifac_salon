import type { PosPaymentMethod } from '../../core/types';

interface PaymentMethodPickerProps {
  disabled: boolean;
  methods: PosPaymentMethod[];
  paymentsUsed: number[];
  selectedId: number | undefined;
  onSelect: (id: number) => void;
}

export function PaymentMethodPicker({
  disabled,
  methods,
  paymentsUsed,
  selectedId,
  onSelect,
}: PaymentMethodPickerProps) {
  return (
    <div className="split-payment-methods">
      {methods.map((method) => (
        <button
          aria-pressed={selectedId === method.salonPaymentMethodId}
          disabled={disabled || paymentsUsed.includes(method.salonPaymentMethodId)}
          key={method.salonPaymentMethodId}
          onClick={() => onSelect(method.salonPaymentMethodId)}
          type="button"
        >
          {method.name}
        </button>
      ))}
    </div>
  );
}
