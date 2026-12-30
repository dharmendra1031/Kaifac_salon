import { formatDate } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import { useEffect, useRef, type ReactNode } from 'react';
import { posTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import { InvoiceDetail } from './InvoiceDetail';
import { focusableElements, formatMoney } from './invoiceUtils';
import { useInvoiceHistory } from './useInvoiceHistory';
import { useInvoiceReport } from './useInvoiceReport';

export interface InvoiceHistoryProps {
  session: PosSession;
  openSequence?: number;
  /** @deprecated Kept only so older callers compile while checkout ownership moves to the app shell. */
  languageControl?: ReactNode;
  /** @deprecated Invoice history no longer owns logout. */
  onLogout?: () => void;
  /** @deprecated Invoice history no longer owns branch switching. */
  onSwitchBranch?: (branchId: string) => Promise<void>;
}

/** Invoice history, refund and void UI. Checkout is intentionally not rendered here. */
export function InvoiceHistory({ openSequence = 0, session }: InvoiceHistoryProps) {
  const { locale } = usePosLocale();
  const { isOpeningReport, reportError, openInvoiceReport } = useInvoiceReport(session.accessToken);
  const copy = posTranslations[locale];
  const invoice = useInvoiceHistory({ copy, locale, session });
  const overlayRef = useRef<HTMLDivElement>(null);
  const closeButtonRef = useRef<HTMLButtonElement>(null);
  const detailRef = useRef<HTMLElement>(null);
  const actionFormRef = useRef<HTMLElement>(null);
  const actionModeRef = useRef(invoice.actionMode);
  const processingRef = useRef(invoice.isProcessing);
  actionModeRef.current = invoice.actionMode;
  processingRef.current = invoice.isProcessing;

  useEffect(() => {
    if (openSequence > 0) invoice.openHistory();
  }, [openSequence]);

  useEffect(() => {
    if (!invoice.isOpen) return;

    const previouslyFocused =
      document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const previousBodyOverflow = document.body.style.overflow;
    const focusFrame = window.requestAnimationFrame(() => closeButtonRef.current?.focus());

    const handleDialogKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        event.stopPropagation();
        if (processingRef.current) return;
        if (actionModeRef.current) {
          invoice.cancelAction();
          window.requestAnimationFrame(() => detailRef.current?.focus());
        } else invoice.setIsOpen(false);
        return;
      }
      if (event.key !== 'Tab') return;

      const focusable = focusableElements(overlayRef.current);
      if (focusable.length === 0) {
        event.preventDefault();
        overlayRef.current?.focus();
        return;
      }
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (
        event.shiftKey &&
        (document.activeElement === first || !overlayRef.current?.contains(document.activeElement))
      ) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };

    document.body.style.overflow = 'hidden';
    document.addEventListener('keydown', handleDialogKeyDown);
    return () => {
      window.cancelAnimationFrame(focusFrame);
      document.removeEventListener('keydown', handleDialogKeyDown);
      document.body.style.overflow = previousBodyOverflow;
      window.setTimeout(() => {
        if (previouslyFocused?.isConnected) previouslyFocused.focus();
      }, 0);
    };
  }, [invoice.isOpen]);

  async function selectInvoice(invoiceId: number) {
    const loaded = await invoice.loadInvoice(invoiceId);
    if (!loaded || !window.matchMedia('(max-width: 1050px)').matches) return;
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    window.requestAnimationFrame(() => {
      detailRef.current?.scrollIntoView({
        behavior: reducedMotion ? 'auto' : 'smooth',
        block: 'start',
      });
      detailRef.current?.focus({ preventScroll: true });
    });
  }

  useEffect(() => {
    if (!invoice.isOpen || !invoice.actionMode) return;
    const focusFrame = window.requestAnimationFrame(() => {
      const form = actionFormRef.current;
      if (!form) return;
      form.scrollIntoView({
        behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
        block: 'start',
      });
      form.focus({ preventScroll: true });
    });
    return () => window.cancelAnimationFrame(focusFrame);
  }, [invoice.actionMode, invoice.isOpen]);

  return (
    <div className="invoice-history-shell">
      {invoice.isOpen && (
        <div
          aria-label={copy.invoiceHistory}
          aria-modal="true"
          className="invoice-history-overlay"
          id="pos-invoice-history-dialog"
          onMouseDown={(event) => {
            if (!invoice.isProcessing && event.target === event.currentTarget)
              invoice.setIsOpen(false);
          }}
          ref={overlayRef}
          role="dialog"
          tabIndex={-1}
        >
          <section className="invoice-history-workspace">
            <header className="invoice-history-header">
              <div>
                <small>{invoice.workspace?.branch.name}</small>
                <h2>{copy.invoiceHistory}</h2>
              </div>
              <button
                aria-label={copy.close}
                className="button-secondary"
                disabled={invoice.isProcessing}
                onClick={() => invoice.setIsOpen(false)}
                ref={closeButtonRef}
                type="button"
              >
                {copy.close}
              </button>
            </header>

            <form
              className="invoice-history-filters"
              onSubmit={(event) => {
                event.preventDefault();
                invoice.setPage(1);
                void invoice.loadInvoices(1);
              }}
            >
              <label>
                <span>{copy.from}</span>
                <DateInput
                  type="date"
                  value={invoice.fromDate}
                  onChange={(isoDate) => invoice.setFromDate(isoDate)}
                />
              </label>
              <label>
                <span>{copy.to}</span>
                <DateInput
                  type="date"
                  value={invoice.toDate}
                  onChange={(isoDate) => invoice.setToDate(isoDate)}
                />
              </label>
              <label className="invoice-history-search">
                <span>{copy.search}</span>
                <input
                  value={invoice.search}
                  onChange={(event) => invoice.setSearch(event.target.value)}
                />
              </label>
              <button className="button-primary" disabled={invoice.isLoadingList} type="submit">
                {copy.refresh}
              </button>
            </form>

            {invoice.error && (
              <div className="global-alert" role="alert">
                {invoice.error}
              </div>
            )}
            {invoice.notice && (
              <div className="invoice-history-notice" role="status">
                {invoice.notice}
              </div>
            )}

            <div className="invoice-history-content">
              <section className="invoice-history-list">
                {invoice.isLoadingList ? (
                  <p className="empty-state">{copy.loading}</p>
                ) : !invoice.invoicePage?.items.length ? (
                  <p className="empty-state">{copy.noInvoices}</p>
                ) : (
                  <div className="invoice-history-table-wrap">
                    <table className="invoice-history-table">
                      <thead>
                        <tr>
                          <th>{copy.invoice}</th>
                          <th>{copy.customer}</th>
                          <th>{copy.date}</th>
                          <th>{copy.status}</th>
                          <th>{copy.total}</th>
                        </tr>
                      </thead>
                      <tbody>
                        {invoice.invoicePage.items.map((item) => (
                          <tr
                            aria-label={`${copy.invoice} ${item.invoiceNumber}, ${item.customerDisplayName}, ${formatMoney(item.grandTotalAmount, item.currencyCode, locale)}`}
                            className={
                              invoice.selectedInvoice?.invoice.id === item.id ? 'is-selected' : ''
                            }
                            key={item.id}
                            onClick={() => void selectInvoice(item.id)}
                            onKeyDown={(event) => {
                              if (event.key !== 'Enter' && event.key !== ' ') return;
                              event.preventDefault();
                              void selectInvoice(item.id);
                            }}
                            tabIndex={0}
                          >
                            <td>
                              <strong>{item.invoiceNumber}</strong>
                              <small>{item.settlementStatus}</small>
                            </td>
                            <td>{item.customerDisplayName}</td>
                            <td>{formatDate(item.localBusinessDate)}</td>
                            <td>
                              <span className="invoice-status">{item.status}</span>
                            </td>
                            <td>
                              <strong>
                                {formatMoney(item.grandTotalAmount, item.currencyCode, locale)}
                              </strong>
                              {item.refundedAmount > 0 && (
                                <small>
                                  {copy.refunded}:{' '}
                                  {formatMoney(item.refundedAmount, item.currencyCode, locale)}
                                </small>
                              )}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
                <footer className="invoice-history-pagination">
                  <button
                    className="button-secondary"
                    disabled={!invoice.invoicePage || invoice.page <= 1 || invoice.isLoadingList}
                    onClick={() => invoice.setPage((current) => current - 1)}
                    type="button"
                  >
                    {copy.previous}
                  </button>
                  <span>
                    {copy.page} {invoice.invoicePage?.page ?? 0} /{' '}
                    {invoice.invoicePage?.totalPages ?? 0}
                  </span>
                  <button
                    className="button-secondary"
                    disabled={
                      !invoice.invoicePage ||
                      invoice.page >= invoice.invoicePage.totalPages ||
                      invoice.isLoadingList
                    }
                    onClick={() => invoice.setPage((current) => current + 1)}
                    type="button"
                  >
                    {copy.next}
                  </button>
                </footer>
              </section>

              <section
                aria-busy={invoice.isLoadingDetail}
                aria-label={
                  invoice.selectedInvoice
                    ? `${copy.invoice} ${invoice.selectedInvoice.invoice.invoiceNumber}`
                    : copy.selectInvoice
                }
                className="invoice-history-detail"
                ref={detailRef}
                tabIndex={-1}
              >
                {isOpeningReport && <p role="status">Preparing invoice PDF...</p>}

                {reportError && (
                  <p className="global-alert" role="alert">
                    {reportError}
                  </p>
                )}
                {invoice.isLoadingDetail ? (
                  <p className="empty-state">{copy.loading}</p>
                ) : !invoice.selectedInvoice || !invoice.workspace ? (
                  <p className="empty-state">{copy.selectInvoice}</p>
                ) : (
                  <InvoiceDetail
                    actionMode={invoice.actionMode}
                    actionFormRef={actionFormRef}
                    canRefund={invoice.canRefund}
                    canVoid={invoice.canVoid}
                    cashierName={session.user.fullName}
                    copy={copy}
                    invoice={invoice.selectedInvoice}
                    isProcessing={invoice.isProcessing}
                    locale={locale}
                    workspace={invoice.workspace}
                    reason={invoice.reason}
                    refundReference={invoice.refundReference}
                    returnDispositions={invoice.returnDispositions}
                    returnQuantities={invoice.returnQuantities}
                    selectedRefundTotal={invoice.selectedRefundTotal}
                    onCancelAction={invoice.cancelAction}
                    onClearSelection={invoice.clearReturnSelection}
                    // onPrint={() => window.print()}
                    onPrint={() => {
                      if (invoice.selectedInvoice) {
                        void openInvoiceReport(invoice.selectedInvoice.invoice.id);
                      }
                    }}
                    onReasonChange={invoice.setReason}
                    onRefund={() => void invoice.submitRefund()}
                    onRefundReferenceChange={invoice.setRefundReference}
                    onReturnDispositionChange={invoice.setReturnDisposition}
                    onReturnQuantityChange={invoice.setReturnQuantity}
                    onSelectAll={invoice.selectAllReturnLines}
                    onStartAction={invoice.startAction}
                    onVoid={() => void invoice.submitVoid()}
                  />
                )}
              </section>
            </div>
          </section>
        </div>
      )}
    </div>
  );
}
