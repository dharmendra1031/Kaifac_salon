import { useEffect, useRef, useState } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosWorkspace } from '../../core/types';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { formatMoney } from '../../shared/utils/formatters';
import { roundCurrency } from '../../shared/utils/numbers';
import { applyPaymentKey, isPaymentAmountText, type PaymentKey } from './paymentKeypad';
import { PaymentKeypadButtons } from './PaymentKeypadButtons';
import { PaymentMethodPicker } from './PaymentMethodPicker';
import { PaymentSummary } from './PaymentSummary';
import { AddedPayments } from './AddedPayments';

export interface PaymentDialogProps {
  allPaymentsValid: boolean;
  billTotal: number;
  canCreateSale: boolean;
  copy: PaymentCopy;
  currency: string;
  digits: number;
  error: string | null;
  isCompleting: boolean;
  isLocked: boolean;
  isCompletionUncertain: boolean;
  billReference: string | null;
  onAddPayment: (payment: Omit<PaymentDraft, 'key'>) => void;
  onClose: () => void;
  onConfirm: () => void;
  onOpenRegister: () => void;
  onRemovePayment: (key: string) => void;
  paymentDifference: number;
  paymentError: (payment: PaymentDraft) => string | null;
  paymentTotal: number;
  payments: PaymentDraft[];
  preferredMethodId: number | null;
  workspace: PosWorkspace;
}

export function PaymentDialog(props: PaymentDialogProps) {
  const { t } = usePosLocale();
  const {
    allPaymentsValid,
    billTotal,
    canCreateSale,
    copy,
    currency,
    digits,
    error,
    isCompleting,
    isLocked,
    isCompletionUncertain,
    billReference,
    onAddPayment,
    onClose,
    onConfirm,
    onOpenRegister,
    onRemovePayment,
    paymentDifference,
    paymentError,
    paymentTotal,
    payments,
    preferredMethodId,
    workspace,
  } = props;
  const methods = workspace.paymentMethods;
  const [methodId, setMethodId] = useState<number | undefined>(
    [methods.find((item) => item.salonPaymentMethodId === preferredMethodId), ...methods].find(
      (item) =>
        item &&
        !payments.some((payment) => payment.salonPaymentMethodId === item.salonPaymentMethodId),
    )?.salonPaymentMethodId,
  );
  const [amountText, setAmountText] = useState(Math.max(paymentDifference, 0).toFixed(digits));
  const [cashTenderedText, setCashTenderedText] = useState(
    Math.max(paymentDifference, 0).toFixed(digits),
  );
  const [externalReference, setExternalReference] = useState('');
  const [entryError, setEntryError] = useState<string | null>(null);
  const [keypadField, setKeypadField] = useState<'amount' | 'cash'>('amount');
  const [replaceOnNextKey, setReplaceOnNextKey] = useState(true);
  const modalRef = useRef<HTMLElement>(null);
  const lockedRef = useRef(isLocked);
  const closeRef = useRef(onClose);
  lockedRef.current = isLocked;
  closeRef.current = onClose;

  const method = methods.find((item) => item.salonPaymentMethodId === methodId);
  const remaining = Math.max(roundCurrency(paymentDifference, digits), 0);

  function pressKey(key: PaymentKey) {
    if (isLocked) return;
    const current = keypadField === 'cash' ? cashTenderedText : amountText;
    const next = applyPaymentKey(current, key, digits, replaceOnNextKey);
    if (keypadField === 'cash') setCashTenderedText(next);
    else {
      setAmountText(next);
      if (method?.isCash && cashTenderedText === amountText) setCashTenderedText(next);
    }
    setReplaceOnNextKey(false);
    setEntryError(null);
  }

  function addPayment() {
    if (!method || isLocked) return;
    const amount = Number(amountText);
    if (!Number.isFinite(amount) || amount > remaining) {
      setEntryError(copy.paymentTotalMismatch);
      return;
    }
    const payment = {
      key: 'entry',
      salonPaymentMethodId: method.salonPaymentMethodId,
      amountText,
      cashTenderedText: method.isCash ? cashTenderedText : '',
      externalReference: method.isCash ? '' : externalReference.trim(),
    };
    const validationError = paymentError(payment);
    if (validationError) {
      setEntryError(validationError);
      return;
    }
    onAddPayment(payment);
    const nextAmount = roundCurrency(remaining - amount, digits).toFixed(digits);
    setAmountText(nextAmount);
    setCashTenderedText(nextAmount);
    setExternalReference('');
    setMethodId(undefined);
    setReplaceOnNextKey(true);
    setEntryError(null);
  }

  useEffect(() => {
    const previousActive =
      document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const frame = window.requestAnimationFrame(() => modalRef.current?.focus());
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !lockedRef.current) {
        event.preventDefault();
        closeRef.current();
      }
      if (event.key !== 'Tab') return;
      const items = Array.from(
        modalRef.current?.querySelectorAll<HTMLElement>(
          'button:not(:disabled), input:not(:disabled)',
        ) ?? [],
      ).filter((item) => item.getClientRects().length > 0);
      if (!items.length) return;
      if (event.shiftKey && document.activeElement === items[0]) {
        event.preventDefault();
        items[items.length - 1].focus();
      } else if (!event.shiftKey && document.activeElement === items[items.length - 1]) {
        event.preventDefault();
        items[0].focus();
      }
    }
    document.addEventListener('keydown', handleKeyDown);
    return () => {
      window.cancelAnimationFrame(frame);
      document.removeEventListener('keydown', handleKeyDown);
      document.body.style.overflow = previousOverflow;
      previousActive?.focus();
    };
  }, []);

  return (
    <div
      aria-label={copy.collectPayment}
      aria-modal="true"
      className="modern-payment-overlay"
      role="dialog"
    >
      <button
        aria-label={copy.close}
        className="modern-payment-backdrop"
        disabled={isLocked}
        onClick={onClose}
        type="button"
      />
      <section
        aria-busy={isCompleting}
        className="modern-payment-modal modern-payment-modal--split"
        ref={modalRef}
        tabIndex={-1}
      >
        <header>
          <div>
            <small>{billReference ? `Bill Ref ${billReference}` : copy.newSale}</small>
            <h2>{formatMoney(billTotal, currency, digits)}</h2>
          </div>
          <button aria-label={copy.close} disabled={isLocked} onClick={onClose} type="button">
            ×
          </button>
        </header>
        <div className="payment-entry-layout">
          {(error || entryError) && (
            <div className="alert" role="alert">
              {entryError ?? error}
              {error?.toLowerCase().includes('cash register') && (
                <button onClick={onOpenRegister} type="button">
                  Open cash register
                </button>
              )}
            </div>
          )}
          <div className="payment-entry-card">
            <h3>1 · {copy.addPayment}</h3>
            <strong>{copy.paymentMethod}</strong>
            <PaymentMethodPicker
              disabled={isLocked}
              methods={methods}
              paymentsUsed={payments.map((payment) => payment.salonPaymentMethodId)}
              selectedId={methodId}
              onSelect={(id) => {
                setMethodId(id);
                setEntryError(null);
                setKeypadField('amount');
                setReplaceOnNextKey(true);
              }}
            />
            {!method && remaining > 0 && (
              <p className="payment-entry-hint">
                Select a method for the remaining {formatMoney(remaining, currency, digits)}.
              </p>
            )}
            <label>
              <span>
                {copy.paymentAmount} ({currency})
              </span>
              <input
                inputMode="none"
                disabled={isLocked || !method}
                readOnly
                onFocus={(event) => {
                  event.currentTarget.select();
                  setKeypadField('amount');
                  setReplaceOnNextKey(true);
                }}
                value={amountText}
              />
            </label>
            {method && remaining > 0 && (
              <div className="payment-quick-amounts" aria-label="Quick amounts">
                {[0.5, 1, 5, 10]
                  .filter((amount) => amount <= remaining)
                  .map((amount) => (
                    <button
                      key={amount}
                      onClick={() => {
                        const value = amount.toFixed(digits);
                        if (method.isCash && cashTenderedText === amountText)
                          setCashTenderedText(value);
                        setAmountText(value);
                        setKeypadField('amount');
                        setEntryError(null);
                        setReplaceOnNextKey(true);
                      }}
                      type="button"
                    >
                      {amount.toFixed(digits)}
                    </button>
                  ))}
              </div>
            )}
            {method?.isCash ? (
              <label>
                <span>{t('cashTendered')}</span>
                <input
                  aria-label={t('cashTendered')}
                  inputMode="decimal"
                  disabled={isLocked}
                  onChange={(event) => {
                    if (isPaymentAmountText(event.target.value, digits))
                      setCashTenderedText(event.target.value);
                  }}
                  onFocus={(event) => {
                    event.currentTarget.select();
                    setKeypadField('cash');
                    setReplaceOnNextKey(true);
                  }}
                  value={cashTenderedText}
                />
                <small className="payment-cash-change" role="status">
                  {t('cashChange')}:{' '}
                  {formatMoney(
                    Math.max(
                      roundCurrency(Number(cashTenderedText) - Number(amountText), digits),
                      0,
                    ),
                    currency,
                    digits,
                  )}
                </small>
              </label>
            ) : method ? (
              <label>
                <span>
                  {t('externalReference')} ({t('optional')})
                </span>
                <input
                  disabled={isLocked}
                  onChange={(event) => setExternalReference(event.target.value)}
                  value={externalReference}
                />
              </label>
            ) : null}
            <PaymentKeypadButtons digits={digits} disabled={isLocked || !method} onKey={pressKey} />
            <button
              className="modern-add-payment"
              disabled={isLocked || !method || remaining <= 0 || !Number(amountText)}
              onClick={addPayment}
              type="button"
            >
              + {copy.addPayment}
            </button>
          </div>
          <div className="payment-added-card">
            <h3>2 · Payments Added</h3>
            <AddedPayments
              copy={copy}
              currency={currency}
              digits={digits}
              disabled={isLocked}
              methods={methods}
              onRemove={(payment) => {
                onRemovePayment(payment.key);
                setMethodId(payment.salonPaymentMethodId);
                setAmountText(payment.amountText);
                setCashTenderedText(payment.cashTenderedText || payment.amountText);
                setExternalReference(payment.externalReference);
              }}
              payments={payments}
            />
            <PaymentSummary
              billTotal={billTotal}
              copy={copy}
              currency={currency}
              digits={digits}
              paymentDifference={paymentDifference}
              paymentTotal={paymentTotal}
            />
            {allPaymentsValid && (
              <div className="split-payment-complete" role="status">
                ✓ {copy.paymentComplete}
              </div>
            )}
          </div>
        </div>
        <footer className="modern-payment-actions">
          <button disabled={isLocked} onClick={onClose} type="button">
            {copy.cancel}
          </button>
          {isCompletionUncertain && (
            <button
              className="modern-confirm-payment"
              disabled={isCompleting}
              onClick={onConfirm}
              type="button"
            >
              {isCompleting ? t('completingSale') : t('retry')}
            </button>
          )}
          {!isCompletionUncertain && (
            <button
              className="modern-confirm-payment"
              disabled={isLocked || !allPaymentsValid || !canCreateSale}
              onClick={onConfirm}
              type="button"
            >
              {isCompleting ? 'Completing…' : copy.confirmPayment}
            </button>
          )}
        </footer>
      </section>
    </div>
  );
}
