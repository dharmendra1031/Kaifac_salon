import { usePosLocale } from '../../core/locale';
import type { PosPaymentMethod } from '../../core/types';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { formatMoney } from '../../shared/utils/formatters';
import { safeNumber } from '../../shared/utils/numbers';

export interface SplitPaymentListProps {
  copy: PaymentCopy;
  currency: string;
  digits: number;
  disabled: boolean;
  isSplitPaymentOpen: boolean;
  methods: PosPaymentMethod[];
  onAmountChange: (key: string, amount: string) => void;
  onMethodChange: (key: string, methodId: number) => void;
  onPaymentChange: (key: string, patch: Partial<PaymentDraft>) => void;
  onRemove: (key: string) => void;
  onUseRemaining: (key: string) => void;
  paymentError: (payment: PaymentDraft) => string | null;
  paymentMethod: (id: number) => PosPaymentMethod | null;
  payments: PaymentDraft[];
  validationAttempted: boolean;
}

export function SplitPaymentList({
  copy,
  currency,
  digits,
  disabled,
  isSplitPaymentOpen,
  methods,
  onAmountChange,
  onMethodChange,
  onPaymentChange,
  onRemove,
  onUseRemaining,
  paymentError,
  paymentMethod,
  payments,
  validationAttempted,
}: SplitPaymentListProps) {
  const { t } = usePosLocale();

  return (
    <div
      className={`modern-payment-list split-payment-panel ${isSplitPaymentOpen ? 'is-split' : ''}`}
    >
      {payments.map((payment, index) => {
        if (!isSplitPaymentOpen && index > 0) return null;
        const method = paymentMethod(payment.salonPaymentMethodId);
        const rowError = validationAttempted ? paymentError(payment) : null;
        const amount = safeNumber(payment.amountText);
        const tender = safeNumber(payment.cashTenderedText);
        return (
          <article
            className={`split-payment-row ${rowError ? 'field-invalid' : ''}`}
            key={payment.key}
          >
            <div className="modern-payment-row-heading">
              <strong>#{index + 1}</strong>
              {isSplitPaymentOpen && (
                <button
                  disabled={disabled || payments.length <= 1}
                  onClick={() => onRemove(payment.key)}
                  type="button"
                >
                  ×
                </button>
              )}
            </div>
            <label>
              <span>{copy.paymentMethod}</span>
              <select
                disabled={disabled}
                onChange={(event) => onMethodChange(payment.key, Number(event.target.value))}
                value={payment.salonPaymentMethodId}
              >
                {methods.map((item) => (
                  <option key={item.salonPaymentMethodId} value={item.salonPaymentMethodId}>
                    {item.name}
                  </option>
                ))}
              </select>
            </label>
            <label>
              <span>{copy.paymentAmount}</span>
              <div className="modern-payment-amount">
                <input
                  disabled={disabled}
                  // readOnly={method?.isCash === true && !isSplitPaymentOpen}
                  readOnly={true}
                  min="0"
                  onChange={(event) => onAmountChange(payment.key, event.target.value)}
                  step={10 ** -digits}
                  type="number"
                  value={payment.amountText}
                />
                {isSplitPaymentOpen && (
                  <button
                    disabled={disabled}
                    onClick={() => onUseRemaining(payment.key)}
                    type="button"
                  >
                    {copy.useRemaining}
                  </button>
                )}
              </div>
            </label>
            {method?.isCash ? (
              <label>
                <span>{t('cashTendered')}</span>
                <input
                  disabled={disabled}
                  min={amount}
                  onChange={(event) =>
                    onPaymentChange(payment.key, { cashTenderedText: event.target.value })
                  }
                  step={10 ** -digits}
                  type="number"
                  value={payment.cashTenderedText}
                />
                <small>
                  {t('cashChange')}: {formatMoney(Math.max(tender - amount, 0), currency, digits)}
                </small>
              </label>
            ) : (
              <label>
                <span>{t('externalReference')}</span>
                <input
                  disabled={disabled}
                  onChange={(event) =>
                    onPaymentChange(payment.key, { externalReference: event.target.value })
                  }
                  value={payment.externalReference}
                />
              </label>
            )}
            {rowError && <small className="field-error">{rowError}</small>}
          </article>
        );
      })}
    </div>
  );
}
