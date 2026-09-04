import { useEffect, useRef } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosPaymentMethod, PosWorkspace } from '../../core/types';
import { PaymentIcon, SplitIcon } from '../../shared/components/PosIcons';
import type { PaymentCopy, PaymentDraft } from './paymentTypes';
import { formatMoney } from '../../shared/utils/formatters';
import { SplitPaymentList } from './SplitPaymentList';

export interface PaymentDialogProps {
  billTotal: number;
  canCreateSale: boolean;
  copy: PaymentCopy;
  currency: string;
  digits: number;
  error: string | null;
  isCompleting: boolean;
  isLocked: boolean;
  isPaymentReviewOpen: boolean;
  isSplitPaymentOpen: boolean;
  onAddPayment: () => void;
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
  billTotal,
  canCreateSale,
  copy,
  currency,
  digits,
  error,
  isCompleting,
  isLocked,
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
  lockedRef.current = isLocked;
  closeRef.current = onClose;
  const needsCashRegister = error?.toLowerCase().includes('cash register') ?? false;

  useEffect(() => {
    const previousActive = document.activeElement instanceof HTMLElement ? document.activeElement : null;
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
        className="modern-payment-modal"
        ref={modalRef}
        tabIndex={-1}
      >
        <header>
          <div>
            <small>{copy.collectPayment}</small>
            <h2>{formatMoney(billTotal, currency, digits)}</h2>
          </div>
          <button aria-label={copy.close} disabled={isLocked} onClick={onClose} type="button">
            ×
          </button>
        </header>

        <div className="modern-payment-body">
          {error && (
            <div className="alert" role="alert">
              <span>{error}</span>
              {needsCashRegister && (
                <button disabled={isLocked} onClick={onOpenRegister} type="button">
                  {t('Open cash register')}
                </button>
              )}
            </div>
          )}

          {methods.length === 0 ? (
            <small className="field-error">{copy.noPaymentMethods}</small>
          ) : (
            !isSplitPaymentOpen && (
              <div className="modern-payment-methods">
                {methods.map((method) => (
                  <button
                    aria-pressed={payments[0]?.salonPaymentMethodId === method.salonPaymentMethodId}
                    disabled={isLocked}
                    key={method.salonPaymentMethodId}
                    onClick={() =>
                      payments[0] && onMethodChange(payments[0].key, method.salonPaymentMethodId)
                    }
                    type="button"
                  >
                    <PaymentIcon />
                    <span>{method.name}</span>
                  </button>
                ))}
              </div>
            )
          )}

          <button
            className="modern-split-toggle"
            disabled={isLocked}
            onClick={onSplitToggle}
            type="button"
          >
            <SplitIcon />
            <span>{isSplitPaymentOpen ? copy.simplePayment : copy.splitPayment}</span>
          </button>

          <SplitPaymentList
            copy={copy}
            currency={currency}
            digits={digits}
            disabled={isLocked}
            isSplitPaymentOpen={isSplitPaymentOpen}
            methods={methods}
            onAmountChange={onAmountChange}
            onMethodChange={onMethodChange}
            onPaymentChange={onPaymentChange}
            onRemove={onRemovePayment}
            onUseRemaining={onUseRemaining}
            paymentError={paymentError}
            paymentMethod={paymentMethod}
            payments={payments}
            validationAttempted={validationAttempted}
          />

          {isSplitPaymentOpen && (
            <button
              className="modern-add-payment"
              disabled={isLocked || payments.length >= 10}
              onClick={onAddPayment}
              type="button"
            >
              + {copy.splitPayment}
            </button>
          )}

          <dl className="modern-payment-balance">
            <div>
              <dt>{copy.paymentTotal}</dt>
              <dd>{formatMoney(paymentTotal, currency, digits)}</dd>
            </div>
            <div>
              <dt>{paymentDifference >= 0 ? copy.remaining : copy.overpaid}</dt>
              <dd>{formatMoney(Math.abs(paymentDifference), currency, digits)}</dd>
            </div>
          </dl>
        </div>

        <footer className="modern-payment-actions">
          {isPaymentReviewOpen ? (
            <div className="modern-payment-confirm">
              <p>{t('paymentReview')}</p>
              <div>
                <button disabled={isLocked} onClick={onReviewBack} type="button">
                  {copy.cancel}
                </button>
                <button
                  disabled={isCompleting || !canCreateSale}
                  onClick={onConfirm}
                  type="button"
                >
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
