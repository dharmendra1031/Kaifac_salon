import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { ApiError, apiRequest } from '../../core/apiClient';
import { usePosLocale } from '../../core/locale';
import type {
  PosInvoice,
  PosInvoiceSummary,
  PosPaymentMethod,
  PosSaleLineResult,
  PosSession,
  PosWorkspace,
} from '../../core/types';
import { PosCheckout } from '../checkout/PosCheckout';

type PosInvoicePage = {
  items: PosInvoiceSummary[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};

type RefundRow = {
  parentPaymentId: string;
  salonPaymentMethodId: string;
  amount: number;
  externalReference: string | null;
  maskedDisplayData: null;
};

type ActionMode = 'refund' | 'void' | null;

type PhaseFourCopy = { [K in keyof typeof phaseFourCopy.en]: string };

const phaseFourCopy = {
  en: {
    invoices: 'Invoices',
    invoiceHistory: 'Invoice history',
    close: 'Close',
    search: 'Search invoice or customer',
    from: 'From',
    to: 'To',
    refresh: 'Refresh',
    loading: 'Loading invoices…',
    noInvoices: 'No invoices found.',
    invoice: 'Invoice',
    customer: 'Customer',
    date: 'Date',
    status: 'Status',
    settlement: 'Settlement',
    total: 'Total',
    refunded: 'Refunded',
    previous: 'Previous',
    next: 'Next',
    page: 'Page',
    selectInvoice: 'Select an invoice to view details.',
    receipt: 'Receipt',
    reprint: 'Reprint receipt',
    payments: 'Payments',
    items: 'Items',
    subtotal: 'Subtotal',
    discount: 'Discount',
    tax: 'Tax',
    refund: 'Return / refund',
    voidInvoice: 'Void invoice',
    reason: 'Reason',
    refundReference: 'Refund reference',
    refundReferenceHint: 'Required when any original payment was non-cash.',
    returnQuantity: 'Return quantity',
    disposition: 'Stock action',
    noStockEffect: 'No stock effect',
    restock: 'Restock',
    damaged: 'Damaged',
    selectAll: 'Return all items',
    clearSelection: 'Clear selection',
    calculatedRefund: 'Calculated refund',
    submitRefund: 'Complete refund',
    confirmVoid: 'Confirm void',
    cancel: 'Cancel',
    processing: 'Processing…',
    reasonRequired: 'Reason is required.',
    lineRequired: 'Select at least one item to return.',
    invalidQuantity: 'Return quantity is invalid.',
    fullReturnRequired: 'Memberships and packages must be returned in full.',
    referenceRequired: 'Refund reference is required for non-cash refunds.',
    paymentMethodUnavailable: 'A historical payment method is not available for refund.',
    priorRefundUnsupported: 'Further partial returns are not available on this screen after an earlier refund.',
    refundUnavailable: 'This invoice cannot be refunded.',
    voidUnavailable: 'This invoice cannot be voided.',
    refundSuccess: 'Refund completed.',
    voidSuccess: 'Invoice voided.',
    loadFailed: 'Unable to load invoices.',
    detailFailed: 'Unable to load invoice details.',
    refundFailed: 'Unable to complete the refund.',
    voidFailed: 'Unable to void the invoice.',
    postedOnly: 'Only posted invoices are eligible.',
    noPermission: 'This account does not have permission for this action.',
    originalPayment: 'Original payment',
    changeReturned: 'Change returned',
  },
  ar: {
    invoices: 'الفواتير',
    invoiceHistory: 'سجل الفواتير',
    close: 'إغلاق',
    search: 'ابحث عن فاتورة أو عميل',
    from: 'من',
    to: 'إلى',
    refresh: 'تحديث',
    loading: 'جارٍ تحميل الفواتير…',
    noInvoices: 'لا توجد فواتير.',
    invoice: 'الفاتورة',
    customer: 'العميل',
    date: 'التاريخ',
    status: 'الحالة',
    settlement: 'التسوية',
    total: 'الإجمالي',
    refunded: 'المبلغ المسترد',
    previous: 'السابق',
    next: 'التالي',
    page: 'الصفحة',
    selectInvoice: 'اختر فاتورة لعرض التفاصيل.',
    receipt: 'الإيصال',
    reprint: 'إعادة طباعة الإيصال',
    payments: 'المدفوعات',
    items: 'العناصر',
    subtotal: 'المجموع الفرعي',
    discount: 'الخصم',
    tax: 'الضريبة',
    refund: 'إرجاع / استرداد',
    voidInvoice: 'إلغاء الفاتورة',
    reason: 'السبب',
    refundReference: 'مرجع الاسترداد',
    refundReferenceHint: 'مطلوب إذا كانت أي دفعة أصلية غير نقدية.',
    returnQuantity: 'كمية الإرجاع',
    disposition: 'إجراء المخزون',
    noStockEffect: 'بدون تأثير على المخزون',
    restock: 'إعادة للمخزون',
    damaged: 'تالف',
    selectAll: 'إرجاع جميع العناصر',
    clearSelection: 'مسح التحديد',
    calculatedRefund: 'الاسترداد المحسوب',
    submitRefund: 'إتمام الاسترداد',
    confirmVoid: 'تأكيد الإلغاء',
    cancel: 'إلغاء',
    processing: 'جارٍ التنفيذ…',
    reasonRequired: 'السبب مطلوب.',
    lineRequired: 'اختر عنصراً واحداً على الأقل للإرجاع.',
    invalidQuantity: 'كمية الإرجاع غير صالحة.',
    fullReturnRequired: 'يجب إرجاع العضويات والباقات بالكامل.',
    referenceRequired: 'مرجع الاسترداد مطلوب للمدفوعات غير النقدية.',
    paymentMethodUnavailable: 'طريقة الدفع التاريخية غير متاحة للاسترداد.',
    priorRefundUnsupported: 'الإرجاعات الجزئية الإضافية غير متاحة على هذه الشاشة بعد استرداد سابق.',
    refundUnavailable: 'لا يمكن استرداد هذه الفاتورة.',
    voidUnavailable: 'لا يمكن إلغاء هذه الفاتورة.',
    refundSuccess: 'تم الاسترداد.',
    voidSuccess: 'تم إلغاء الفاتورة.',
    loadFailed: 'تعذّر تحميل الفواتير.',
    detailFailed: 'تعذّر تحميل تفاصيل الفاتورة.',
    refundFailed: 'تعذّر إتمام الاسترداد.',
    voidFailed: 'تعذّر إلغاء الفاتورة.',
    postedOnly: 'الفواتير المرحلة فقط مؤهلة.',
    noPermission: 'لا يملك هذا الحساب صلاحية هذا الإجراء.',
    originalPayment: 'الدفعة الأصلية',
    changeReturned: 'الباقي المعاد',
  },
} as const;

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
  const copy: PhaseFourCopy = phaseFourCopy[locale];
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
    setIsOpen(false);
    setInvoicePage(null);
    setSelectedInvoice(null);
    setActionMode(null);
    setPage(1);
    setSearch('');
    setError(null);
    setNotice(null);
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
          setActionMode(null);
          setReason('');
          setRefundReference('');
          setReturnQuantities({});
          setReturnDispositions({});
          setError(null);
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
      if (!line.id || line.quantity <= 0) return total;
      const quantity = safeNumber(returnQuantities[line.id]);
      if (quantity <= 0) return total;
      return total + (line.totalAmount * quantity / line.quantity);
    }, 0), digits);
  }, [returnQuantities, selectedInvoice]);

  function openHistory() {
    setIsOpen(true);
    setNotice(null);
    setError(null);
  }

  async function loadInvoices(nextPage: number) {
    if (!fromDate || !toDate) return;
    setIsLoadingList(true);
    setError(null);
    try {
      const query = new URLSearchParams({
        branchId,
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
      setInvoicePage(result);
      setPage(result.page);
      if (selectedInvoice && !result.items.some((item) => item.id === selectedInvoice.invoice.id)) {
        setSelectedInvoice(null);
      }
    } catch (caught: unknown) {
      setInvoicePage(null);
      setError(errorMessage(caught, copy.loadFailed));
    } finally {
      setIsLoadingList(false);
    }
  }

  async function loadInvoice(invoiceId: string) {
    setIsLoadingDetail(true);
    setError(null);
    setNotice(null);
    setActionMode(null);
    try {
      const result = await apiRequest<PosInvoice>(
        `/api/pos/invoices/${encodeURIComponent(invoiceId)}`,
        {},
        session.accessToken,
      );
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
      setSelectedInvoice(null);
      setError(errorMessage(caught, copy.detailFailed));
    } finally {
      setIsLoadingDetail(false);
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
    resetActionForm();
    setError(null);
    setNotice(null);
  }

  function selectAllReturnLines() {
    if (!selectedInvoice) return;
    setReturnQuantities(Object.fromEntries(
      selectedInvoice.lines.filter((line) => line.id).map((line) => [line.id!, String(line.quantity)]),
    ));
  }

  function validateReturn(): string | null {
    if (!selectedInvoice) return copy.refundUnavailable;
    if (!canRefund) return copy.noPermission;
    if (selectedInvoice.invoice.status.toUpperCase() !== 'POSTED') return copy.postedOnly;
    if (selectedInvoice.invoice.refundedAmount > 0) return copy.priorRefundUnsupported;
    if (!reason.trim()) return copy.reasonRequired;

    const selectedLines = selectedInvoice.lines.filter((line) =>
      line.id && safeNumber(returnQuantities[line.id]) > 0);
    if (selectedLines.length === 0) return copy.lineRequired;

    for (const line of selectedLines) {
      const quantity = safeNumber(returnQuantities[line.id!]);
      if (quantity <= 0 || quantity > line.quantity) return copy.invalidQuantity;
      if ((line.type === 'MEMBERSHIP' || line.type === 'PACKAGE') && quantity !== line.quantity) {
        return copy.fullReturnRequired;
      }
    }

    if (selectedRefundTotal <= 0) return copy.invalidQuantity;
    try {
      allocateRefunds(selectedInvoice, selectedRefundTotal, refundReference);
    } catch (caught: unknown) {
      return caught instanceof Error ? caught.message : copy.refundFailed;
    }
    return null;
  }

  async function submitRefund() {
    if (!selectedInvoice) return;
    const validation = validateReturn();
    if (validation) {
      setError(validation);
      return;
    }

    setIsProcessing(true);
    setError(null);
    setNotice(null);
    try {
      const refunds = allocateRefunds(selectedInvoice, selectedRefundTotal, refundReference);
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
            idempotencyKey: createKey('return'),
          }),
        },
        session.accessToken,
      );
      setSelectedInvoice(result);
      setActionMode(null);
      resetActionForm(result);
      setNotice(copy.refundSuccess);
      await loadInvoices(page);
    } catch (caught: unknown) {
      setError(errorMessage(caught, copy.refundFailed));
    } finally {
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
      allocateRefunds(selectedInvoice, selectedInvoice.totals.grandTotalAmount, refundReference);
    } catch (caught: unknown) {
      return caught instanceof Error ? caught.message : copy.voidFailed;
    }
    return null;
  }

  async function submitVoid() {
    if (!selectedInvoice) return;
    const validation = validateVoid();
    if (validation) {
      setError(validation);
      return;
    }
    if (!window.confirm(`${copy.voidInvoice}: ${selectedInvoice.invoice.invoiceNumber}?`)) return;

    setIsProcessing(true);
    setError(null);
    setNotice(null);
    try {
      const refunds = allocateRefunds(
        selectedInvoice,
        selectedInvoice.totals.grandTotalAmount,
        refundReference,
      );
      const result = await apiRequest<PosInvoice>(
        `/api/pos/invoices/${encodeURIComponent(selectedInvoice.invoice.id)}/void`,
        {
          method: 'POST',
          body: JSON.stringify({
            versionNumber: selectedInvoice.invoice.versionNumber,
            reason: reason.trim(),
            refunds,
            idempotencyKey: createKey('void'),
          }),
        },
        session.accessToken,
      );
      setSelectedInvoice(result);
      setActionMode(null);
      resetActionForm(result);
      setNotice(copy.voidSuccess);
      await loadInvoices(page);
    } catch (caught: unknown) {
      setError(errorMessage(caught, copy.voidFailed));
    } finally {
      setIsProcessing(false);
    }
  }

  function allocateRefunds(invoice: PosInvoice, amount: number, reference: string): RefundRow[] {
    if (!workspace) throw new Error(copy.paymentMethodUnavailable);
    const digits = invoice.totals.currencyDecimalDigits;
    let remaining = roundCurrency(amount, digits);
    const rows: RefundRow[] = [];

    for (const payment of invoice.payments) {
      if (remaining <= 0) break;
      const method = findPaymentMethod(workspace.paymentMethods, payment.methodCode);
      if (!method) throw new Error(copy.paymentMethodUnavailable);
      const rowAmount = roundCurrency(Math.min(remaining, payment.amount), digits);
      if (rowAmount <= 0) continue;
      if (!method.isCash && !reference.trim()) throw new Error(copy.referenceRequired);
      rows.push({
        parentPaymentId: payment.id,
        salonPaymentMethodId: method.salonPaymentMethodId,
        amount: rowAmount,
        externalReference: method.isCash ? null : reference.trim(),
        maskedDisplayData: null,
      });
      remaining = roundCurrency(remaining - rowAmount, digits);
    }

    if (remaining !== 0) throw new Error(copy.paymentMethodUnavailable);
    return rows;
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
          <path d="M9 8h6M9 12h6M9 16h3" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="1.8" />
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
                ) : !selectedInvoice ? (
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
                    reason={reason}
                    refundReference={refundReference}
                    returnDispositions={returnDispositions}
                    returnQuantities={returnQuantities}
                    selectedRefundTotal={selectedRefundTotal}
                    onCancelAction={() => { setActionMode(null); resetActionForm(); setError(null); }}
                    onClearSelection={() => setReturnQuantities({})}
                    onPrint={() => window.print()}
                    onReasonChange={setReason}
                    onRefund={() => void submitRefund()}
                    onRefundReferenceChange={setRefundReference}
                    onReturnDispositionChange={(lineId, disposition) => setReturnDispositions((current) => ({ ...current, [lineId]: disposition }))}
                    onReturnQuantityChange={(lineId, quantity) => setReturnQuantities((current) => ({ ...current, [lineId]: quantity }))}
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
  invoice,
  isProcessing,
  locale,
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
  invoice: PosInvoice;
  isProcessing: boolean;
  locale: 'en' | 'ar';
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
  onReturnDispositionChange: (lineId: string, value: string) => void;
  onReturnQuantityChange: (lineId: string, value: string) => void;
  onSelectAll: () => void;
  onStartAction: (mode: Exclude<ActionMode, null>) => void;
  onVoid: () => void;
}) {
  const currency = invoice.totals.currencyCode;
  const posted = invoice.invoice.status.toUpperCase() === 'POSTED';
  const fresh = invoice.invoice.refundedAmount === 0;
  const refundEligible = posted && fresh && invoice.totals.grandTotalAmount > 0;
  const voidEligible = refundEligible;

  return (
    <div className="phase-four-detail-inner">
      <article className="phase-four-print-receipt">
        <header className="phase-four-receipt-header">
          <div><small>{copy.receipt}</small><h2>{invoice.invoice.invoiceNumber}</h2></div>
          <div><span>{invoice.invoice.localBusinessDate}</span><strong>{invoice.invoice.customerDisplayName}</strong></div>
        </header>

        <div className="phase-four-summary-grid">
          <div><small>{copy.status}</small><strong>{invoice.invoice.status}</strong></div>
          <div><small>{copy.settlement}</small><strong>{invoice.invoice.settlementStatus}</strong></div>
          <div><small>{copy.total}</small><strong>{formatMoney(invoice.totals.grandTotalAmount, currency, locale)}</strong></div>
          <div><small>{copy.refunded}</small><strong>{formatMoney(invoice.invoice.refundedAmount, currency, locale)}</strong></div>
        </div>

        <section className="phase-four-receipt-section">
          <h3>{copy.items}</h3>
          {invoice.lines.map((line) => (
            <div className="phase-four-receipt-line" key={line.id ?? `${line.type}-${line.itemId}`}>
              <span><strong>{locale === 'ar' ? line.nameArabic : line.nameEnglish}</strong><small>{line.quantity} × {formatMoney(line.unitPrice, currency, locale)}</small></span>
              <strong>{formatMoney(line.totalAmount, currency, locale)}</strong>
            </div>
          ))}
        </section>

        <section className="phase-four-receipt-section">
          <h3>{copy.payments}</h3>
          {invoice.payments.map((payment) => (
            <div className="phase-four-receipt-line" key={payment.id}>
              <span><strong>{payment.methodName}</strong><small>{payment.paymentNumber}</small></span>
              <strong>{formatMoney(payment.amount, currency, locale)}</strong>
            </div>
          ))}
        </section>

        <dl className="phase-four-totals">
          <div><dt>{copy.subtotal}</dt><dd>{formatMoney(invoice.totals.grossAmount, currency, locale)}</dd></div>
          <div><dt>{copy.discount}</dt><dd>{formatMoney(invoice.totals.discountAmount, currency, locale)}</dd></div>
          <div><dt>{copy.tax}</dt><dd>{formatMoney(invoice.totals.taxAmount, currency, locale)}</dd></div>
          <div><dt>{copy.total}</dt><dd>{formatMoney(invoice.totals.grandTotalAmount, currency, locale)}</dd></div>
        </dl>
      </article>

      <div className="phase-four-actions no-print">
        <button className="button-secondary" onClick={onPrint} type="button">{copy.reprint}</button>
        <button disabled={!canRefund || !refundEligible} onClick={() => onStartAction('refund')} type="button">{copy.refund}</button>
        <button className="phase-four-danger" disabled={!canVoid || !voidEligible} onClick={() => onStartAction('void')} type="button">{copy.voidInvoice}</button>
      </div>

      {!actionMode && (!fresh || !posted) && (
        <p className="phase-four-action-hint no-print">{!posted ? copy.postedOnly : copy.priorRefundUnsupported}</p>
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
  locale: 'en' | 'ar';
  quantity: string;
  onDispositionChange: (value: string) => void;
  onQuantityChange: (value: string) => void;
}) {
  return (
    <article className="phase-four-return-line">
      <div><strong>{locale === 'ar' ? line.nameArabic : line.nameEnglish}</strong><small>{line.code} · {formatMoney(line.totalAmount, currency, locale)}</small></div>
      <label><span>{copy.returnQuantity}</span><input min="0" max={line.quantity} step="1" type="number" value={quantity} onChange={(event) => onQuantityChange(event.target.value)} /></label>
      {line.type === 'PRODUCT' ? (
        <label><span>{copy.disposition}</span><select value={disposition} onChange={(event) => onDispositionChange(event.target.value)}><option value="NO_STOCK_EFFECT">{copy.noStockEffect}</option><option value="RESTOCK">{copy.restock}</option><option value="DAMAGED">{copy.damaged}</option></select></label>
      ) : <small>{copy.noStockEffect}</small>}
    </article>
  );
}

function findPaymentMethod(methods: PosPaymentMethod[], code: string): PosPaymentMethod | null {
  const normalized = code.trim().toUpperCase();
  return methods.find((method) => method.code.trim().toUpperCase() === normalized) ?? null;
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

function formatMoney(value: number, currency: string, locale: 'en' | 'ar'): string {
  try {
    return new Intl.NumberFormat(locale === 'ar' ? 'ar' : 'en-NZ', {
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
