import { type FormEvent, useCallback, useEffect, useMemo, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { Button, InlineAlert, TextInput } from '../../shared/ui';
import {
  getInventoryBalances,
  getStockMovements,
  postInventoryAdjustment,
} from './inventoryApi';
import type { InventoryBalance, StockMovement } from './inventoryTypes';
import { asApiError, localDate, requestKey } from './InventoryPurchasePage';
import type { InventoryTabProps } from './InventoryPurchasePage';

interface AdjustmentLineDraft {
  productId: string;
  quantityDelta: number;
  unitCost: string;
  notes: string;
}

const emptyAdjustmentLine: AdjustmentLineDraft = {
  productId: '',
  quantityDelta: 0,
  unitCost: '',
  notes: '',
};

export function StockTab({ branch, options, permissions, token, onStockChanged }: InventoryTabProps & {
  onStockChanged: () => void;
}) {
  const { t, locale } = useLocale();
  const canAdjust = permissions.has('inventory.adjust') && branch.canAdjust;
  const [balances, setBalances] = useState<InventoryBalance[]>([]);
  const [movements, setMovements] = useState<StockMovement[]>([]);
  const [search, setSearch] = useState('');
  const [lowStockOnly, setLowStockOnly] = useState(false);
  const [showAdjustment, setShowAdjustment] = useState(false);
  const [adjustmentType, setAdjustmentType] = useState('MANUAL_ADJUSTMENT');
  const [adjustmentDate, setAdjustmentDate] = useState(options.todayLocalDate || localDate());
  const [adjustmentReason, setAdjustmentReason] = useState('');
  const [adjustmentLines, setAdjustmentLines] = useState<AdjustmentLineDraft[]>([{ ...emptyAdjustmentLine }]);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ReturnType<typeof asApiError> | null>(null);
  const [notice, setNotice] = useState('');

  const loadStock = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [balanceResult, movementResult] = await Promise.all([
        getInventoryBalances(token, {
          branchId: branch.id,
          search,
          lowStockOnly,
          activeOnly: true,
          pageSize: 200,
        }),
        getStockMovements(token, {
          branchId: branch.id,
          from: localDate(-60),
          to: localDate(1),
          search,
          pageSize: 100,
        }),
      ]);
      setBalances(balanceResult.items);
      setMovements(movementResult.items);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load stock balances')));
    } finally {
      setIsLoading(false);
    }
  }, [branch.id, lowStockOnly, search, t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadStock(), 200);
    return () => window.clearTimeout(timer);
  }, [loadStock]);

  const lowStockCount = useMemo(() => balances.filter((item) => item.isLowStock).length, [balances]);
  const totalValue = useMemo(() => balances.reduce((sum, item) => sum + item.stockValue, 0), [balances]);
  const money = (value: number) => `${branch.currencyCode} ${value.toFixed(branch.currencyDecimalDigits)}`;

  function updateAdjustmentLine(index: number, patch: Partial<AdjustmentLineDraft>) {
    setAdjustmentLines((lines) => lines.map((line, lineIndex) => (
      lineIndex === index ? { ...line, ...patch } : line
    )));
  }

  async function submitAdjustment(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canAdjust || isSaving) return;
    const validLines = adjustmentLines.filter((line) => line.productId && line.quantityDelta !== 0);
    if (validLines.length === 0) {
      setError(asApiError(new Error(), t('Add at least one non-zero adjustment line.')));
      return;
    }
    setIsSaving(true);
    setError(null);
    setNotice('');
    try {
      await postInventoryAdjustment(token, {
        branchId: branch.id,
        localBusinessDate: adjustmentDate,
        transactionType: adjustmentType,
        reason: adjustmentReason.trim(),
        lines: validLines.map((line) => ({
          productId: line.productId,
          quantityDelta: adjustmentType === 'DAMAGE_WASTAGE'
            ? -Math.abs(line.quantityDelta)
            : line.quantityDelta,
          unitCost: line.unitCost === '' ? null : Number(line.unitCost),
          notes: line.notes.trim() || null,
        })),
        idempotencyKey: requestKey('admin-adjustment'),
      });
      setNotice(t('Stock adjustment posted.'));
      setAdjustmentReason('');
      setAdjustmentLines([{ ...emptyAdjustmentLine }]);
      setShowAdjustment(false);
      await loadStock();
      onStockChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to post stock adjustment')));
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <div className="inventory-workspace">
      <div className="inventory-metrics">
        <article><small>{t('Tracked products')}</small><strong>{balances.length}</strong></article>
        <article><small>{t('Low-stock items')}</small><strong>{lowStockCount}</strong></article>
        <article><small>{t('Stock value')}</small><strong>{money(totalValue)}</strong></article>
        <article><small>{t('Recent movements')}</small><strong>{movements.length}</strong></article>
      </div>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <section className="inventory-panel">
        <div className="inventory-panel__header">
          <div><span className="eyebrow">{t('Live branch projection')}</span><h2>{t('Stock balances')}</h2></div>
          {canAdjust && <Button onClick={() => setShowAdjustment((value) => !value)} variant="secondary">{t(showAdjustment ? 'Close adjustment' : 'Post adjustment')}</Button>}
        </div>
        <div className="inventory-filter-row">
          <TextInput
            aria-label={t('Search stock')}
            onChange={(event) => setSearch(event.target.value)}
            placeholder={t('Search product code, name or barcode')}
            value={search}
          />
          <label className="inventory-check"><input checked={lowStockOnly} onChange={(event) => setLowStockOnly(event.target.checked)} type="checkbox" />{t('Low stock only')}</label>
        </div>

        {showAdjustment && canAdjust && (
          <form className="inventory-adjustment" onSubmit={submitAdjustment}>
            <div className="inventory-form-grid">
              <label>{t('Adjustment type')}<select value={adjustmentType} onChange={(event) => setAdjustmentType(event.target.value)}><option value="MANUAL_ADJUSTMENT">{t('Manual adjustment')}</option><option value="DAMAGE_WASTAGE">{t('Damage / wastage')}</option></select></label>
              <label>{t('Business date')}<input required type="date" value={adjustmentDate} onChange={(event) => setAdjustmentDate(event.target.value)} /></label>
              <label className="inventory-span-2">{t('Reason')}<input required value={adjustmentReason} onChange={(event) => setAdjustmentReason(event.target.value)} /></label>
            </div>
            <div className="inventory-line-editor">
              {adjustmentLines.map((line, index) => (
                <div className="inventory-line-row" key={`${index}-${line.productId}`}>
                  <label>{t('Product')}<select required value={line.productId} onChange={(event) => updateAdjustmentLine(index, { productId: event.target.value })}><option value="">{t('Select product')}</option>{options.products.filter((product) => product.trackStock).map((product) => <option key={product.id} value={product.id}>{locale === 'ar' ? product.nameArabic : product.nameEnglish} · {product.code}</option>)}</select></label>
                  <label>{t('Quantity change')}<input required step="0.0001" type="number" value={line.quantityDelta} onChange={(event) => updateAdjustmentLine(index, { quantityDelta: Number(event.target.value) })} /></label>
                  <label>{t('Unit cost')}<input min="0" step="0.0001" type="number" value={line.unitCost} onChange={(event) => updateAdjustmentLine(index, { unitCost: event.target.value })} /></label>
                  <label>{t('Notes')}<input value={line.notes} onChange={(event) => updateAdjustmentLine(index, { notes: event.target.value })} /></label>
                  <button aria-label={t('Remove line')} disabled={adjustmentLines.length === 1} onClick={() => setAdjustmentLines((lines) => lines.filter((_, lineIndex) => lineIndex !== index))} type="button">×</button>
                </div>
              ))}
            </div>
            <div className="inventory-form-actions">
              <Button onClick={() => setAdjustmentLines((lines) => [...lines, { ...emptyAdjustmentLine }])} type="button" variant="ghost">{t('Add line')}</Button>
              <Button disabled={isSaving} type="submit">{t(isSaving ? 'Posting…' : 'Post adjustment')}</Button>
            </div>
          </form>
        )}

        <div className="inventory-table-wrap">
          <table className="inventory-table">
            <thead><tr><th>{t('Product')}</th><th>{t('On hand')}</th><th>{t('Reserved')}</th><th>{t('Available')}</th><th>{t('Reorder level')}</th><th>{t('Average cost')}</th><th>{t('Stock value')}</th></tr></thead>
            <tbody>
              {balances.map((item) => (
                <tr className={item.isLowStock ? 'is-warning' : ''} key={item.productId}>
                  <td><strong>{locale === 'ar' ? item.productNameArabic : item.productNameEnglish}</strong><small>{item.productCode} · {item.primaryBarcode || t('No barcode')}</small></td>
                  <td>{item.quantityOnHand} {item.unitOfMeasure}</td>
                  <td>{item.quantityReserved}</td>
                  <td>{item.availableQuantity}</td>
                  <td>{item.reorderLevel}</td>
                  <td>{money(item.averageUnitCost)}</td>
                  <td>{money(item.stockValue)}{item.isLowStock && <span className="inventory-low-stock">{t('Low')}</span>}</td>
                </tr>
              ))}
              {!isLoading && balances.length === 0 && <tr><td colSpan={7}>{t('No stock records match the current filters.')}</td></tr>}
            </tbody>
          </table>
        </div>
      </section>

      <section className="inventory-panel">
        <div className="inventory-panel__header"><div><span className="eyebrow">{t('Append-only ledger')}</span><h2>{t('Recent stock movements')}</h2></div></div>
        <div className="inventory-table-wrap">
          <table className="inventory-table">
            <thead><tr><th>{t('Transaction')}</th><th>{t('Product')}</th><th>{t('Change')}</th><th>{t('Before → After')}</th><th>{t('Cost')}</th><th>{t('Occurred')}</th></tr></thead>
            <tbody>
              {movements.map((item) => (
                <tr key={item.id}>
                  <td><strong>{item.transactionNumber}</strong><small>{t(item.transactionType.replaceAll('_', ' '))}</small></td>
                  <td><strong>{item.productName}</strong><small>{item.productCode}</small></td>
                  <td className={item.quantityDelta > 0 ? 'is-positive' : 'is-negative'}>{item.quantityDelta > 0 ? '+' : ''}{item.quantityDelta}</td>
                  <td>{item.quantityBefore} → {item.quantityAfter}</td>
                  <td>{money(item.unitCost)}</td>
                  <td>{new Date(item.occurredAtUtc).toLocaleString()}</td>
                </tr>
              ))}
              {!isLoading && movements.length === 0 && <tr><td colSpan={6}>{t('No stock movements found.')}</td></tr>}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
