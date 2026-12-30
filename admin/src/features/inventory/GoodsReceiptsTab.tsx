import { formatDate } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import { type FormEvent, useCallback, useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import {
  FilterBar,
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
  StatusBadge,
} from '../../shared/AdminSystem';
import {
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
  TextAreaInput,
} from '../../shared/ui';
import { revealEditor } from '../../shared/revealEditor';
import {
  createGoodsReceipt,
  getGoodsReceipt,
  getGoodsReceipts,
  getPurchaseOrder,
  getPurchaseOrders,
  postGoodsReceipt,
  updateGoodsReceipt,
  voidGoodsReceipt,
} from './inventoryApi';
import type {
  GoodsReceiptDetails,
  GoodsReceiptSummary,
  PurchaseOrderDetails,
  PurchaseOrderSummary,
  SaveGoodsReceiptPayload,
} from './inventoryTypes';
import { asApiError, requestKey, shiftBusinessDate } from './InventoryPurchasePage';
import type { InventoryTabProps } from './InventoryPurchasePage';

interface ReceiptLineDraft {
  purchaseOrderLineId: number;
  productCode: string;
  productName: string;
  remainingQuantity: number;
  acceptedQuantity: number;
  rejectedQuantity: number;
  unitCost: number;
  taxAmount: number;
  rejectionReason: string;
  notes: string;
}

interface ReceiptDraft {
  id: number | null;
  purchaseOrderId: number | null;
  localReceiptDate: string;
  supplierInvoiceNumber: string;
  supplierInvoiceDate: string;
  notes: string;
  lines: ReceiptLineDraft[];
  idempotencyKey: string;
  versionNumber: number;
}

function emptyReceipt(today: string): ReceiptDraft {
  return {
    id: null,
    purchaseOrderId: null,
    localReceiptDate: today,
    supplierInvoiceNumber: '',
    supplierInvoiceDate: '',
    notes: '',
    lines: [],
    idempotencyKey: requestKey('admin-grn'),
    versionNumber: 0,
  };
}

export function GoodsReceiptsTab({
  branch,
  permissions,
  token,
  options,
  onReceiptChanged,
}: InventoryTabProps & {
  onReceiptChanged: () => void;
}) {
  const { t, locale } = useLocale();
  const canReceive = permissions.has('purchase.receive') && branch.canReceivePurchases;
  const [items, setItems] = useState<GoodsReceiptSummary[]>([]);
  const [openOrders, setOpenOrders] = useState<PurchaseOrderSummary[]>([]);
  const [selected, setSelected] = useState<GoodsReceiptDetails | null>(null);
  const [draft, setDraft] = useState<ReceiptDraft>(() => emptyReceipt(options.todayLocalDate));
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ReturnType<typeof asApiError> | null>(null);
  const [notice, setNotice] = useState('');

  const loadList = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [receiptPage, approvedPage, partialPage] = await Promise.all([
        getGoodsReceipts(token, {
          branchId: branch.id,
          from: shiftBusinessDate(options.todayLocalDate, -365),
          to: options.todayLocalDate,
          status,
          search,
          pageSize: 200,
        }),
        getPurchaseOrders(token, {
          branchId: branch.id,
          from: shiftBusinessDate(options.todayLocalDate, -365),
          to: options.todayLocalDate,
          status: 'APPROVED',
          pageSize: 200,
        }),
        getPurchaseOrders(token, {
          branchId: branch.id,
          from: shiftBusinessDate(options.todayLocalDate, -365),
          to: options.todayLocalDate,
          status: 'PARTIALLY_RECEIVED',
          pageSize: 200,
        }),
      ]);
      setItems(receiptPage.items);
      setOpenOrders(
        [...approvedPage.items, ...partialPage.items].sort((left, right) =>
          right.localOrderDate.localeCompare(left.localOrderDate),
        ),
      );
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load goods receipts')));
    } finally {
      setIsLoading(false);
    }
  }, [branch.id, options.todayLocalDate, search, status, t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 200);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  async function selectReceipt(id: number) {
    if (isSaving) return;
    setError(null);
    try {
      const result = await getGoodsReceipt(token, id);
      const order = await getPurchaseOrder(token, result.purchaseOrderId);
      setSelected(result);
      revealEditor('goods-receipt-editor-workspace');
      setDraft(toDraft(result, order, locale));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load goods receipt')));
    }
  }

  async function selectPurchaseOrder(purchaseOrderId: number | null) {
    if (isSaving) return;
    if (!purchaseOrderId) {
      setDraft(emptyReceipt(options.todayLocalDate));
      return;
    }
    setError(null);
    try {
      const order = await getPurchaseOrder(token, purchaseOrderId);
      setSelected(null);
      setDraft((current) => ({
        ...emptyReceipt(options.todayLocalDate),
        idempotencyKey: current.id ? requestKey('admin-grn') : current.idempotencyKey,
        purchaseOrderId: order.id,
        lines: order.lines
          .filter((line) => line.remainingQuantity > 0)
          .map((line) => ({
            purchaseOrderLineId: line.id,
            productCode: line.productCode,
            productName: locale === 'ar' ? line.productNameArabic : line.productNameEnglish,
            remainingQuantity: line.remainingQuantity,
            acceptedQuantity: line.remainingQuantity,
            rejectedQuantity: 0,
            unitCost: line.unitCost,
            taxAmount: 0,
            rejectionReason: '',
            notes: '',
          })),
      }));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load purchase order for receiving')));
    }
  }

  function updateLine(index: number, patch: Partial<ReceiptLineDraft>) {
    if (isSaving) return;
    setDraft((value) => ({
      ...value,
      lines: value.lines.map((line, lineIndex) =>
        lineIndex === index ? { ...line, ...patch } : line,
      ),
    }));
  }

  async function submitReceipt(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canReceive || isSaving) return;
    setIsSaving(true);
    setError(null);
    setNotice('');
    const payload: SaveGoodsReceiptPayload = {
      ...(draft.id ? {} : { purchaseOrderId: draft.purchaseOrderId ?? undefined }),
      localReceiptDate: draft.localReceiptDate,
      supplierInvoiceNumber: draft.supplierInvoiceNumber.trim() || null,
      supplierInvoiceDate: draft.supplierInvoiceDate || null,
      notes: draft.notes.trim() || null,
      lines: draft.lines
        .filter((line) => line.acceptedQuantity + line.rejectedQuantity > 0)
        .map((line) => ({
          purchaseOrderLineId: line.purchaseOrderLineId,
          acceptedQuantity: line.acceptedQuantity,
          rejectedQuantity: line.rejectedQuantity,
          unitCost: line.unitCost,
          taxAmount: line.taxAmount,
          rejectionReason: line.rejectionReason.trim() || null,
          notes: line.notes.trim() || null,
        })),
      idempotencyKey: draft.id ? null : draft.idempotencyKey,
      ...(draft.id ? { versionNumber: draft.versionNumber } : {}),
    };
    try {
      const wasUpdate = Boolean(draft.id);
      const result = wasUpdate
        ? await updateGoodsReceipt(token, draft.id ?? 0, payload)
        : await createGoodsReceipt(token, payload);
      const order = await getPurchaseOrder(token, result.purchaseOrderId);
      setSelected(result);
      setDraft(toDraft(result, order, locale));
      setNotice(t(wasUpdate ? 'Goods receipt updated.' : 'Goods receipt created.'));
      await loadList();
      onReceiptChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save goods receipt')));
    } finally {
      setIsSaving(false);
    }
  }

  const hasUnsavedChanges = selected?.status === 'DRAFT' && receiptDraftIsDirty(draft, selected);

  async function postReceipt() {
    if (!selected || selected.status !== 'DRAFT' || isSaving || hasUnsavedChanges) return;
    setIsSaving(true);
    setError(null);
    try {
      const result = await postGoodsReceipt(token, selected);
      const order = await getPurchaseOrder(token, result.purchaseOrderId);
      setSelected(result);
      setDraft(toDraft(result, order, locale));
      setNotice(t('Goods receipt posted and stock updated.'));
      await loadList();
      onReceiptChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to post goods receipt')));
    } finally {
      setIsSaving(false);
    }
  }

  async function voidReceipt() {
    if (!selected || selected.status !== 'POSTED' || isSaving) return;
    const reason = window.prompt(t('Enter the reason for voiding this goods receipt'));
    if (!reason?.trim()) return;
    setIsSaving(true);
    setError(null);
    try {
      const result = await voidGoodsReceipt(token, selected, reason.trim());
      const order = await getPurchaseOrder(token, result.purchaseOrderId);
      setSelected(result);
      setDraft(toDraft(result, order, locale));
      setNotice(t('Goods receipt voided and stock reversed.'));
      await loadList();
      onReceiptChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to void goods receipt')));
    } finally {
      setIsSaving(false);
    }
  }

  function startNewReceipt() {
    if (isSaving) return;
    setSelected(null);
    revealEditor('goods-receipt-editor-workspace');
    setDraft(emptyReceipt(options.todayLocalDate));
    setNotice('');
    setError(null);
  }

  const editable = !selected || selected.status === 'DRAFT';
  const hasAcceptedQuantity = draft.lines.some((line) => line.acceptedQuantity > 0);
  const money = (value: number) =>
    `${branch.currencyCode} ${value.toFixed(branch.currencyDecimalDigits)}`;
  const subtotal = draft.lines.reduce(
    (sum, line) => sum + line.acceptedQuantity * line.unitCost,
    0,
  );
  const tax = draft.lines.reduce((sum, line) => sum + line.taxAmount, 0);

  return (
    <div className="inventory-workspace">
      <FilterBar
        summary={
          isLoading ? t('Loading goods receipts…') : `${items.length} ${t('Goods receipts')}`
        }
      >
        <TextInput
          aria-label={t('Search goods receipts')}
          disabled={isSaving}
          onChange={(event) => setSearch(event.target.value)}
          placeholder={t('Receipt, PO or supplier invoice')}
          value={search}
        />
        <SelectInput
          disabled={isSaving}
          value={status}
          onChange={(event) => setStatus(event.target.value)}
        >
          <option value="">{t('All statuses')}</option>
          <option value="DRAFT">{t('DRAFT')}</option>
          <option value="POSTED">{t('POSTED')}</option>
          <option value="VOIDED">{t('VOIDED')}</option>
        </SelectInput>
        {canReceive && (
          <ActionButton disabled={isSaving} onClick={startNewReceipt} variant="secondary">
            {t('New receipt')}
          </ActionButton>
        )}
      </FilterBar>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <div className="admin-resource-editor purchase-order-resource-editor">
        <IndexTable
          ariaLabel={t('Goods receipts')}
          className="admin-resource-editor__index"
          columns="minmax(220px, 1fr) 90px"
          empty={t('No goods receipts found.')}
          headers={[t('Receipt'), t('Status')]}
        >
          {items.map((item) => (
            <IndexRow
              className={selected?.id === item.id ? 'is-selected' : ''}
              key={item.id}
              onClick={() => {
                if (!isSaving) void selectReceipt(item.id);
              }}
            >
              <IndexCell>
                <strong>{item.receiptNumber || t('Draft receipt')}</strong>
                <small>
                  {item.purchaseOrderNumber || t('Purchase order')} · {item.supplierName}
                </small>
                <small>
                  {formatDate(item.localReceiptDate)} · {money(item.totalAmount)}
                </small>
              </IndexCell>
              <IndexCell>
                <StatusBadge tone={receiptTone(item.status)}>{t(item.status)}</StatusBadge>
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>

        <div className="admin-resource-editor__workspace" id="goods-receipt-editor-workspace">
          {(canReceive || selected) && (
            <form onSubmit={submitReceipt}>
              <FormCard
                title={selected?.receiptNumber || t('Draft goods receipt')}
                description={t(
                  draft.id ? 'Goods receipt details' : 'Receive against purchase order',
                )}
              >
                {selected && (
                  <StatusBadge tone={receiptTone(selected.status)}>
                    {t(selected.status)}
                  </StatusBadge>
                )}
                <div className="inventory-form-grid">
                  <label>
                    {t('Purchase order')}
                    <SelectInput
                      disabled={isSaving || !canReceive || !editable || Boolean(draft.id)}
                      required
                      value={draft.purchaseOrderId ?? ''}
                      onChange={(event) =>
                        void selectPurchaseOrder(
                          event.target.value ? Number(event.target.value) : null,
                        )
                      }
                    >
                      <option value="">{t('Select approved purchase order')}</option>
                      {openOrders.map((order) => (
                        <option key={order.id} value={order.id}>
                          {order.purchaseOrderNumber} · {order.supplierName} ·{' '}
                          {money(order.totalAmount)}
                        </option>
                      ))}
                    </SelectInput>
                  </label>
                  <label>
                    {t('Receipt date')}
                    <DateInput
                      disabled={isSaving || !canReceive || !editable}
                      required
                      type="date"
                      value={draft.localReceiptDate}
                      onChange={(isoDate) =>
                        setDraft((value) => ({ ...value, localReceiptDate: isoDate }))
                      }
                    />
                  </label>
                  <label>
                    {t('Supplier invoice number')}
                    <InputControl
                      disabled={isSaving || !canReceive || !editable}
                      value={draft.supplierInvoiceNumber}
                      onChange={(event) =>
                        setDraft((value) => ({
                          ...value,
                          supplierInvoiceNumber: event.target.value,
                        }))
                      }
                    />
                  </label>
                  <label>
                    {t('Supplier invoice date')}
                    <DateInput
                      disabled={isSaving || !canReceive || !editable}
                      type="date"
                      value={draft.supplierInvoiceDate}
                      onChange={(isoDate) =>
                        setDraft((value) => ({ ...value, supplierInvoiceDate: isoDate }))
                      }
                    />
                  </label>
                  <label className="inventory-span-2">
                    {t('Notes')}
                    <TextAreaInput
                      disabled={isSaving || !canReceive || !editable}
                      value={draft.notes}
                      onChange={(event) =>
                        setDraft((value) => ({ ...value, notes: event.target.value }))
                      }
                    />
                  </label>
                </div>

                <div className="inventory-line-editor">
                  <div className="inventory-line-heading">
                    <h3>{t('Receipt lines')}</h3>
                    <small>
                      {t(
                        'Accepted quantity updates stock; rejected quantity records the supplier discrepancy.',
                      )}
                    </small>
                  </div>
                  {draft.lines.map((line, index) => (
                    <div
                      className="inventory-line-row inventory-line-row--receipt"
                      key={line.purchaseOrderLineId}
                    >
                      <div>
                        <strong>{line.productName}</strong>
                        <small>
                          {line.productCode} · {t('Remaining')} {line.remainingQuantity}
                        </small>
                      </div>
                      <label>
                        {t('Accepted')}
                        <InputControl
                          disabled={isSaving || !canReceive || !editable}
                          min="0"
                          max={Math.max(0, line.remainingQuantity - line.rejectedQuantity)}
                          step="0.0001"
                          type="number"
                          value={line.acceptedQuantity}
                          onChange={(event) =>
                            updateLine(index, { acceptedQuantity: Number(event.target.value) })
                          }
                        />
                      </label>
                      <label>
                        {t('Rejected')}
                        <InputControl
                          disabled={isSaving || !canReceive || !editable}
                          min="0"
                          max={Math.max(0, line.remainingQuantity - line.acceptedQuantity)}
                          step="0.0001"
                          type="number"
                          value={line.rejectedQuantity}
                          onChange={(event) =>
                            updateLine(index, { rejectedQuantity: Number(event.target.value) })
                          }
                        />
                      </label>
                      <label>
                        {t('Unit cost')}
                        <InputControl
                          disabled={isSaving || !canReceive || !editable}
                          min="0"
                          step="0.0001"
                          type="number"
                          value={line.unitCost}
                          onChange={(event) =>
                            updateLine(index, { unitCost: Number(event.target.value) })
                          }
                        />
                      </label>
                      <label>
                        {t('Tax')}
                        <InputControl
                          disabled={isSaving || !canReceive || !editable}
                          min="0"
                          step="0.0001"
                          type="number"
                          value={line.taxAmount}
                          onChange={(event) =>
                            updateLine(index, { taxAmount: Number(event.target.value) })
                          }
                        />
                      </label>
                      <label>
                        {t('Rejection reason')}
                        <InputControl
                          disabled={isSaving || !canReceive || !editable}
                          required={line.rejectedQuantity > 0}
                          value={line.rejectionReason}
                          onChange={(event) =>
                            updateLine(index, { rejectionReason: event.target.value })
                          }
                        />
                      </label>
                    </div>
                  ))}
                  {draft.purchaseOrderId && draft.lines.length === 0 && (
                    <p className="inventory-empty">
                      {t('This purchase order has no remaining quantities to receive.')}
                    </p>
                  )}
                </div>

                <div className="inventory-document-totals">
                  <span>
                    {t('Accepted subtotal')}
                    <strong>{money(subtotal)}</strong>
                  </span>
                  <span>
                    {t('Tax')}
                    <strong>{money(tax)}</strong>
                  </span>
                  <span className="is-grand">
                    {t('Receipt total')}
                    <strong>{money(subtotal + tax)}</strong>
                  </span>
                </div>
              </FormCard>

              {canReceive && editable && (
                <SaveBar
                  message={t('Save the receipt draft before posting stock.')}
                  primaryAction={
                    <ActionButton
                      disabled={isSaving || !draft.purchaseOrderId || draft.lines.length === 0}
                      type="submit"
                    >
                      {t(isSaving ? 'Saving…' : 'Save receipt draft')}
                    </ActionButton>
                  }
                />
              )}
            </form>
          )}

          {selected && canReceive && (
            <FormCard
              title={t('Receipt actions')}
              description={t(
                hasUnsavedChanges
                  ? 'Save receipt changes before posting stock.'
                  : 'Posting updates stock. Voiding creates a reversal.',
              )}
            >
              <div className="inventory-form-actions">
                {selected.status === 'DRAFT' && (
                  <ActionButton
                    disabled={isSaving || !hasAcceptedQuantity || hasUnsavedChanges}
                    onClick={() => void postReceipt()}
                    type="button"
                  >
                    {t('Post and update stock')}
                  </ActionButton>
                )}
                {selected.status === 'POSTED' && (
                  <ActionButton
                    disabled={isSaving}
                    onClick={() => void voidReceipt()}
                    type="button"
                    variant="ghost"
                  >
                    {t('Void and reverse stock')}
                  </ActionButton>
                )}
              </div>
            </FormCard>
          )}
        </div>
      </div>
    </div>
  );
}

function toDraft(
  receipt: GoodsReceiptDetails,
  order: PurchaseOrderDetails,
  locale: string,
): ReceiptDraft {
  return {
    id: receipt.id,
    purchaseOrderId: receipt.purchaseOrderId,
    localReceiptDate: receipt.localReceiptDate,
    supplierInvoiceNumber: receipt.supplierInvoiceNumber ?? '',
    supplierInvoiceDate: receipt.supplierInvoiceDate ?? '',
    notes: receipt.notes ?? '',
    lines: receipt.lines.map((line) => {
      const orderLine = order.lines.find((item) => item.id === line.purchaseOrderLineId);
      const remainingQuantity = orderLine?.remainingQuantity ?? 0;
      return {
        purchaseOrderLineId: line.purchaseOrderLineId,
        productCode: line.productCode,
        productName: locale === 'ar' ? line.productNameArabic : line.productNameEnglish,
        remainingQuantity:
          receipt.status === 'POSTED'
            ? remainingQuantity + line.acceptedQuantity
            : remainingQuantity,
        acceptedQuantity: line.acceptedQuantity,
        rejectedQuantity: line.rejectedQuantity,
        unitCost: line.unitCost,
        taxAmount: line.taxAmount,
        rejectionReason: line.rejectionReason ?? '',
        notes: line.notes ?? '',
      };
    }),
    idempotencyKey: '',
    versionNumber: receipt.versionNumber,
  };
}

function receiptDraftIsDirty(draft: ReceiptDraft, receipt: GoodsReceiptDetails): boolean {
  if (
    draft.localReceiptDate !== receipt.localReceiptDate ||
    normalizeDraftText(draft.supplierInvoiceNumber) !== (receipt.supplierInvoiceNumber ?? '') ||
    (draft.supplierInvoiceDate || '') !== (receipt.supplierInvoiceDate ?? '') ||
    normalizeDraftText(draft.notes) !== (receipt.notes ?? '') ||
    draft.lines.length !== receipt.lines.length
  ) {
    return true;
  }

  const savedLines = new Map(receipt.lines.map((line) => [line.purchaseOrderLineId, line]));
  return draft.lines.some((line) => {
    const saved = savedLines.get(line.purchaseOrderLineId);
    return !saved ||
      line.acceptedQuantity !== saved.acceptedQuantity ||
      line.rejectedQuantity !== saved.rejectedQuantity ||
      line.unitCost !== saved.unitCost ||
      line.taxAmount !== saved.taxAmount ||
      normalizeDraftText(line.rejectionReason) !== (saved.rejectionReason ?? '') ||
      normalizeDraftText(line.notes) !== (saved.notes ?? '');
  });
}

function normalizeDraftText(value: string): string {
  return value.trim();
}

function receiptTone(status: string): 'neutral' | 'success' | 'critical' | 'warning' {
  if (status === 'POSTED') return 'success';
  if (status === 'VOIDED') return 'critical';
  if (status === 'DRAFT') return 'neutral';
  return 'warning';
}
