import { useEffect, useRef, type ReactNode, type RefObject } from 'react';
import { usePosLocale } from '../../core/locale';
import type {
  PosEmployeeSummary,
  PosPaymentMethod,
  PosSaleDraft,
  PosSaleQuote,
} from '../../core/types';
import { ArrowIcon, CartIcon, PlusIcon } from '../../shared/components/PosIcons';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import { formatMoney, formatPosBusinessDate } from '../../shared/utils/formatters';
import { posItemKey } from '../../shared/utils/itemTypes';
import { CartLine } from './CartLine';
import type { LineDiscountDraft, LineOverrideDraft } from './cartTypes';

export interface CartPanelProps {
  activeLineKey: string | null;
  billOptionsLauncherRef: RefObject<HTMLButtonElement | null>;
  billTotal: number;
  canAdjust: boolean;
  canCreateSale: boolean;
  copy: CheckoutCopy;
  currency: string;
  customerPanel: ReactNode;
  digits: number;
  discountReasons: string[];
  draft: PosSaleDraft;
  employees: PosEmployeeSummary[];
  hasDraftData: boolean;
  isCartOptionsOpen: boolean;
  isLoadingEmployees: boolean;
  isQuoting: boolean;
  billReference: string | null;
  heldBillsCount: number;
  onHoldBill: () => void;
  lineDiscounts: Record<string, LineDiscountDraft>;
  lineEmployeeIds: Record<string, number>;
  lineOverrides: Record<string, LineOverrideDraft>;
  onClearLineOptions: (lineKey: string) => void;
  onLineDiscountChange: (lineKey: string, value: LineDiscountDraft) => void;
  onLineEmployeeChange: (lineKey: string, employeeId: number | null) => void;
  onLineOverrideChange: (lineKey: string, value: LineOverrideDraft) => void;
  onOpenBillOptions: () => void;
  onOpenLineOptions: (lineKey: string | null) => void;
  onPay: () => void;
  onPayWithMethod: (methodId: number) => void;
  paymentMethods: PosPaymentMethod[];
  onQuantityChange: (line: PosSaleDraft['lines'][number], next: number) => void;
  onRemoveLine: (line: PosSaleDraft['lines'][number]) => void;
  onReset: () => void;
  quote: PosSaleQuote | null;
  todayLocalDate: string;
}

export function CartPanel(props: CartPanelProps) {
  const { t } = usePosLocale();
  const {
    activeLineKey,
    billOptionsLauncherRef,
    billTotal,
    canAdjust,
    canCreateSale,
    copy,
    currency,
    customerPanel,
    digits,
    discountReasons,
    draft,
    employees,
    hasDraftData,
    isCartOptionsOpen,
    isLoadingEmployees,
    isQuoting,
    billReference,
    heldBillsCount,
    onHoldBill,
    lineDiscounts,
    lineEmployeeIds,
    lineOverrides,
    onClearLineOptions,
    onLineDiscountChange,
    onLineEmployeeChange,
    onLineOverrideChange,
    onOpenBillOptions,
    onOpenLineOptions,
    onPay,
    onPayWithMethod,
    paymentMethods,
    onQuantityChange,
    onRemoveLine,
    onReset,
    quote,
    todayLocalDate,
  } = props;

  // Payment method buttons already open the split-payment dialog.
  // Keep a direct Pay Now action only for zero-total bills or missing methods.
  const needsGeneralPaymentAction =
    quote?.totals.grandTotalAmount === 0 || paymentMethods.length === 0;
  const linesRef = useRef<HTMLDivElement>(null);
  const previousLineCount = useRef(draft.lines.length);

  useEffect(() => {
    if (draft.lines.length > previousLineCount.current) {
      linesRef.current?.lastElementChild?.scrollIntoView({ block: 'nearest' });
    }
    previousLineCount.current = draft.lines.length;
  }, [draft.lines.length]);

  return (
    <aside className="modern-pos-cart enterprise-pos-cart">
      <header className="modern-pos-cart__header">
        <div>
          <span className="enterprise-bill-status">{copy.newSale}</span>
          <h2>{copy.currentBill}</h2>
          <small>
            {billReference ?? copy.newSale} · {formatPosBusinessDate(todayLocalDate)} ·{' '}
            {draft.lines.length} {copy.items}
          </small>
        </div>
        <button
          aria-label={copy.clearBill}
          disabled={!hasDraftData}
          onClick={onReset}
          title={copy.clearBill}
          type="button"
        >
          {copy.clear}
        </button>
      </header>

      {customerPanel}

      <div className="modern-cart-lines enterprise-cart-lines" ref={linesRef}>
        {draft.lines.length === 0 ? (
          <div className="modern-pos-empty modern-cart-empty">
            <CartIcon />
            <strong>{t('emptyCart')}</strong>
            <span>{copy.barcode} · Ctrl B</span>
          </div>
        ) : (
          draft.lines.map((line, lineIndex) => {
            const lineKey = posItemKey(line);
            return (
              <CartLine
                canAdjust={canAdjust}
                copy={copy}
                currency={currency}
                digits={digits}
                discountReasons={discountReasons}
                employeeId={lineEmployeeIds[lineKey] ?? null}
                employees={employees}
                isLoadingEmployees={isLoadingEmployees}
                key={lineKey}
                line={line}
                lineDiscount={lineDiscounts[lineKey]}
                lineOverride={lineOverrides[lineKey]}
                onClearOptions={() => onClearLineOptions(lineKey)}
                onCloseOptions={() => onOpenLineOptions(null)}
                onDiscountChange={(value) => onLineDiscountChange(lineKey, value)}
                onEmployeeChange={(employeeId) => onLineEmployeeChange(lineKey, employeeId)}
                onOpenOptions={() => onOpenLineOptions(lineKey)}
                onOverrideChange={(value) => onLineOverrideChange(lineKey, value)}
                onQuantityChange={(next) => onQuantityChange(line, next)}
                onRemove={() => onRemoveLine(line)}
                optionsOpen={activeLineKey === lineKey}
                quotedLine={quote?.lines[lineIndex]}
              />
            );
          })
        )}
      </div>

      <div className="enterprise-cart-toolbar">
        <button
          className="enterprise-cart-toolbar__hold"
          disabled={draft.lines.length === 0}
          onClick={onHoldBill}
          type="button"
        >
          <span>{copy.holdCustomer}</span>
          {heldBillsCount > 0 && <strong>{heldBillsCount}</strong>}
        </button>
        <button
          aria-controls="bill-options-dialog"
          aria-expanded={isCartOptionsOpen}
          disabled={draft.lines.length === 0}
          onClick={onOpenBillOptions}
          ref={billOptionsLauncherRef}
          type="button"
        >
          <PlusIcon />
          <span>{copy.moreOptions}</span>
        </button>
      </div>

      <footer className="modern-cart-summary enterprise-cart-summary">
        <dl>
          <div>
            <dt>{copy.subtotal}</dt>
            <dd>
              {quote
                ? formatMoney(quote.totals.grossAmount, currency, digits)
                : isQuoting
                  ? '…'
                  : '—'}
            </dd>
          </div>
          <div>
            <dt>{copy.discount}</dt>
            <dd>{quote ? formatMoney(quote.totals.discountAmount, currency, digits) : '—'}</dd>
          </div>
          <div>
            <dt>{copy.tax}</dt>
            <dd>{quote ? formatMoney(quote.totals.taxAmount, currency, digits) : '—'}</dd>
          </div>
          <div>
            <dt>{copy.total}</dt>
            <dd>{quote ? formatMoney(billTotal, currency, digits) : isQuoting ? '…' : '—'}</dd>
          </div>
        </dl>
        <div className="pos-payment-methods" aria-label={copy.collectPayment}>
          {paymentMethods.map((method) => (
            <button
              data-method-code={method.code.toUpperCase()}
              disabled={!canCreateSale || !quote || isQuoting || draft.lines.length === 0}
              key={method.salonPaymentMethodId}
              onClick={() => onPayWithMethod(method.salonPaymentMethodId)}
              type="button"
            >
              {method.name}
            </button>
          ))}
        </div>
        {needsGeneralPaymentAction && (
          <button
            disabled={!canCreateSale || !quote || isQuoting || draft.lines.length === 0}
            onClick={onPay}
            type="button"
          >
            <span>{isQuoting ? t('calculatingTotal') : copy.payNow}</span>
            <strong>{quote ? formatMoney(billTotal, currency, digits) : ''}</strong>
            <ArrowIcon />
          </button>
        )}
        {draft.lines.length === 0 && (
          <small className="enterprise-payment-hint">{copy.paymentDisabledHint}</small>
        )}
        {draft.lines.length > 0 && !canCreateSale && (
          <small className="enterprise-payment-hint">{copy.salePermissionRequired}</small>
        )}
      </footer>
    </aside>
  );
}
