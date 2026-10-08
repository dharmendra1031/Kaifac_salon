import type { Ref } from 'react';
import type { PosLocale } from '../../core/locale';
import type { PosInvoice, PosSaleLineResult, PosWorkspace } from '../../core/types';
import { PrintableReceipt } from './PrintableReceipt';
import type { InvoiceActionMode, InvoiceCopy } from './invoiceTypes';
import { formatMoney } from './invoiceUtils';

export function InvoiceDetail({
  actionMode,
  actionFormRef,
  canRefund,
  canVoid,
  cashierName,
  copy,
  invoice,
  isProcessing,
  locale,
  workspace,
  reason,
  refundReference,
  returnDispositions,
  returnQuantities,
  selectedRefundTotal,
  onCancelAction,
  onClearSelection,
  onPrint,
  onReasonChange,
  onRefund,
  onRefundReferenceChange,
  onReturnDispositionChange,
  onReturnQuantityChange,
  onSelectAll,
  onStartAction,
  onVoid,
}: {
  actionMode: InvoiceActionMode;
  actionFormRef: Ref<HTMLElement>;
  canRefund: boolean;
  canVoid: boolean;
  cashierName: string;
  copy: InvoiceCopy;
  invoice: PosInvoice;
  isProcessing: boolean;
  locale: PosLocale;
  workspace: PosWorkspace;
  reason: string;
  refundReference: string;
  returnDispositions: Record<string, string>;
  returnQuantities: Record<string, string>;
  selectedRefundTotal: number;
  onCancelAction: () => void;
  onClearSelection: () => void;
  onPrint: () => void;
  onReasonChange: (value: string) => void;
  onRefund: () => void;
  onRefundReferenceChange: (value: string) => void;
  onReturnDispositionChange: (lineId: number, value: string) => void;
  onReturnQuantityChange: (lineId: number, value: string) => void;
  onSelectAll: () => void;
  onStartAction: (mode: Exclude<InvoiceActionMode, null>) => void;
  onVoid: () => void;
}) {
  const currency = invoice.totals.currencyCode;
  const posted = invoice.invoice.status.toUpperCase() === 'POSTED';
  const hasReturnableLine = invoice.lines.some((line) => line.returnableQuantity > 0);
  const hasRefundablePayment = invoice.payments.some((payment) => payment.refundableAmount > 0);
  const refundEligible = posted && hasReturnableLine && hasRefundablePayment;
  const voidEligible =
    posted && invoice.invoice.refundedAmount === 0 && invoice.totals.grandTotalAmount > 0;

  return (
    <div className="invoice-detail-inner">
      <PrintableReceipt
        cashierName={cashierName}
        invoice={invoice}
        locale={locale}
        workspace={workspace}
      />

      <div className="invoice-actions no-print">
        <button className="button-secondary" onClick={onPrint} type="button">
          {copy.reprint}
        </button>
        <button
          disabled={!canRefund || !refundEligible}
          onClick={() => onStartAction('refund')}
          type="button"
        >
          {copy.refund}
        </button>
        <button
          className="danger-button"
          disabled={!canVoid || !voidEligible}
          onClick={() => onStartAction('void')}
          type="button"
        >
          {copy.voidInvoice}
        </button>
      </div>

      {!actionMode && (!posted || !refundEligible) && (
        <p className="invoice-action-hint no-print">
          {!posted ? copy.postedOnly : copy.refundUnavailable}
        </p>
      )}

      {actionMode === 'refund' && (
        <section
          aria-label={copy.refund}
          className="invoice-action-form no-print"
          ref={actionFormRef}
          tabIndex={-1}
        >
          <div className="invoice-action-heading">
            <h3>{copy.refund}</h3>
            <strong>{formatMoney(selectedRefundTotal, currency, locale)}</strong>
          </div>
          <div className="invoice-select-actions">
            <button className="button-secondary" onClick={onSelectAll} type="button">
              {copy.selectAll}
            </button>
            <button className="button-secondary" onClick={onClearSelection} type="button">
              {copy.clearSelection}
            </button>
          </div>
          <div className="invoice-return-lines">
            {invoice.lines.map((line) =>
              line.id ? (
                <ReturnLineEditor
                  copy={copy}
                  key={line.id}
                  line={line}
                  locale={locale}
                  currency={currency}
                  disposition={returnDispositions[line.id] ?? 'NO_STOCK_EFFECT'}
                  quantity={returnQuantities[line.id] ?? ''}
                  onDispositionChange={(value) => onReturnDispositionChange(line.id!, value)}
                  onQuantityChange={(value) => onReturnQuantityChange(line.id!, value)}
                />
              ) : null,
            )}
          </div>
          <label>
            <span>{copy.reason}</span>
            <textarea value={reason} onChange={(event) => onReasonChange(event.target.value)} />
          </label>
          <label>
            <span>{copy.refundReference}</span>
            <input
              value={refundReference}
              onChange={(event) => onRefundReferenceChange(event.target.value)}
            />
            <small>{copy.refundReferenceHint}</small>
          </label>
          <div className="invoice-form-actions">
            <button
              className="button-secondary"
              disabled={isProcessing}
              onClick={onCancelAction}
              type="button"
            >
              {copy.cancel}
            </button>
            <button
              className="button-primary"
              disabled={isProcessing}
              onClick={onRefund}
              type="button"
            >
              {isProcessing ? copy.processing : copy.submitRefund}
            </button>
          </div>
        </section>
      )}

      {actionMode === 'void' && (
        <section
          aria-label={copy.voidInvoice}
          className="invoice-action-form no-print"
          ref={actionFormRef}
          tabIndex={-1}
        >
          <div className="invoice-action-heading">
            <h3>{copy.voidInvoice}</h3>
            <strong>{formatMoney(invoice.totals.grandTotalAmount, currency, locale)}</strong>
          </div>
          <label>
            <span>{copy.reason}</span>
            <textarea value={reason} onChange={(event) => onReasonChange(event.target.value)} />
          </label>
          <label>
            <span>{copy.refundReference}</span>
            <input
              value={refundReference}
              onChange={(event) => onRefundReferenceChange(event.target.value)}
            />
            <small>{copy.refundReferenceHint}</small>
          </label>
          <div className="invoice-form-actions">
            <button
              className="button-secondary"
              disabled={isProcessing}
              onClick={onCancelAction}
              type="button"
            >
              {copy.cancel}
            </button>
            <button
              className="danger-button"
              disabled={isProcessing}
              onClick={onVoid}
              type="button"
            >
              {isProcessing ? copy.processing : copy.confirmVoid}
            </button>
          </div>
        </section>
      )}
    </div>
  );
}

function ReturnLineEditor({
  copy,
  currency,
  disposition,
  line,
  locale,
  quantity,
  onDispositionChange,
  onQuantityChange,
}: {
  copy: InvoiceCopy;
  currency: string;
  disposition: string;
  line: PosSaleLineResult;
  locale: PosLocale;
  quantity: string;
  onDispositionChange: (value: string) => void;
  onQuantityChange: (value: string) => void;
}) {
  const displayName =
    locale === 'ar' && line.nameArabic.trim() ? line.nameArabic : line.nameEnglish;
  return (
    <article className="invoice-return-line">
      <div>
        <strong>{displayName}</strong>
        <small>
          {line.code} · {formatMoney(line.returnableAmount, currency, locale)}
        </small>
      </div>
      <label>
        <span>{copy.returnQuantity}</span>
        <input
          disabled={line.returnableQuantity <= 0}
          min="0"
          max={line.returnableQuantity}
          step="1"
          type="number"
          value={quantity}
          onChange={(event) => onQuantityChange(event.target.value)}
        />
      </label>
      {line.type === 'PRODUCT' ? (
        <label>
          <span>{copy.disposition}</span>
          <select
            disabled={line.returnableQuantity <= 0}
            value={disposition}
            onChange={(event) => onDispositionChange(event.target.value)}
          >
            <option value="NO_STOCK_EFFECT">{copy.noStockEffect}</option>
            <option value="RESTOCK">{copy.restock}</option>
            <option value="DAMAGED">{copy.damaged}</option>
          </select>
        </label>
      ) : (
        <small>{copy.noStockEffect}</small>
      )}
    </article>
  );
}
