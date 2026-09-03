import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { ApiError, apiRequest } from '../../core/apiClient';
import { usePosLocale, type PosLocale } from '../../core/locale';
import { posTranslations } from '../../core/i18n';
import type {
  PosInvoice,
  PosInvoiceSummary,
  PosSaleLineResult,
  PosSession,
  PosWorkspace,
} from '../../core/types';
import { PosCheckout } from '../checkout/PosCheckout';
import { PrintableReceipt } from './PrintableReceipt';

type PosInvoicePage = {
  items: PosInvoiceSummary[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};

type RefundRow = {
  parentPaymentId: number;
  salonPaymentMethodId: number;
  amount: number;
  externalReference: string | null;
  maskedDisplayData: null;
};

type ActionMode = 'refund' | 'void' | null;
type PhaseFourCopy = (typeof posTranslations)['en'];

export function InvoiceManagement({
  languageControl,
  session,
  onLogout,
  onSwitchBranch,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}) {
  const { locale } = usePosLocale();
  const copy: PhaseFourCopy = posTranslations[locale];
  const branchId = session.user.currentBranchId || session.user.defaultBranchId;

  const [workspace, setWorkspace] = useState<PosWorkspace | null>(null);
  const [isOpen, setIsOpen] = useState(false);
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [invoicePage, setInvoicePage] = useState<PosInvoicePage | null>(null);
  const [selectedInvoice, setSelectedInvoice] = useState<PosInvoice | null>(null);
  const [isLoadingList, setIsLoadingList] = useState(false);
  const [isLoadingDetail, setIsLoadingDetail] = useState(false);
  const [isProcessing, setIsProcessing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [actionMode, setActionMode] = useState<ActionMode>(null);
  const [reason, setReason] = useState('');
  const [refundReference, setRefundReference] = useState('');
  const [returnQuantities, setReturnQuantities] = useState<Record<string, string>>({});
  const [returnDispositions, setReturnDispositions] = useState<Record<string, string>>({});
  const launcherRef = useRef<HTMLButtonElement>(null);
  const overlayRef = useRef<HTMLDivElement>(null);
  const closeButtonRef = useRef<HTMLButtonElement>(null);
  const detailRef = useRef<HTMLElement>(null);
  const actionModeRef = useRef<ActionMode>(null);
  const isProcessingRef = useRef(false);
  const listRequestSequence = useRef(0);
  const detailRequestSequence = useRef(0);
  const refundIdempotencyKeyRef = useRef<string | null>(null);
  const voidIdempotencyKeyRef = useRef<string | null>(null);

  useEffect(() => () => {
    listRequestSequence.current += 1;
    detailRequestSequence.current += 1;
  }, []);

  useEffect(() => {
    if (isOpen) return;
    listRequestSequence.current += 1;
    detailRequestSequence.current += 1;
    setIsLoadingList(false);
    setIsLoadingDetail(false);
  }, [isOpen]);

  useEffect(() => {
    const controller = new AbortController();
    void apiRequest<PosWorkspace>(
      `/api/pos/workspace?branchId=${encodeURIComponent(branchId)}`,
      { signal: controller.signal },
      session.accessToken,
    ).then((result) => {
      setWorkspace(result);
      setFromDate(shiftDate(result.branch.todayLocalDate, -30));
      setToDate(result.branch.todayLocalDate);
    }).catch((caught: unknown) => {
      if (!controller.signal.aborted) setError(errorMessage(caught, copy.loadFailed));
    });
    return () => controller.abort();
  }, [branchId, session.accessToken, copy.loadFailed]);

  useEffect(() => {
    listRequestSequence.current += 1;
    detailRequestSequence.current += 1;
    setIsLoadingList(false);
    setIsLoadingDetail(false);
    setIsOpen(false);
    setInvoicePage(null);
    setSelectedInvoice(null);
    setActionMode(null);
    setPage(1);
    setSearch('');
    setError(null);
    setNotice(null);
    clearOperationKeys();
  }, [branchId]);

  useEffect(() => {
    if (!isOpen || !fromDate || !toDate) return;
    void loadInvoices(page);
  }, [isOpen, page]);

  useEffect(() => {
    actionModeRef.current = actionMode;
  }, [actionMode]);

  useEffect(() => {
    isProcessingRef.current = isProcessing;
  }, [isProcessing]);

  useEffect(() => {
    if (!isOpen) return;

    const previouslyFocused = document.activeElement instanceof HTMLElement
      ? document.activeElement
      : launcherRef.current;
    const previousBodyOverflow = document.body.style.overflow;
    const focusFrame = window.requestAnimationFrame(() => closeButtonRef.current?.focus());

    const handleDialogKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        event.stopPropagation();
        if (isProcessingRef.current) return;
        if (actionModeRef.current) {
          cancelAction();
          window.requestAnimationFrame(() => detailRef.current?.focus());
        } else {
          setIsOpen(false);
        }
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
      if (event.shiftKey && (document.activeElement === first || !overlayRef.current?.contains(document.activeElement))) {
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
        else launcherRef.current?.focus();
      }, 0);
    };
  }, [isOpen]);

  const canRefund = Boolean(workspace?.branch.canRefund && session.user.permissions.includes('pos.refund'));
  const canVoid = Boolean(workspace?.branch.canVoid && session.user.permissions.includes('pos.void'));

  const selectedRefundTotal = useMemo(() => {
    if (!selectedInvoice) return 0;
    const digits = selectedInvoice.totals.currencyDecimalDigits;
    return roundCurrency(selectedInvoice.lines.reduce((total, line) => {
      if (!line.id || line.quantity <= 0 || line.returnableQuantity <= 0) return total;
      const quantity = safeNumber(returnQuantities[line.id]);
      if (quantity <= 0) return total;
      const amount = quantity === line.returnableQuantity
        ? line.returnableAmount
        : line.totalAmount * quantity / line.quantity;
      return total + amount;
    }, 0), digits);
  }, [returnQuantities, selectedInvoice]);

  function clearOperationKeys() {
    refundIdempotencyKeyRef.current = null;
    voidIdempotencyKeyRef.current = null;
  }

  function clearCurrentOperationKey() {
    if (actionModeRef.current === 'refund') refundIdempotencyKeyRef.current = null;
    if (actionModeRef.current === 'void') voidIdempotencyKeyRef.current = null;
  }

  function openHistory() {
    setIsOpen(true);
    setNotice(null);
    setError(null);
  }

  async function loadInvoices(nextPage: number) {
    if (!fromDate || !toDate) return;
    const requestId = ++listRequestSequence.current;
    detailRequestSequence.current += 1;
    setIsLoadingDetail(false);
    setIsLoadingList(true);
    setError(null);
    try {
      const query = new URLSearchParams({
        branchId: String(branchId),
        from: fromDate,
        to: toDate,
        page: String(nextPage),
        pageSize: '30',
      });
      if (search.trim()) query.set('search', search.trim());
      const result = await apiRequest<PosInvoicePage>(
        `/api/pos/invoices?${query.toString()}`,
        {},
        session.accessToken,
      );
      if (listRequestSequence.current !== requestId) return;
      const lastPage = Math.max(1, result.totalPages);
      if (nextPage > lastPage) {
        setPage(lastPage);
        return;
      }
      setInvoicePage(result);
      setPage(result.page);
      setSelectedInvoice((current) => current && !result.items.some((item) => item.id === current.invoice.id)
        ? null
        : current);
    } catch (caught: unknown) {
      if (listRequestSequence.current === requestId) {
        setInvoicePage(null);
        setError(errorMessage(caught, copy.loadFailed));
      }
    } finally {
      if (listRequestSequence.current === requestId) setIsLoadingList(false);
    }
  }

  async function loadInvoice(invoiceId: number) {
    const requestId = ++detailRequestSequence.current;
    setIsLoadingDetail(true);
    setError(null);
    setNotice(null);
    setActionMode(null);
    clearOperationKeys();
    try {
      const result = await apiRequest<PosInvoice>(
        `/api/pos/invoices/${encodeURIComponent(invoiceId)}`,
        {},
        session.accessToken,
      );
      if (detailRequestSequence.current !== requestId) return;
      setSelectedInvoice(result);
      resetActionForm(result);
      if (window.matchMedia('(max-width: 1050px)').matches) {
        const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        window.requestAnimationFrame(() => {
          detailRef.current?.scrollIntoView({ behavior: reducedMotion ? 'auto' : 'smooth', block: 'start' });
          detailRef.current?.focus({ preventScroll: true });
        });
      }
    } catch (caught: unknown) {
      if (detailRequestSequence.current === requestId) {
        setSelectedInvoice(null);
        setError(errorMessage(caught, copy.detailFailed));
      }
    } finally {
      if (detailRequestSequence.current === requestId) setIsLoadingDetail(false);
    }
  }

  function resetActionForm(invoice = selectedInvoice) {
    setReason('');
    setRefundReference('');
    setReturnQuantities({});
    setReturnDispositions(Object.fromEntries(
      (invoice?.lines ?? []).filter((line) => line.id).map((line) => [line.id!, 'NO_STOCK_EFFECT']),
    ));
  }

  function startAction(mode: Exclude<ActionMode, null>) {
    setActionMode(mode);
    actionModeRef.current = mode;
    resetActionForm();
    clearOperationKeys();
    setError(null);
    setNotice(null);
  }

  function cancelAction() {
    setActionMode(null);
    actionModeRef.current = null;
    resetActionForm();
    clearOperationKeys();
    setError(null);
  }

  function mutateFinancialDraft(change: () => void) {
    clearCurrentOperationKey();
    change();
  }

  function selectAllReturnLines() {
    if (!selectedInvoice) return;
    mutateFinancialDraft(() => setReturnQuantities(Object.fromEntries(
      selectedInvoice.lines
        .filter((line) => line.id && line.returnableQuantity > 0)
        .map((line) => [line.id!, String(line.returnableQuantity)]),
    )));
  }

  function validateReturn(): string | null {
    if (!selectedInvoice) return copy.refundUnavailable;
    if (!canRefund) return copy.noPermission;
    if (selectedInvoice.invoice.status.toUpperCase() !== 'POSTED') return copy.postedOnly;
    if (!reason.trim()) return copy.reasonRequired;

    const selectedLines = selectedInvoice.lines.filter((line) =>
      line.id && safeNumber(returnQuantities[line.id]) > 0);
    if (selectedLines.length === 0) return copy.lineRequired;

    for (const line of selectedLines) {
      const quantity = safeNumber(returnQuantities[line.id!]);
      if (quantity <= 0 || quantity > line.returnableQuantity) return copy.invalidQuantity;
      if ((line.type === 'MEMBERSHIP' || line.type === 'PACKAGE') && quantity !== line.quantity) {
        return copy.fullReturnRequired;
      }
    }

    if (selectedRefundTotal <= 0) return copy.invalidQuantity;
    try {
      allocateRefunds(selectedInvoice, selectedRefundTotal, refundReference, copy);
    } catch (caught: unknown) {
      return caught instanceof Error ? caught.message : copy.refundFailed;
    }
    return null;
  }

  async function submitRefund() {
    if (!selectedInvoice || isProcessingRef.current) return;
    const validation = validateReturn();
    if (validation) {
      setError(validation);
      return;
    }

    const refundAmount = formatMoney(selectedRefundTotal, selectedInvoice.totals.currencyCode, locale);
    if (!window.confirm(`${copy.submitRefund}: ${refundAmount} · ${copy.invoice} ${selectedInvoice.invoice.invoiceNumber}?`)) return;

    isProcessingRef.current = true;
    setIsProcessing(true);
    setError(null);
    setNotice(null);
    // Timeout/retry me same financial intent ko same key se replay karna hai; warna return double-post ho sakta hai.
    const idempotencyKey = refundIdempotencyKeyRef.current ?? createKey('return');
    refundIdempotencyKeyRef.current = idempotencyKey;
    try {
      const refunds = allocateRefunds(selectedInvoice, selectedRefundTotal, refundReference, copy);
      const lines = selectedInvoice.lines.flatMap((line) => {
        if (!line.id) return [];
        const quantity = safeNumber(returnQuantities[line.id]);
        if (quantity <= 0) return [];
        const disposition = line.type === 'PRODUCT'
          ? returnDispositions[line.id] ?? 'NO_STOCK_EFFECT'
          : 'NO_STOCK_EFFECT';
        return [{
          invoiceLineId: line.id,
          quantity,
          restockQuantity: disposition === 'RESTOCK' ? quantity : 0,
          disposition,
          reason: reason.trim(),
        }];
      });
      const result = await apiRequest<PosInvoice>(
        '/api/pos/returns',
        {
          method: 'POST',
          body: JSON.stringify({
            invoiceId: selectedInvoice.invoice.id,
            reason: reason.trim(),
            lines,
            refunds,
            idempotencyKey,
          }),
        },
        session.accessToken,
      );
      refundIdempotencyKeyRef.current = null;
      setSelectedInvoice(result);
      setActionMode(null);
      actionModeRef.current = null;
      resetActionForm(result);
      setNotice(copy.refundSuccess);
      await loadInvoices(page);
    } catch (caught: unknown) {
      setError(errorMessage(caught, copy.refundFailed));
    } finally {
      isProcessingRef.current = false;
      setIsProcessing(false);
    }
  }

  function validateVoid(): string | null {
    if (!selectedInvoice) return copy.voidUnavailable;
    if (!canVoid) return copy.noPermission;
    if (selectedInvoice.invoice.status.toUpperCase() !== 'POSTED') return copy.postedOnly;
    if (selectedInvoice.invoice.refundedAmount > 0 || selectedInvoice.totals.grandTotalAmount <= 0) {
      return copy.voidUnavailable;
    }
    if (!reason.trim()) return copy.reasonRequired;
    try {
      allocateRefunds(selectedInvoice, selectedInvoice.totals.grandTotalAmount, refundReference, copy);
    } catch (caught: unknown) {
      return caught instanceof Error ? caught.message : copy.voidFailed;
    }
    return null;
  }

  async function submitVoid() {
    if (!selectedInvoice || isProcessingRef.current) return;
    const validation = validateVoid();
    if (validation) {
      setError(validation);
      return;
    }
    if (!window.confirm(`${copy.voidInvoice}: ${selectedInvoice.invoice.invoiceNumber}?`)) return;

    isProcessingRef.current = true;
    setIsProcessing(true);
    setError(null);
    setNotice(null);
    // Same void retry ko same key se replay karna hai; timeout ke baad naya financial intent create nahi karna.
    const idempotencyKey = voidIdempotencyKeyRef.current ?? createKey('void');
    voidIdempotencyKeyRef.current = idempotencyKey;
    try {
      const refunds = allocateRefunds(
        selectedInvoice,
        selectedInvoice.totals.grandTotalAmount,
        refundReference,
        copy,
      );
      const result = await apiRequest<PosInvoice>(
        `/api/pos/invoices/${encodeURIComponent(selectedInvoice.invoice.id)}/void`,
        {
          method: 'POST',
          body: JSON.stringify({
            versionNumber: selectedInvoice.invoice.versionNumber,
            reason: reason.trim(),
            refunds,
            idempotencyKey,
          }),
        },
        session.accessToken,
      );
      voidIdempotencyKeyRef.current = null;
      setSelectedInvoice(result);
      setActionMode(null);
      actionModeRef.current = null;
      resetActionForm(result);
      setNotice(copy.voidSuccess);
      await loadInvoices(page);
    } catch (caught: unknown) {
      setError(errorMessage(caught, copy.voidFailed));
    } finally {
      isProcessingRef.current = false;
      setIsProcessing(false);
    }
  }

  return (
    <div className="phase-four-shell">
      <PosCheckout
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={onSwitchBranch}
      />

      <button
        aria-controls="pos-invoice-history-dialog"
        aria-expanded={isOpen}
        aria-haspopup="dialog"
        aria-label={copy.invoices}
        className="phase-four-launcher"
        disabled={!workspace}
        onClick={openHistory}
        ref={launcherRef}
        title={copy.invoiceHistory}
        type="button"
      >
        <svg aria-hidden="true" focusable="false" viewBox="0 0 24 24" width="20" height="20">
          <path d="M6 3h12v18l-2.5-1.6L13 21l-2.5-1.6L8 21l-2-1.3V3Z" fill="none" stroke="currentColor" strokeLinecap="round" strokeLinejoin="round" strokeWidth="1.8" />
          <path d="M9 8h6M9 12h6M9 16h3" fill="none" stroke="currentColor" strokeLinecap="round" strokeLinejoin="round" strokeWidth="1.8" />
        </svg>
        {copy.invoices}
      </button>

      {isOpen && (
        <div
          aria-label={copy.invoiceHistory}
          aria-modal="true"
          className="phase-four-overlay"
          id="pos-invoice-history-dialog"
          onMouseDown={(event) => {
            if (!isProcessing && event.target === event.currentTarget) setIsOpen(false);
          }}
          ref={overlayRef}
          role="dialog"
          tabIndex={-1}
        >
          <section className="phase-four-workspace">
            <header className="phase-four-header">
              <div>
                <small>{workspace?.branch.name}</small>
                <h2>{copy.invoiceHistory}</h2>
              </div>
              <button
                aria-label={copy.close}
                className="button-secondary"
                disabled={isProcessing}
                onClick={() => setIsOpen(false)}
                ref={closeButtonRef}
                type="button"
              >
                {copy.close}
              </button>
            </header>

            <form
              className="phase-four-filters"
              onSubmit={(event) => {
                event.preventDefault();
                setPage(1);
                void loadInvoices(1);
              }}
            >
              <label><span>{copy.from}</span><input type="date" value={fromDate} onChange={(event) => setFromDate(event.target.value)} /></label>
              <label><span>{copy.to}</span><input type="date" value={toDate} onChange={(event) => setToDate(event.target.value)} /></label>
              <label className="phase-four-search"><span>{copy.search}</span><input value={search} onChange={(event) => setSearch(event.target.value)} /></label>
              <button className="button-primary" disabled={isLoadingList} type="submit">{copy.refresh}</button>
            </form>

            {error && <div className="global-alert" role="alert">{error}</div>}
            {notice && <div className="phase-four-notice" role="status">{notice}</div>}

            <div className="phase-four-content">
              <section className="phase-four-list workspace-panel">
                {isLoadingList ? (
                  <p className="empty-state">{copy.loading}</p>
                ) : !invoicePage?.items.length ? (
                  <p className="empty-state">{copy.noInvoices}</p>
                ) : (
                  <div className="phase-four-table-wrap">
                    <table className="phase-four-table">
                      <thead><tr><th>{copy.invoice}</th><th>{copy.customer}</th><th>{copy.date}</th><th>{copy.status}</th><th>{copy.total}</th></tr></thead>
                      <tbody>
                        {invoicePage.items.map((invoice) => (
                          <tr
                            aria-label={`${copy.invoice} ${invoice.invoiceNumber}, ${invoice.customerDisplayName}, ${formatMoney(invoice.grandTotalAmount, invoice.currencyCode, locale)}`}
                            className={selectedInvoice?.invoice.id === invoice.id ? 'is-selected' : ''}
                            key={invoice.id}
                            onClick={() => void loadInvoice(invoice.id)}
                            onKeyDown={(event) => {
                              if (event.key !== 'Enter' && event.key !== ' ') return;
                              event.preventDefault();
                              void loadInvoice(invoice.id);
                            }}
                            tabIndex={0}
                          >
                            <td><strong>{invoice.invoiceNumber}</strong><small>{invoice.settlementStatus}</small></td>
                            <td>{invoice.customerDisplayName}</td>
                            <td>{invoice.localBusinessDate}</td>
                            <td><span className="phase-four-status">{invoice.status}</span></td>
                            <td><strong>{formatMoney(invoice.grandTotalAmount, invoice.currencyCode, locale)}</strong>{invoice.refundedAmount > 0 && <small>{copy.refunded}: {formatMoney(invoice.refundedAmount, invoice.currencyCode, locale)}</small>}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
                <footer className="phase-four-pagination">
                  <button className="button-secondary" disabled={!invoicePage || page <= 1 || isLoadingList} onClick={() => setPage((current) => current - 1)} type="button">{copy.previous}</button>
                  <span>{copy.page} {invoicePage?.page ?? 0} / {invoicePage?.totalPages ?? 0}</span>
                  <button className="button-secondary" disabled={!invoicePage || page >= invoicePage.totalPages || isLoadingList} onClick={() => setPage((current) => current + 1)} type="button">{copy.next}</button>
                </footer>
              </section>

              <section
                aria-busy={isLoadingDetail}
                aria-label={selectedInvoice
                  ? `${copy.invoice} ${selectedInvoice.invoice.invoiceNumber}`
                  : copy.selectInvoice}
                className="phase-four-detail workspace-panel"
                ref={detailRef}
                tabIndex={-1}
              >
                {isLoadingDetail ? (
                  <p className="empty-state">{copy.loading}</p>
                ) : !selectedInvoice || !workspace ? (
                  <p className="empty-state">{copy.selectInvoice}</p>
                ) : (
                  <InvoiceDetail
                    actionMode={actionMode}
                    canRefund={canRefund}
                    canVoid={canVoid}
                    copy={copy}
                    invoice={selectedInvoice}
                    isProcessing={isProcessing}
                    locale={locale}
                    cashierName={session.user.fullName}
                    workspace={workspace}
                    reason={reason}
                    refundReference={refundReference}
                    returnDispositions={returnDispositions}
                    returnQuantities={returnQuantities}
                    selectedRefundTotal={selectedRefundTotal}
                    onCancelAction={cancelAction}
                    onClearSelection={() => mutateFinancialDraft(() => setReturnQuantities({}))}
                    onPrint={() => window.print()}
                    onReasonChange={(value) => mutateFinancialDraft(() => setReason(value))}
                    onRefund={() => void submitRefund()}
                    onRefundReferenceChange={(value) => mutateFinancialDraft(() => setRefundReference(value))}
                    onReturnDispositionChange={(lineId, disposition) => mutateFinancialDraft(() => setReturnDispositions((current) => ({ ...current, [lineId]: disposition })))}
                    onReturnQuantityChange={(lineId, quantity) => mutateFinancialDraft(() => setReturnQuantities((current) => ({ ...current, [lineId]: quantity })))}
                    onSelectAll={selectAllReturnLines}
                    onStartAction={startAction}
                    onVoid={() => void submitVoid()}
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

function InvoiceDetail({
  actionMode,
  canRefund,
  canVoid,
  copy,
  cashierName,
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
  actionMode: ActionMode;
  canRefund: boolean;
  canVoid: boolean;
  copy: PhaseFourCopy;
  cashierName: string;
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
  onStartAction: (mode: Exclude<ActionMode, null>) => void;
  onVoid: () => void;
}) {
  const currency = invoice.totals.currencyCode;
  const posted = invoice.invoice.status.toUpperCase() === 'POSTED';
  const hasReturnableLine = invoice.lines.some((line) => line.returnableQuantity > 0);
  const hasRefundablePayment = invoice.payments.some((payment) => payment.refundableAmount > 0);
  const refundEligible = posted && hasReturnableLine && hasRefundablePayment;
  const voidEligible = posted && invoice.invoice.refundedAmount === 0 && invoice.totals.grandTotalAmount > 0;

  return (
    <div className="phase-four-detail-inner">
      <PrintableReceipt cashierName={cashierName} invoice={invoice} locale={locale} workspace={workspace} />

      <div className="phase-four-actions no-print">
        <button className="button-secondary" onClick={onPrint} type="button">{copy.reprint}</button>
        <button disabled={!canRefund || !refundEligible} onClick={() => onStartAction('refund')} type="button">{copy.refund}</button>
        <button className="phase-four-danger" disabled={!canVoid || !voidEligible} onClick={() => onStartAction('void')} type="button">{copy.voidInvoice}</button>
      </div>

      {!actionMode && (!posted || !refundEligible) && (
        <p className="phase-four-action-hint no-print">{!posted ? copy.postedOnly : copy.refundUnavailable}</p>
      )}

      {actionMode === 'refund' && (
        <section className="phase-four-action-form no-print">
          <div className="phase-four-action-heading"><h3>{copy.refund}</h3><strong>{formatMoney(selectedRefundTotal, currency, locale)}</strong></div>
          <div className="phase-four-select-actions">
            <button className="button-secondary" onClick={onSelectAll} type="button">{copy.selectAll}</button>
            <button className="button-secondary" onClick={onClearSelection} type="button">{copy.clearSelection}</button>
          </div>
          <div className="phase-four-return-lines">
            {invoice.lines.map((line) => line.id ? (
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
            ) : null)}
          </div>
          <label><span>{copy.reason}</span><textarea value={reason} onChange={(event) => onReasonChange(event.target.value)} /></label>
          <label><span>{copy.refundReference}</span><input value={refundReference} onChange={(event) => onRefundReferenceChange(event.target.value)} /><small>{copy.refundReferenceHint}</small></label>
          <div className="phase-four-form-actions">
            <button className="button-secondary" disabled={isProcessing} onClick={onCancelAction} type="button">{copy.cancel}</button>
            <button className="button-primary" disabled={isProcessing} onClick={onRefund} type="button">{isProcessing ? copy.processing : copy.submitRefund}</button>
          </div>
        </section>
      )}

      {actionMode === 'void' && (
        <section className="phase-four-action-form no-print">
          <div className="phase-four-action-heading"><h3>{copy.voidInvoice}</h3><strong>{formatMoney(invoice.totals.grandTotalAmount, currency, locale)}</strong></div>
          <label><span>{copy.reason}</span><textarea value={reason} onChange={(event) => onReasonChange(event.target.value)} /></label>
          <label><span>{copy.refundReference}</span><input value={refundReference} onChange={(event) => onRefundReferenceChange(event.target.value)} /><small>{copy.refundReferenceHint}</small></label>
          <div className="phase-four-form-actions">
            <button className="button-secondary" disabled={isProcessing} onClick={onCancelAction} type="button">{copy.cancel}</button>
            <button className="phase-four-danger" disabled={isProcessing} onClick={onVoid} type="button">{isProcessing ? copy.processing : copy.confirmVoid}</button>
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
  copy: PhaseFourCopy;
  currency: string;
  disposition: string;
  line: PosSaleLineResult;
  locale: PosLocale;
  quantity: string;
  onDispositionChange: (value: string) => void;
  onQuantityChange: (value: string) => void;
}) {
  // Catalog snapshot abhi English/Arabic fields deta hai; Arabic missing ho to blank ke bajay English fallback safe hai.
  const displayName = locale === 'ar' && line.nameArabic.trim() ? line.nameArabic : line.nameEnglish;
  return (
    <article className="phase-four-return-line">
      <div><strong>{displayName}</strong><small>{line.code} · {formatMoney(line.returnableAmount, currency, locale)}</small></div>
      <label><span>{copy.returnQuantity}</span><input disabled={line.returnableQuantity <= 0} min="0" max={line.returnableQuantity} step="1" type="number" value={quantity} onChange={(event) => onQuantityChange(event.target.value)} /></label>
      {line.type === 'PRODUCT' ? (
        <label><span>{copy.disposition}</span><select disabled={line.returnableQuantity <= 0} value={disposition} onChange={(event) => onDispositionChange(event.target.value)}><option value="NO_STOCK_EFFECT">{copy.noStockEffect}</option><option value="RESTOCK">{copy.restock}</option><option value="DAMAGED">{copy.damaged}</option></select></label>
      ) : <small>{copy.noStockEffect}</small>}
    </article>
  );
}

function allocateRefunds(
  invoice: PosInvoice,
  amount: number,
  reference: string,
  copy: PhaseFourCopy,
): RefundRow[] {
  const digits = invoice.totals.currencyDecimalDigits;
  let remaining = roundCurrency(amount, digits);
  const rows: RefundRow[] = [];

  for (const payment of invoice.payments) {
    if (remaining <= 0) break;
    const refundable = roundCurrency(payment.refundableAmount, digits);
    if (refundable <= 0) continue;
    const rowAmount = roundCurrency(Math.min(remaining, refundable), digits);
    if (rowAmount <= 0) continue;
    const isCash = payment.methodCode.trim().toUpperCase() === 'CASH';
    if (!isCash && !reference.trim()) throw new Error(copy.referenceRequired);
    rows.push({
      parentPaymentId: payment.id,
      // Historical payment identity API se lo; current workspace me method disabled ho sakta hai.
      salonPaymentMethodId: payment.salonPaymentMethodId,
      amount: rowAmount,
      externalReference: isCash ? null : reference.trim(),
      maskedDisplayData: null,
    });
    remaining = roundCurrency(remaining - rowAmount, digits);
  }

  if (remaining !== 0) throw new Error(copy.paymentMethodUnavailable);
  return rows;
}

function safeNumber(value: string | undefined): number {
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : 0;
}

function roundCurrency(value: number, digits: number): number {
  const factor = 10 ** digits;
  return Math.round((value + Number.EPSILON) * factor) / factor;
}

function shiftDate(date: string, days: number): string {
  const value = new Date(`${date}T00:00:00Z`);
  value.setUTCDate(value.getUTCDate() + days);
  return value.toISOString().slice(0, 10);
}

function createKey(prefix: string): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return `${prefix}-${crypto.randomUUID()}`;
  }
  return `${prefix}-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

function formatMoney(value: number, currency: string, locale: PosLocale): string {
  try {
    const numberLocale = locale === 'ar' ? 'ar-KW' : locale === 'hi' ? 'hi-IN' : 'en-KW';
    return new Intl.NumberFormat(numberLocale, {
      style: 'currency',
      currency,
    }).format(value);
  } catch {
    return `${currency} ${value.toFixed(2)}`;
  }
}

function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    return Object.values(error.fieldErrors).flat()[0] ?? error.message;
  }
  return error instanceof Error ? error.message : fallback;
}

function focusableElements(container: HTMLElement | null): HTMLElement[] {
  if (!container) return [];
  const selector = [
    'a[href]',
    'button:not([disabled])',
    'input:not([disabled])',
    'select:not([disabled])',
    'textarea:not([disabled])',
    '[tabindex]:not([tabindex="-1"])',
  ].join(',');
  return Array.from(container.querySelectorAll<HTMLElement>(selector))
    .filter((element) => element.getClientRects().length > 0);
}
