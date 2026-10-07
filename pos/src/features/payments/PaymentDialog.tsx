import { useEffect, useRef, useState } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosPaymentMethod, PosWorkspace } from '../../core/types';
import { SplitIcon } from '../../shared/components/PosIcons';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { formatMoney } from '../../shared/utils/formatters';
import { SplitPaymentList, type NumericPaymentField } from './SplitPaymentList';
import { applyPaymentKey, type PaymentKey } from './paymentKeypad';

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
  invoiceNumber: string | null;
  isPaymentReviewOpen: boolean;
  isSplitPaymentOpen: boolean;
  onAddPayment: () => string | null;
  onAmountChange: (key: string, amount: string) => void;
  onClose: () => void;
  onConfirm: () => void;
  onMethodChange: (key: string, methodId: number) => void;
  onOpenRegister: () => void;
  onPaymentChange: (key: string, patch: Partial<PaymentDraft>) => void;
  onRemovePayment: (key: string) => void;
  onRequestReview: () => void;
  onReviewBack: () => void;
  onSplitToggle: () => void;
  onUseRemaining: (key: string) => void;
  paymentDifference: number;
  paymentError: (payment: PaymentDraft) => string | null;
  paymentMethod: (id: number) => PosPaymentMethod | null;
  paymentTotal: number;
  payments: PaymentDraft[];
  validationAttempted: boolean;
  workspace: PosWorkspace;
}

export function PaymentDialog({
  allPaymentsValid,
  billTotal,
  canCreateSale,
  copy,
  currency,
  digits,
  error,
  isCompleting,
  isLocked,
  invoiceNumber,
  isPaymentReviewOpen,
  isSplitPaymentOpen,
  onAddPayment,
  onAmountChange,
  onClose,
  onConfirm,
  onMethodChange,
  onOpenRegister,
  onPaymentChange,
  onRemovePayment,
  onRequestReview,
  onReviewBack,
  onSplitToggle,
  onUseRemaining,
  paymentDifference,
  paymentError,
  paymentMethod,
  paymentTotal,
  payments,
  validationAttempted,
  workspace,
}: PaymentDialogProps) {
  const { t } = usePosLocale();
  const methods = workspace.paymentMethods;
  const modalRef = useRef<HTMLElement>(null);
  const lockedRef = useRef(isLocked);
  const closeRef = useRef(onClose);
  const [keypadTarget, setKeypadTarget] = useState<{
    key: string;
    field: NumericPaymentField;
  } | null>(null);
  const [replaceOnNextKey, setReplaceOnNextKey] = useState(true);
  const [isReferenceFocused, setIsReferenceFocused] = useState(false);
  lockedRef.current = isLocked;
  closeRef.current = onClose;
  const needsCashRegister = error?.toLowerCase().includes('cash register') ?? false;
  const selectedPayment = payments[0];
  const targetPayment = payments.find((payment) => payment.key === keypadTarget?.key);
  const targetMethod = targetPayment && paymentMethod(targetPayment.salonPaymentMethodId);
  const activeTarget =
    targetPayment && (keypadTarget?.field !== 'cashTendered' || targetMethod?.isCash)
      ? keypadTarget
      : selectedPayment
        ? {
            key: selectedPayment.key,
            field:
              !isSplitPaymentOpen && paymentMethod(selectedPayment.salonPaymentMethodId)?.isCash
                ? ('cashTendered' as const)
                : ('amount' as const),
          }
        : null;

  function pressKey(key: PaymentKey) {
    if (!activeTarget || isLocked || isPaymentReviewOpen) return;
    const payment = payments.find((item) => item.key === activeTarget.key);
    if (!payment) return;
    const current =
      activeTarget.field === 'cashTendered' ? payment.cashTenderedText : payment.amountText;
    const next = applyPaymentKey(current, key, digits, replaceOnNextKey);
    if (activeTarget.field === 'cashTendered') {
      onPaymentChange(payment.key, { cashTenderedText: next });
    } else {
      onAmountChange(payment.key, next);
    }
    setReplaceOnNextKey(false);
  }

  useEffect(() => {
    const previousActive =
      document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    const frame = window.requestAnimationFrame(() => {
      const first = focusableElements(modalRef.current)[0];
      (first ?? modalRef.current)?.focus();
    });

    function handleKeyDown(event: KeyboardEvent) {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        event.stopPropagation();
        return;
      }
      if (event.key === '/') {
        // Checkout ka global '/' shortcut modal ke peeche search ko focus na kare.
        event.stopPropagation();
      }
      if (event.key === 'Escape') {
        if (lockedRef.current) {
          event.preventDefault();
          return;
        }
        event.preventDefault();
        closeRef.current();
        return;
      }
      if (event.key !== 'Tab') return;

      const focusable = focusableElements(modalRef.current);
      if (focusable.length === 0) {
        event.preventDefault();
        modalRef.current?.focus();
        return;
      }
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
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
        className={`modern-payment-modal ${isSplitPaymentOpen ? 'modern-payment-modal--split' : ''}`}
        ref={modalRef}
        tabIndex={-1}
      >
        <header>
          <div>
            <small>{invoiceNumber ? `${t('invoice')} ${invoiceNumber}` : copy.newSale}</small>
            <h2>{formatMoney(billTotal, currency, digits)}</h2>
          </div>
          <button aria-label={copy.close} disabled={isLocked} onClick={onClose} type="button">
            ×
          </button>
        </header>

        <div
          className={`modern-payment-body ${isSplitPaymentOpen ? 'modern-payment-body--split' : ''}`}
        >
          {error && (
            <div className="alert" role="alert">
              <span>{error}</span>
              {needsCashRegister && (
                <button disabled={isLocked} onClick={onOpenRegister} type="button">
                  Open cash register
                </button>
              )}
            </div>
          )}

          {methods.length === 0 && <small className="field-error">{copy.noPaymentMethods}</small>}
          {!isSplitPaymentOpen && selectedPayment && (
            <label className="payment-selected-method">
              <span>{copy.paymentMethod}</span>
              <select
                disabled={isLocked || isPaymentReviewOpen}
                onChange={(event) => {
                  onMethodChange(selectedPayment.key, Number(event.target.value));
                  setKeypadTarget(null);
                  setReplaceOnNextKey(true);
                  setIsReferenceFocused(false);
                }}
                value={selectedPayment.salonPaymentMethodId}
              >
                {methods.map((method) => (
                  <option key={method.salonPaymentMethodId} value={method.salonPaymentMethodId}>
                    {method.name}
                  </option>
                ))}
              </select>
            </label>
          )}

          <button
            className="modern-split-toggle"
            disabled={isLocked || isPaymentReviewOpen}
            onClick={() => {
              onSplitToggle();
              setKeypadTarget(null);
              setReplaceOnNextKey(true);
              setIsReferenceFocused(false);
            }}
            type="button"
          >
            <SplitIcon />
            <span>{isSplitPaymentOpen ? copy.simplePayment : copy.splitPayment}</span>
          </button>

          <SplitPaymentList
            activePaymentKey={activeTarget?.key ?? null}
            copy={copy}
            currency={currency}
            digits={digits}
            disabled={isLocked || isPaymentReviewOpen}
            isSplitPaymentOpen={isSplitPaymentOpen}
            methods={methods}
            onAmountChange={onAmountChange}
            onNumericFocus={(key, field) => {
              setKeypadTarget({ key, field });
              setReplaceOnNextKey(true);
              setIsReferenceFocused(false);
            }}
            onReferenceFocus={() => setIsReferenceFocused(true)}
            onMethodChange={onMethodChange}
            onPaymentChange={onPaymentChange}
            onRemove={onRemovePayment}
            onUseRemaining={onUseRemaining}
            paymentError={paymentError}
            paymentMethod={paymentMethod}
            payments={payments}
            validationAttempted={validationAttempted}
          />

          {activeTarget && !isPaymentReviewOpen && !isReferenceFocused && (
            <div className="split-payment-entry">
              {isSplitPaymentOpen && (
                <>
                  <strong>{copy.paymentMethod}</strong>
                  <div className="split-payment-methods">
                    {methods.map((method) => (
                      <button
                        aria-pressed={
                          targetPayment?.salonPaymentMethodId === method.salonPaymentMethodId
                        }
                        disabled={
                          isLocked ||
                          payments.some(
                            (payment) =>
                              payment.key !== activeTarget.key &&
                              payment.salonPaymentMethodId === method.salonPaymentMethodId,
                          )
                        }
                        key={method.salonPaymentMethodId}
                        onClick={() =>
                          onMethodChange(activeTarget.key, method.salonPaymentMethodId)
                        }
                        type="button"
                      >
                        {method.name}
                      </button>
                    ))}
                  </div>
                  <strong className="split-payment-entry__amount">
                    {activeTarget.field === 'cashTendered' ? t('cashTendered') : copy.paymentAmount}
                    {' · '}
                    {formatMoney(
                      Number(
                        activeTarget.field === 'cashTendered'
                          ? targetPayment?.cashTenderedText || 0
                          : targetPayment?.amountText || 0,
                      ),
                      currency,
                      digits,
                    )}
                  </strong>
                </>
              )}
              <div className="payment-keypad" aria-label="Payment keypad">
                {(
                  [
                    '1',
                    '2',
                    '3',
                    'backspace',
                    '4',
                    '5',
                    '6',
                    'clear',
                    '7',
                    '8',
                    '9',
                    '.',
                    '0',
                  ] as const
                ).map((key) => (
                  <button
                    aria-label={
                      key === 'clear'
                        ? copy.clear
                        : key === 'backspace'
                          ? 'Backspace'
                          : key === '.'
                            ? 'Decimal point'
                            : key
                    }
                    className={key === '0' ? 'payment-keypad__zero' : undefined}
                    disabled={isLocked || (key === '.' && digits === 0)}
                    key={key}
                    onClick={() => pressKey(key)}
                    type="button"
                  >
                    {key === 'clear' ? 'C' : key === 'backspace' ? '⌫' : key}
                  </button>
                ))}
              </div>
            </div>
          )}

          {isSplitPaymentOpen && (
            <button
              className="modern-add-payment"
              disabled={
                isLocked ||
                isPaymentReviewOpen ||
                payments.length >= 10 ||
                payments.length >= methods.length
              }
              onClick={() => {
                const key = onAddPayment();
                if (key) setKeypadTarget({ key, field: 'amount' });
                setReplaceOnNextKey(true);
                setIsReferenceFocused(false);
              }}
              type="button"
            >
              + {copy.addPayment}
            </button>
          )}

          <div className="modern-payment-balance-wrap">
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
            {isSplitPaymentOpen && allPaymentsValid && (
              <div className="split-payment-complete" role="status">
                ✓ {copy.paymentComplete}
              </div>
            )}
          </div>
        </div>

        <footer className="modern-payment-actions">
          {isPaymentReviewOpen ? (
            <div className="modern-payment-confirm">
              <p>{t('paymentReview')}</p>
              <div>
                <button disabled={isLocked} onClick={onReviewBack} type="button">
                  {copy.cancel}
                </button>
                <button disabled={isCompleting || !canCreateSale} onClick={onConfirm} type="button">
                  {isCompleting ? t('completingSale') : copy.confirmPayment}
                </button>
              </div>
            </div>
          ) : (
            <button
              className="modern-confirm-payment"
              disabled={isLocked || (billTotal > 0 && payments.length === 0)}
              onClick={onRequestReview}
              type="button"
            >
              <span>{copy.confirmPayment}</span>
              <strong>{formatMoney(billTotal, currency, digits)}</strong>
            </button>
          )}
        </footer>
      </section>
    </div>
  );
}

function focusableElements(container: HTMLElement | null): HTMLElement[] {
  if (!container) return [];
  const selector = [
    'button:not(:disabled)',
    'input:not(:disabled)',
    'select:not(:disabled)',
    'textarea:not(:disabled)',
    'a[href]',
    '[tabindex]:not([tabindex="-1"])',
  ].join(',');
  return Array.from(container.querySelectorAll<HTMLElement>(selector)).filter(
    (element) => element.getClientRects().length > 0,
  );
}
