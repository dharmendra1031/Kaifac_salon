import { usePosLocale } from '../../core/locale';
import type { PosPaymentMethod } from '../../core/types';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { formatMoney } from '../../shared/utils/formatters';
import { safeNumber } from '../../shared/utils/numbers';
import { isPaymentAmountText } from './paymentKeypad';

export type NumericPaymentField = 'amount' | 'cashTendered';

export interface SplitPaymentListProps {
  activePaymentKey: string | null;
  copy: PaymentCopy;
  currency: string;
  digits: number;
  disabled: boolean;
  isSplitPaymentOpen: boolean;
  methods: PosPaymentMethod[];
  onAmountChange: (key: string, amount: string) => void;
  onNumericFocus: (key: string, field: NumericPaymentField) => void;
  onReferenceFocus: () => void;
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
  activePaymentKey,
  copy,
  currency,
  digits,
  disabled,
  isSplitPaymentOpen,
  methods,
  onAmountChange,
  onNumericFocus,
  onReferenceFocus,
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
            className={`split-payment-row ${rowError ? 'field-invalid' : ''} ${activePaymentKey === payment.key ? 'is-active' : ''}`}
            key={payment.key}
          >
            <div className="modern-payment-row-heading">
              <strong>{isSplitPaymentOpen ? `#${index + 1}` : method?.name}</strong>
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
            {isSplitPaymentOpen && (
              <label>
                <span>{copy.paymentMethod}</span>
                <select
                  disabled={disabled}
                  onChange={(event) => onMethodChange(payment.key, Number(event.target.value))}
                  value={payment.salonPaymentMethodId}
                >
                  {methods.map((item) => (
                    <option
                      disabled={payments.some(
                        (other) =>
                          other.key !== payment.key &&
                          other.salonPaymentMethodId === item.salonPaymentMethodId,
                      )}
                      key={item.salonPaymentMethodId}
                      value={item.salonPaymentMethodId}
                    >
                      {item.name}
                    </option>
                  ))}
                </select>
              </label>
            )}
            <label>
              <span>{copy.paymentAmount}</span>
              <div className="modern-payment-amount">
                <input
                  disabled={disabled}
                  inputMode="none"
                  onChange={(event) => {
                    if (isPaymentAmountText(event.target.value, digits))
                      onAmountChange(payment.key, event.target.value);
                  }}
                  onFocus={(event) => {
                    event.currentTarget.select();
                    onNumericFocus(payment.key, 'amount');
                  }}
                  type="text"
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
                  inputMode="none"
                  onChange={(event) => {
                    if (isPaymentAmountText(event.target.value, digits))
                      onPaymentChange(payment.key, { cashTenderedText: event.target.value });
                  }}
                  onFocus={(event) => {
                    event.currentTarget.select();
                    onNumericFocus(payment.key, 'cashTendered');
                  }}
                  type="text"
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
                  onFocus={(event) => {
                    event.currentTarget.select();
                    onReferenceFocus();
                  }}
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
