import type { PaymentKey } from './paymentKeypad';

const keys: PaymentKey[] = ['1', '2', '3', '4', '5', '6', '7', '8', '9', '.', '0', 'backspace'];

interface PaymentKeypadButtonsProps {
  digits: number;
  disabled: boolean;
  onKey: (key: PaymentKey) => void;
}

export function PaymentKeypadButtons({ digits, disabled, onKey }: PaymentKeypadButtonsProps) {
  return (
    <div className="payment-keypad" aria-label="Payment keypad">
      {keys.map((key) => (
        <button
          aria-label={key === 'backspace' ? 'Backspace' : key}
          disabled={disabled || (key === '.' && digits === 0)}
          key={key}
          onClick={() => onKey(key)}
          type="button"
        >
          {key === 'backspace' ? '⌫' : key}
        </button>
      ))}
    </div>
  );
}
