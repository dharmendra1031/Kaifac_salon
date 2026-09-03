import type { ReactNode, RefObject } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosEmployeeSummary, PosSaleDraft, PosSaleQuote } from '../../core/types';
import { ArrowIcon, BarcodeIcon, CartIcon, CustomerIcon, PlusIcon } from '../../shared/components/PosIcons';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import type { LineDiscountDraft, LineOverrideDraft } from './cartTypes';
import { formatMoney } from '../../shared/utils/formatters';
import { CartLine } from './CartLine';

export interface CartPanelProps {
  activeLineId: number | null;
  billOptionsLauncherRef: RefObject<HTMLButtonElement | null>;
  billTotal: number;
  canAdjust: boolean;
  canCreateSale: boolean;
  copy: CheckoutCopy;
  currency: string;
  customerPanel: ReactNode;
  digits: number;
  draft: PosSaleDraft;
  employees: PosEmployeeSummary[];
  hasDraftData: boolean;
  isCartOptionsOpen: boolean;
  isLoadingEmployees: boolean;
  isQuoting: boolean;
  lineDiscounts: Record<string, LineDiscountDraft>;
  lineEmployeeIds: Record<string, number>;
  lineOverrides: Record<string, LineOverrideDraft>;
  onClearLineOptions: (lineId: number) => void;
  onLineDiscountChange: (lineId: number, value: LineDiscountDraft) => void;
  onLineEmployeeChange: (lineId: number, employeeId: number | null) => void;
  onLineOverrideChange: (lineId: number, value: LineOverrideDraft) => void;
  onNewCustomer: () => void;
  onOpenBillOptions: () => void;
  onOpenBarcode: () => void;
  onOpenLineOptions: (lineId: number | null) => void;
  onPay: () => void;
  onQuantityChange: (line: PosSaleDraft['lines'][number], next: number) => void;
  onRemoveLine: (lineId: number) => void;
  onReset: () => void;
  quote: PosSaleQuote | null;
  todayLocalDate: string;
}

export function CartPanel(props: CartPanelProps) {
  const { t } = usePosLocale();
  const {
    activeLineId,
    billOptionsLauncherRef,
    billTotal,
    canAdjust,
    canCreateSale,
    copy,
    currency,
    customerPanel,
    digits,
    draft,
    employees,
    hasDraftData,
    isCartOptionsOpen,
    isLoadingEmployees,
    isQuoting,
    lineDiscounts,
    lineEmployeeIds,
    lineOverrides,
    onClearLineOptions,
    onLineDiscountChange,
    onLineEmployeeChange,
    onLineOverrideChange,
    onNewCustomer,
    onOpenBillOptions,
    onOpenBarcode,
    onOpenLineOptions,
    onPay,
    onQuantityChange,
    onRemoveLine,
    onReset,
    quote,
    todayLocalDate,
  } = props;

  return (
    <aside className="modern-pos-cart enterprise-pos-cart">
      <header className="modern-pos-cart__header">
        <div><span className="enterprise-bill-status">{copy.newSale}</span><h2>{copy.currentBill}</h2><small>{todayLocalDate} · {draft.lines.length} {copy.items}</small></div>
        <button aria-label={copy.clearBill} disabled={!hasDraftData} onClick={onReset} title={copy.clearBill} type="button">{copy.clear}</button>
      </header>

      {customerPanel}

      <div className="modern-cart-lines enterprise-cart-lines">
        {draft.lines.length === 0 ? (
          <div className="modern-pos-empty modern-cart-empty">
            <CartIcon />
            <strong>{t('emptyCart')}</strong>
            <span>{copy.barcode} · Ctrl B</span>
            <div>
              <button onClick={onOpenBarcode} type="button"><BarcodeIcon />{copy.barcode}</button>
              <button onClick={onNewCustomer} type="button"><CustomerIcon />{copy.newCustomer}</button>
            </div>
          </div>
        ) : draft.lines.map((line, lineIndex) => (
          <CartLine
            canAdjust={canAdjust}
            copy={copy}
            currency={currency}
            digits={digits}
            employeeId={lineEmployeeIds[line.id] ?? null}
            employees={employees}
            isLoadingEmployees={isLoadingEmployees}
            key={`${line.type}-${line.id}`}
            line={line}
            lineDiscount={lineDiscounts[line.id]}
            lineOverride={lineOverrides[line.id]}
            onClearOptions={() => onClearLineOptions(line.id)}
            onCloseOptions={() => onOpenLineOptions(null)}
            onDiscountChange={(value) => onLineDiscountChange(line.id, value)}
            onEmployeeChange={(employeeId) => onLineEmployeeChange(line.id, employeeId)}
            onOpenOptions={() => onOpenLineOptions(line.id)}
            onOverrideChange={(value) => onLineOverrideChange(line.id, value)}
            onQuantityChange={(next) => onQuantityChange(line, next)}
            onRemove={() => onRemoveLine(line.id)}
            optionsOpen={activeLineId === line.id}
            quotedLine={quote?.lines[lineIndex]}
          />
        ))}
      </div>

      <div className="enterprise-cart-toolbar">
        <button aria-controls="bill-options-dialog" aria-expanded={isCartOptionsOpen} disabled={draft.lines.length === 0} onClick={onOpenBillOptions} ref={billOptionsLauncherRef} type="button"><PlusIcon /><span>{copy.moreOptions}</span></button>
      </div>

      <footer className="modern-cart-summary enterprise-cart-summary">
        <dl>
          <div><dt>{copy.subtotal}</dt><dd>{quote ? formatMoney(quote.totals.grossAmount, currency, digits) : isQuoting ? '…' : '—'}</dd></div>
          <div><dt>{copy.discount}</dt><dd>{quote ? formatMoney(quote.totals.discountAmount, currency, digits) : '—'}</dd></div>
          <div><dt>{copy.tax}</dt><dd>{quote ? formatMoney(quote.totals.taxAmount, currency, digits) : '—'}</dd></div>
          <div><dt>{copy.total}</dt><dd>{quote ? formatMoney(billTotal, currency, digits) : isQuoting ? '…' : '—'}</dd></div>
        </dl>
        <button disabled={!canCreateSale || !quote || isQuoting || draft.lines.length === 0} onClick={onPay} type="button"><span>{isQuoting ? t('calculatingTotal') : copy.payNow}</span><strong>{quote ? formatMoney(billTotal, currency, digits) : ''}</strong><ArrowIcon /></button>
        {draft.lines.length === 0 && <small className="enterprise-payment-hint">{copy.paymentDisabledHint}</small>}
        {draft.lines.length > 0 && !canCreateSale && <small className="enterprise-payment-hint">{copy.salePermissionRequired}</small>}
      </footer>
    </aside>
  );
}
