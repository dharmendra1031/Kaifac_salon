import { type FormEvent, useCallback, useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { Button, InlineAlert, TextInput } from '../../shared/ui';
import {
  changePurchaseOrderStatus,
  createPurchaseOrder,
  getPurchaseOrder,
  getPurchaseOrders,
  updatePurchaseOrder,
  type PurchaseOrderAction,
} from './inventoryApi';
import type {
  PurchaseOrderDetails,
  PurchaseOrderLinePayload,
  PurchaseOrderSummary,
} from './inventoryTypes';
import { asApiError, localDate, requestKey } from './InventoryPurchasePage';
import type { InventoryTabProps } from './InventoryPurchasePage';

interface OrderDraft {
  id: string;
  supplierId: string;
  localOrderDate: string;
  expectedDeliveryDate: string;
  discountAmount: number;
  taxAmount: number;
  notes: string;
  lines: PurchaseOrderLinePayload[];
  idempotencyKey: string;
  versionNumber: number;
}

const emptyLine = (): PurchaseOrderLinePayload => ({
  productId: '',
  orderedQuantity: 1,
  unitCost: 0,
  discountAmount: 0,
  taxAmount: 0,
  notes: null,
});

function emptyDraft(today: string): OrderDraft {
  return {
    id: '',
    supplierId: '',
    localOrderDate: today,
    expectedDeliveryDate: '',
    discountAmount: 0,
    taxAmount: 0,
    notes: '',
    lines: [emptyLine()],
    idempotencyKey: requestKey('admin-po'),
    versionNumber: 0,
  };
}

export function PurchaseOrdersTab({
  branch,
  options,
  permissions,
  token,
  onOrderChanged,
}: InventoryTabProps & { onOrderChanged: () => void }) {
  const { t, locale } = useLocale();
  const canManage = permissions.has('purchase.manage') && branch.canManagePurchases;
  const canApprove = permissions.has('purchase.approve') && branch.canApprovePurchases;
  const [items, setItems] = useState<PurchaseOrderSummary[]>([]);
  const [selected, setSelected] = useState<PurchaseOrderDetails | null>(null);
  const [draft, setDraft] = useState<OrderDraft>(() => emptyDraft(options.todayLocalDate));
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
      const result = await getPurchaseOrders(token, {
        branchId: branch.id,
        from: localDate(-365),
        to: localDate(365),
        status,
        search,
        pageSize: 200,
      });
      setItems(result.items);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load purchase orders')));
    } finally {
      setIsLoading(false);
    }
  }, [branch.id, search, status, t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 200);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  async function selectOrder(id: string) {
    setError(null);
    try {
      const result = await getPurchaseOrder(token, id);
      setSelected(result);
      setDraft(toDraft(result));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load purchase order')));
    }
  }

  function beginNewOrder() {
    setSelected(null);
    setDraft(emptyDraft(options.todayLocalDate));
    setNotice('');
    setError(null);
  }

  function updateLine(index: number, patch: Partial<PurchaseOrderLinePayload>) {
    setDraft((value) => ({
      ...value,
      lines: value.lines.map((line, lineIndex) => lineIndex === index ? { ...line, ...patch } : line),
    }));
  }

  async function submitOrder(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canManage || isSaving) return;
    setIsSaving(true);
    setError(null);
    setNotice('');
    try {
      const payload = {
        branchId: branch.id,
        supplierId: draft.supplierId,
        localOrderDate: draft.localOrderDate,
        expectedDeliveryDate: draft.expectedDeliveryDate || null,
        discountAmount: draft.discountAmount,
        taxAmount: draft.taxAmount,
        notes: draft.notes.trim() || null,
        lines: draft.lines.map((line) => ({ ...line, notes: line.notes?.trim() || null })),
        idempotencyKey: draft.id ? null : draft.idempotencyKey,
        ...(draft.id ? { versionNumber: draft.versionNumber } : {}),
      };
      const wasUpdate = Boolean(draft.id);
      const result = wasUpdate
        ? await updatePurchaseOrder(token, draft.id, payload)
        : await createPurchaseOrder(token, payload);
      setSelected(result);
      setDraft(toDraft(result));
      setNotice(t(wasUpdate ? 'Purchase order updated.' : 'Purchase order created.'));
      await loadList();
      onOrderChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save purchase order')));
    } finally {
      setIsSaving(false);
    }
  }

  async function runAction(action: PurchaseOrderAction) {
    if (!selected || isSaving) return;
    const needsReason = action === 'reject' || action === 'cancel';
    const reason = needsReason ? window.prompt(t('Enter a reason for this action')) : null;
    if (needsReason && !reason?.trim()) return;

    setIsSaving(true);
    setError(null);
    setNotice('');
    try {
      const result = await changePurchaseOrderStatus(token, selected, action, reason?.trim() || null);
      setSelected(result);
      setDraft(toDraft(result));
      setNotice(t('Purchase order status updated.'));
      await loadList();
      onOrderChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to update purchase order status')));
    } finally {
      setIsSaving(false);
    }
  }

  const money = (value: number) => `${branch.currencyCode} ${value.toFixed(branch.currencyDecimalDigits)}`;
  const lineTotal = (line: PurchaseOrderLinePayload) =>
    line.orderedQuantity * line.unitCost - line.discountAmount + line.taxAmount;
  const subtotal = draft.lines.reduce((sum, line) => sum + lineTotal(line), 0);
  const grandTotal = subtotal - draft.discountAmount + draft.taxAmount;
  const editable = !selected || selected.status === 'DRAFT';
  const actions = selected ? orderActions(selected.status, canManage, canApprove) : [];
  const selectedSupplierMissing = Boolean(selected) &&
    !options.suppliers.some((supplier) => supplier.id === selected?.supplierId);
  const purchasableProducts = options.products.filter((product) => product.trackStock);

  return (
    <div className="inventory-workspace purchase-order-workspace">
      <section className="inventory-panel purchase-order-index">
        <header className="inventory-panel__header">
          <div>
            <h2>{t('Purchase orders')}</h2>
            <small>{items.length} {t('orders')}</small>
          </div>
          {canManage && <Button onClick={beginNewOrder}>{t('New order')}</Button>}
        </header>

        <div className="resource-index__toolbar inventory-filter-row">
          <TextInput
            aria-label={t('Search purchase orders')}
            onChange={(event) => setSearch(event.target.value)}
            placeholder={t('Order number or supplier')}
            value={search}
          />
          <select aria-label={t('Status')} value={status} onChange={(event) => setStatus(event.target.value)}>
            <option value="">{t('All statuses')}</option>
            {['DRAFT', 'SUBMITTED', 'APPROVED', 'PARTIALLY_RECEIVED', 'RECEIVED', 'CLOSED', 'REJECTED', 'CANCELLED']
              .map((value) => <option key={value} value={value}>{t(value.replaceAll('_', ' '))}</option>)}
          </select>
        </div>

        {isLoading ? (
          <p className="inventory-loading">{t('Loading purchase orders…')}</p>
        ) : items.length ? (
          <div className="purchase-order-table" role="table" aria-label={t('Purchase orders')}>
            <div className="purchase-order-table__head" role="row">
              <span>{t('Order')}</span>
              <span>{t('Supplier')}</span>
              <span>{t('Date')}</span>
              <span>{t('Total')}</span>
              <span>{t('Status')}</span>
            </div>
            {items.map((item) => (
              <button
                className={`purchase-order-table__row ${selected?.id === item.id ? 'is-selected' : ''}`}
                key={item.id}
                onClick={() => void selectOrder(item.id)}
                role="row"
                type="button"
              >
                <span role="cell"><strong>{item.purchaseOrderNumber || t('Draft order')}</strong><small>{item.lineCount} {t('lines')}</small></span>
                <span role="cell">{item.supplierName}</span>
                <span role="cell">{item.localOrderDate}</span>
                <strong role="cell">{money(item.totalAmount)}</strong>
                <span role="cell" className={`inventory-status status-${item.status.toLowerCase()}`}>{t(item.status.replaceAll('_', ' '))}</span>
              </button>
            ))}
          </div>
        ) : (
          <p className="inventory-empty">{t('No purchase orders found.')}</p>
        )}
      </section>

      <section className="inventory-panel inventory-document-panel">
        <header className="inventory-panel__header shopify-section__header">
          <div>
            <h2>{selected?.purchaseOrderNumber || t('Draft purchase order')}</h2>
            <small>{draft.id ? t('Purchase order details') : t('Create purchase order')}</small>
          </div>
          {selected && <span className={`inventory-status status-${selected.status.toLowerCase()}`}>{t(selected.status.replaceAll('_', ' '))}</span>}
        </header>

        {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
        {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

        {(canManage || selected) && (
          <form className="inventory-form" onSubmit={submitOrder}>
            <div className="inventory-form-grid">
              <label>
                {t('Supplier')}
                <select
                  disabled={!canManage || !editable}
                  required
                  value={draft.supplierId}
                  onChange={(event) => setDraft((value) => ({ ...value, supplierId: event.target.value }))}
                >
                  <option value="">{t('Select supplier')}</option>
                  {selectedSupplierMissing && selected && (
                    <option value={selected.supplierId}>{locale === 'ar' ? selected.supplierNameArabic : selected.supplierNameEnglish} · {selected.supplierCode}</option>
                  )}
                  {options.suppliers.map((supplier) => (
                    <option key={supplier.id} value={supplier.id}>{locale === 'ar' ? supplier.nameArabic : supplier.nameEnglish} · {supplier.code}</option>
                  ))}
                </select>
              </label>
              <label>{t('Order date')}<input disabled={!canManage || !editable} required type="date" value={draft.localOrderDate} onChange={(event) => setDraft((value) => ({ ...value, localOrderDate: event.target.value }))} /></label>
              <label>{t('Expected delivery')}<input disabled={!canManage || !editable} type="date" value={draft.expectedDeliveryDate} onChange={(event) => setDraft((value) => ({ ...value, expectedDeliveryDate: event.target.value }))} /></label>
              <label>{t('Header discount')}<input disabled={!canManage || !editable} min="0" step="0.0001" type="number" value={draft.discountAmount} onChange={(event) => setDraft((value) => ({ ...value, discountAmount: Number(event.target.value) }))} /></label>
              <label>{t('Header tax')}<input disabled={!canManage || !editable} min="0" step="0.0001" type="number" value={draft.taxAmount} onChange={(event) => setDraft((value) => ({ ...value, taxAmount: Number(event.target.value) }))} /></label>
              <label className="inventory-span-2">{t('Notes')}<textarea disabled={!canManage || !editable} value={draft.notes} onChange={(event) => setDraft((value) => ({ ...value, notes: event.target.value }))} /></label>
            </div>

            <div className="inventory-line-editor">
              <div className="inventory-line-heading">
                <h3>{t('Products')}</h3>
                {canManage && editable && (
                  <Button onClick={() => setDraft((value) => ({ ...value, lines: [...value.lines, emptyLine()] }))} type="button" variant="ghost">
                    {t('Add product')}
                  </Button>
                )}
              </div>

              {draft.lines.map((line, index) => {
                const selectedLine = selected?.lines.find((item) => item.productId === line.productId);
                const productMissing = Boolean(line.productId) &&
                  !purchasableProducts.some((product) => product.id === line.productId);

                return (
                  <div className="inventory-line-row inventory-line-row--order" key={`${index}-${line.productId}`}>
                    <label>
                      {t('Product')}
                      <select
                        disabled={!canManage || !editable}
                        required
                        value={line.productId}
                        onChange={(event) => {
                          const product = purchasableProducts.find((item) => item.id === event.target.value);
                          updateLine(index, { productId: event.target.value, unitCost: product?.averageUnitCost ?? 0 });
                        }}
                      >
                        <option value="">{t('Select product')}</option>
                        {productMissing && selectedLine && (
                          <option value={selectedLine.productId}>{locale === 'ar' ? selectedLine.productNameArabic : selectedLine.productNameEnglish} · {selectedLine.productCode}</option>
                        )}
                        {purchasableProducts.map((product) => (
                          <option key={product.id} value={product.id}>{locale === 'ar' ? product.nameArabic : product.nameEnglish} · {product.code}</option>
                        ))}
                      </select>
                    </label>
                    <label>{t('Quantity')}<input disabled={!canManage || !editable} min="0.0001" required step="0.0001" type="number" value={line.orderedQuantity} onChange={(event) => updateLine(index, { orderedQuantity: Number(event.target.value) })} /></label>
                    <label>{t('Unit cost')}<input disabled={!canManage || !editable} min="0" required step="0.0001" type="number" value={line.unitCost} onChange={(event) => updateLine(index, { unitCost: Number(event.target.value) })} /></label>
                    <label>{t('Discount')}<input disabled={!canManage || !editable} min="0" step="0.0001" type="number" value={line.discountAmount} onChange={(event) => updateLine(index, { discountAmount: Number(event.target.value) })} /></label>
                    <label>{t('Tax')}<input disabled={!canManage || !editable} min="0" step="0.0001" type="number" value={line.taxAmount} onChange={(event) => updateLine(index, { taxAmount: Number(event.target.value) })} /></label>
                    <output>{money(lineTotal(line))}</output>
                    {canManage && editable && (
                      <button
                        aria-label={t('Remove line')}
                        disabled={draft.lines.length <= 1}
                        onClick={() => setDraft((value) => ({ ...value, lines: value.lines.filter((_, lineIndex) => lineIndex !== index) }))}
                        type="button"
                      >
                        ×
                      </button>
                    )}
                  </div>
                );
              })}
            </div>

            <div className="inventory-document-totals">
              <span>{t('Lines subtotal')}<strong>{money(subtotal)}</strong></span>
              <span>{t('Header discount')}<strong>-{money(draft.discountAmount)}</strong></span>
              <span>{t('Header tax')}<strong>{money(draft.taxAmount)}</strong></span>
              <span className="is-grand">{t('Grand total')}<strong>{money(grandTotal)}</strong></span>
            </div>

            <div className="inventory-form-actions">
              {canManage && editable && draft.id && <Button disabled={isSaving} onClick={() => { setDraft(toDraft(selected!)); setNotice(''); }} type="button" variant="secondary">{t('Discard')}</Button>}
              {canManage && editable && <Button disabled={isSaving} type="submit">{t(isSaving ? 'Saving…' : 'Save draft')}</Button>}
              {actions.map((action) => (
                <Button
                  disabled={isSaving}
                  key={action}
                  onClick={() => void runAction(action)}
                  type="button"
                  variant={action === 'reject' || action === 'cancel' ? 'ghost' : 'secondary'}
                >
                  {t(actionLabel(action))}
                </Button>
              ))}
            </div>
          </form>
        )}

        {selected?.statusHistory.length ? (
          <div className="inventory-history">
            <h3>{t('Lifecycle history')}</h3>
            {selected.statusHistory.map((entry) => (
              <div key={entry.id}>
                <span>{t(entry.toStatus.replaceAll('_', ' '))}</span>
                <small>{new Date(entry.changedAtUtc).toLocaleString()} {entry.reason ? `· ${entry.reason}` : ''}</small>
              </div>
            ))}
          </div>
        ) : null}
      </section>
    </div>
  );
}

function toDraft(item: PurchaseOrderDetails): OrderDraft {
  return {
    id: item.id,
    supplierId: item.supplierId,
    localOrderDate: item.localOrderDate,
    expectedDeliveryDate: item.expectedDeliveryDate ?? '',
    discountAmount: item.discountAmount,
    taxAmount: item.taxAmount,
    notes: item.notes ?? '',
    lines: item.lines.map((line) => ({
      productId: line.productId,
      orderedQuantity: line.orderedQuantity,
      unitCost: line.unitCost,
      discountAmount: line.discountAmount,
      taxAmount: line.taxAmount,
      notes: line.notes,
    })),
    idempotencyKey: '',
    versionNumber: item.versionNumber,
  };
}

function orderActions(status: string, canManage: boolean, canApprove: boolean): PurchaseOrderAction[] {
  if (status === 'DRAFT' && canManage) return ['submit', 'cancel'];
  if (status === 'SUBMITTED') return [
    ...(canApprove ? ['approve', 'reject'] as PurchaseOrderAction[] : []),
    ...(canManage ? ['cancel'] as PurchaseOrderAction[] : []),
  ];
  if (status === 'APPROVED' && canManage) return ['cancel'];
  if (status === 'RECEIVED' && canManage) return ['close'];
  return [];
}

function actionLabel(action: PurchaseOrderAction): string {
  return ({
    submit: 'Submit for approval',
    approve: 'Approve',
    reject: 'Reject',
    cancel: 'Cancel order',
    close: 'Close order',
  })[action];
}
