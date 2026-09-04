import { useEffect, useMemo, useRef, useState } from 'react';
import type { PosLocale } from '../../core/locale';
import type { PosInvoice, PosSession, PosWorkspace } from '../../core/types';
import {
  getInvoice,
  getInvoices,
  getInvoiceWorkspace,
  returnInvoice,
  voidInvoice,
} from './invoiceApi';
import type { InvoiceActionMode, InvoiceCopy, PosInvoicePage } from './invoiceTypes';
import {
  allocateRefunds,
  createKey,
  errorMessage,
  formatMoney,
  roundCurrency,
  safeNumber,
  shiftDate,
} from './invoiceUtils';

export function useInvoiceHistory({
  copy,
  locale,
  session,
}: {
  copy: InvoiceCopy;
  locale: PosLocale;
  session: PosSession;
}) {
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
  const [actionMode, setActionMode] = useState<InvoiceActionMode>(null);
  const [reason, setReason] = useState('');
  const [refundReference, setRefundReference] = useState('');
  const [returnQuantities, setReturnQuantities] = useState<Record<string, string>>({});
  const [returnDispositions, setReturnDispositions] = useState<Record<string, string>>({});

  const actionModeRef = useRef<InvoiceActionMode>(null);
  const isProcessingRef = useRef(false);
  const listRequestSequence = useRef(0);
  const detailRequestSequence = useRef(0);
  const refundIdempotencyKeyRef = useRef<string | null>(null);
  const voidIdempotencyKeyRef = useRef<string | null>(null);

  useEffect(
    () => () => {
      listRequestSequence.current += 1;
      detailRequestSequence.current += 1;
    },
    [],
  );

  useEffect(() => {
    if (isOpen) return;
    listRequestSequence.current += 1;
    detailRequestSequence.current += 1;
    setIsLoadingList(false);
    setIsLoadingDetail(false);
  }, [isOpen]);

  useEffect(() => {
    const controller = new AbortController();
    void getInvoiceWorkspace(branchId, session.accessToken, controller.signal)
      .then((result) => {
        setWorkspace(result);
        setFromDate(shiftDate(result.branch.todayLocalDate, -30));
        setToDate(result.branch.todayLocalDate);
      })
      .catch((caught: unknown) => {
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

  const canRefund = Boolean(
    workspace?.branch.canRefund && session.user.permissions.includes('pos.refund'),
  );
  const canVoid = Boolean(
    workspace?.branch.canVoid && session.user.permissions.includes('pos.void'),
  );

  const selectedRefundTotal = useMemo(() => {
    if (!selectedInvoice) return 0;
    const digits = selectedInvoice.totals.currencyDecimalDigits;
    return roundCurrency(
      selectedInvoice.lines.reduce((total, line) => {
        if (!line.id || line.quantity <= 0 || line.returnableQuantity <= 0) return total;
        const quantity = safeNumber(returnQuantities[line.id]);
        if (quantity <= 0) return total;
        const amount =
          quantity === line.returnableQuantity
            ? line.returnableAmount
            : (line.totalAmount * quantity) / line.quantity;
        return total + amount;
      }, 0),
      digits,
    );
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
      const result = await getInvoices(
        {
          branchId,
          from: fromDate,
          page: nextPage,
          search,
          to: toDate,
        },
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
      setSelectedInvoice((current) =>
        current && !result.items.some((item) => item.id === current.invoice.id) ? null : current,
      );
    } catch (caught: unknown) {
      if (listRequestSequence.current === requestId) {
        setInvoicePage(null);
        setError(errorMessage(caught, copy.loadFailed));
      }
    } finally {
      if (listRequestSequence.current === requestId) setIsLoadingList(false);
    }
  }

  async function loadInvoice(invoiceId: number): Promise<boolean> {
    const requestId = ++detailRequestSequence.current;
    setIsLoadingDetail(true);
    setError(null);
    setNotice(null);
    setActionMode(null);
    clearOperationKeys();
    try {
      const result = await getInvoice(invoiceId, session.accessToken);
      if (detailRequestSequence.current !== requestId) return false;
      setSelectedInvoice(result);
      resetActionForm(result);
      return true;
    } catch (caught: unknown) {
      if (detailRequestSequence.current === requestId) {
        setSelectedInvoice(null);
        setError(errorMessage(caught, copy.detailFailed));
      }
      return false;
    } finally {
      if (detailRequestSequence.current === requestId) setIsLoadingDetail(false);
    }
  }

  function resetActionForm(invoice = selectedInvoice) {
    setReason('');
    setRefundReference('');
    setReturnQuantities({});
    setReturnDispositions(
      Object.fromEntries(
        (invoice?.lines ?? [])
          .filter((line) => line.id)
          .map((line) => [line.id!, 'NO_STOCK_EFFECT']),
      ),
    );
  }

  function startAction(mode: Exclude<InvoiceActionMode, null>) {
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

  function mutateRefundAmountDraft(change: () => void) {
    clearCurrentOperationKey();
    // Non-cash provider reference ek specific refund amount ko prove karta hai.
    // Amount/allocation badle to purana reference reuse nahi hona chahiye.
    setRefundReference('');
    change();
  }

  function selectAllReturnLines() {
    if (!selectedInvoice) return;
    mutateRefundAmountDraft(() =>
      setReturnQuantities(
        Object.fromEntries(
          selectedInvoice.lines
            .filter((line) => line.id && line.returnableQuantity > 0)
            .map((line) => [line.id!, String(line.returnableQuantity)]),
        ),
      ),
    );
  }

  function validateReturn(): string | null {
    if (!selectedInvoice) return copy.refundUnavailable;
    if (!canRefund) return copy.noPermission;
    if (selectedInvoice.invoice.status.toUpperCase() !== 'POSTED') return copy.postedOnly;
    if (!reason.trim()) return copy.reasonRequired;

    const selectedLines = selectedInvoice.lines.filter(
      (line) => line.id && safeNumber(returnQuantities[line.id]) > 0,
    );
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

    const refundAmount = formatMoney(
      selectedRefundTotal,
      selectedInvoice.totals.currencyCode,
      locale,
    );
    if (
      !window.confirm(
        `${copy.submitRefund}: ${refundAmount} · ${copy.invoice} ${selectedInvoice.invoice.invoiceNumber}?`,
      )
    )
      return;

    isProcessingRef.current = true;
    setIsProcessing(true);
    setError(null);
    setNotice(null);
    const idempotencyKey = refundIdempotencyKeyRef.current ?? createKey('return');
    refundIdempotencyKeyRef.current = idempotencyKey;
    try {
      const refunds = allocateRefunds(selectedInvoice, selectedRefundTotal, refundReference, copy);
      const lines = selectedInvoice.lines.flatMap((line) => {
        if (!line.id) return [];
        const quantity = safeNumber(returnQuantities[line.id]);
        if (quantity <= 0) return [];
        const disposition =
          line.type === 'PRODUCT'
            ? (returnDispositions[line.id] ?? 'NO_STOCK_EFFECT')
            : 'NO_STOCK_EFFECT';
        return [
          {
            invoiceLineId: line.id,
            quantity,
            restockQuantity: disposition === 'RESTOCK' ? quantity : 0,
            disposition,
            reason: reason.trim(),
          },
        ];
      });
      const result = await returnInvoice(
        {
          invoiceId: selectedInvoice.invoice.id,
          reason: reason.trim(),
          lines,
          refunds,
          idempotencyKey,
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
    if (
      selectedInvoice.invoice.refundedAmount > 0 ||
      selectedInvoice.totals.grandTotalAmount <= 0
    ) {
      return copy.voidUnavailable;
    }
    if (!reason.trim()) return copy.reasonRequired;
    try {
      allocateRefunds(
        selectedInvoice,
        selectedInvoice.totals.grandTotalAmount,
        refundReference,
        copy,
      );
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
    const idempotencyKey = voidIdempotencyKeyRef.current ?? createKey('void');
    voidIdempotencyKeyRef.current = idempotencyKey;
    try {
      const refunds = allocateRefunds(
        selectedInvoice,
        selectedInvoice.totals.grandTotalAmount,
        refundReference,
        copy,
      );
      const result = await voidInvoice(
        selectedInvoice.invoice.id,
        {
          versionNumber: selectedInvoice.invoice.versionNumber,
          reason: reason.trim(),
          refunds,
          idempotencyKey,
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

  return {
    actionMode,
    branchId,
    canRefund,
    canVoid,
    cancelAction,
    error,
    fromDate,
    invoicePage,
    isLoadingDetail,
    isLoadingList,
    isOpen,
    isProcessing,
    loadInvoice,
    loadInvoices,
    notice,
    openHistory,
    page,
    reason,
    refundReference,
    returnDispositions,
    returnQuantities,
    search,
    selectedInvoice,
    selectedRefundTotal,
    selectAllReturnLines,
    setFromDate,
    setIsOpen,
    setPage,
    setReason: (value: string) => mutateFinancialDraft(() => setReason(value)),
    setRefundReference: (value: string) => mutateFinancialDraft(() => setRefundReference(value)),
    setReturnDisposition: (lineId: number, value: string) =>
      mutateFinancialDraft(() =>
        setReturnDispositions((current) => ({ ...current, [lineId]: value })),
      ),
    setReturnQuantity: (lineId: number, value: string) =>
      mutateRefundAmountDraft(() =>
        setReturnQuantities((current) => ({ ...current, [lineId]: value })),
      ),
    setSearch,
    setToDate,
    startAction,
    submitRefund,
    submitVoid,
    toDate,
    workspace,
    clearReturnSelection: () => mutateRefundAmountDraft(() => setReturnQuantities({})),
  };
}
