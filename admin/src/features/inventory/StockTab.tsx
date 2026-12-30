import { formatTimestamp } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import { type FormEvent, useCallback, useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import {
  FilterBar,
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  MetricCard,
  MetricGrid,
  SaveBar,
  StatusBadge,
} from '../../shared/AdminSystem';
import { InlineAlert, TextInput, InputControl, ActionButton, SelectInput } from '../../shared/ui';
import { getInventoryBalances, getStockMovements, postInventoryAdjustment } from './inventoryApi';
import type { InventoryBalance, StockMovement } from './inventoryTypes';
import { asApiError, localDate, requestKey } from './InventoryPurchasePage';
import type { InventoryTabProps } from './InventoryPurchasePage';

interface AdjustmentLineDraft {
  productId: number;
  quantityDelta: number;
  unitCost: string;
  notes: string;
}

const emptyAdjustmentLine: AdjustmentLineDraft = {
  productId: 0,
  quantityDelta: 0,
  unitCost: '',
  notes: '',
};

export function StockTab({
  branch,
  options,
  permissions,
  token,
  onStockChanged,
}: InventoryTabProps & {
  onStockChanged: () => void;
}) {
  const { t, locale } = useLocale();
  const canAdjust = permissions.has('inventory.adjust') && branch.canAdjust;
  const [balances, setBalances] = useState<InventoryBalance[]>([]);
  const [movements, setMovements] = useState<StockMovement[]>([]);
  const [balanceCount, setBalanceCount] = useState(0);
  const [lowStockCount, setLowStockCount] = useState(0);
  const [totalValue, setTotalValue] = useState(0);
  const [movementCount, setMovementCount] = useState(0);
  const [search, setSearch] = useState('');
  const [lowStockOnly, setLowStockOnly] = useState(false);
  const [showAdjustment, setShowAdjustment] = useState(false);
  const [adjustmentType, setAdjustmentType] = useState('MANUAL_ADJUSTMENT');
  const [adjustmentDate, setAdjustmentDate] = useState(options.todayLocalDate || localDate());
  const [adjustmentReason, setAdjustmentReason] = useState('');
  const [adjustmentLines, setAdjustmentLines] = useState<AdjustmentLineDraft[]>([
    { ...emptyAdjustmentLine },
  ]);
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
      setBalanceCount(balanceResult.totalCount);
      setLowStockCount(balanceResult.lowStockCount);
      setTotalValue(balanceResult.stockValue);
      setMovementCount(movementResult.totalCount);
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

  const money = (value: number) =>
    `${branch.currencyCode} ${value.toFixed(branch.currencyDecimalDigits)}`;

  function updateAdjustmentLine(index: number, patch: Partial<AdjustmentLineDraft>) {
    setAdjustmentLines((lines) =>
      lines.map((line, lineIndex) => (lineIndex === index ? { ...line, ...patch } : line)),
    );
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
          quantityDelta:
            adjustmentType === 'DAMAGE_WASTAGE'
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
      <MetricGrid>
        <MetricCard label={t('Tracked products')} value={balanceCount} />
        <MetricCard
          label={t('Low-stock items')}
          value={lowStockCount}
          tone={lowStockCount > 0 ? 'warning' : 'neutral'}
        />
        <MetricCard label={t('Stock value')} value={money(totalValue)} />
        <MetricCard label={t('Recent movements')} value={movementCount} />
      </MetricGrid>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <FilterBar summary={`${balanceCount} ${t('products')}`}>
        <TextInput
          aria-label={t('Search stock')}
          onChange={(event) => setSearch(event.target.value)}
          placeholder={t('Search product code, name or barcode')}
          value={search}
        />
        <label className="inventory-check">
          <InputControl
            checked={lowStockOnly}
            onChange={(event) => setLowStockOnly(event.target.checked)}
            type="checkbox"
          />
          {t('Low stock only')}
        </label>
        {canAdjust && (
          <ActionButton onClick={() => setShowAdjustment((value) => !value)} variant="secondary">
            {t(showAdjustment ? 'Close adjustment' : 'Post adjustment')}
          </ActionButton>
        )}
      </FilterBar>

      {showAdjustment && canAdjust && (
        <form onSubmit={submitAdjustment}>
          <FormCard
            title={t('Post stock adjustment')}
            description={t('Create an audited stock correction for this branch.')}
          >
            <div className="inventory-form-grid">
              <label>
                {t('Adjustment type')}
                <SelectInput
                  value={adjustmentType}
                  onChange={(event) => setAdjustmentType(event.target.value)}
                >
                  <option value="MANUAL_ADJUSTMENT">{t('Manual adjustment')}</option>
                  <option value="DAMAGE_WASTAGE">{t('Damage / wastage')}</option>
                </SelectInput>
              </label>
              <label>
                {t('Business date')}
                <DateInput
                  required
                  type="date"
                  value={adjustmentDate}
                  onChange={(isoDate) => setAdjustmentDate(isoDate)}
                />
              </label>
              <label className="inventory-span-2">
                {t('Reason')}
                <InputControl
                  required
                  value={adjustmentReason}
                  onChange={(event) => setAdjustmentReason(event.target.value)}
                />
              </label>
            </div>
            <div className="inventory-line-editor">
              {adjustmentLines.map((line, index) => (
                <div className="inventory-line-row" key={`${index}-${line.productId}`}>
                  <label>
                    {t('Product')}
                    <SelectInput
                      required
                      value={line.productId || ''}
                      onChange={(event) =>
                        updateAdjustmentLine(index, { productId: Number(event.target.value) })
                      }
                    >
                      <option value="">{t('Select product')}</option>
                      {options.products
                        .filter((product) => product.trackStock)
                        .map((product) => (
                          <option key={product.id} value={product.id}>
                            {locale === 'ar' ? product.nameArabic : product.nameEnglish} ·{' '}
                            {product.code}
                          </option>
                        ))}
                    </SelectInput>
                  </label>
                  <label>
                    {t('Quantity change')}
                    <InputControl
                      required
                      step="0.0001"
                      type="number"
                      value={line.quantityDelta}
                      onChange={(event) =>
                        updateAdjustmentLine(index, { quantityDelta: Number(event.target.value) })
                      }
                    />
                  </label>
                  <label>
                    {t('Unit cost')}
                    <InputControl
                      min="0"
                      step="0.0001"
                      type="number"
                      value={line.unitCost}
                      onChange={(event) =>
                        updateAdjustmentLine(index, { unitCost: event.target.value })
                      }
                    />
                  </label>
                  <label>
                    {t('Notes')}
                    <InputControl
                      value={line.notes}
                      onChange={(event) =>
                        updateAdjustmentLine(index, { notes: event.target.value })
                      }
                    />
                  </label>
                  <ActionButton
                    aria-label={t('Remove line')}
                    disabled={adjustmentLines.length === 1}
                    onClick={() =>
                      setAdjustmentLines((lines) =>
                        lines.filter((_, lineIndex) => lineIndex !== index),
                      )
                    }
                    type="button"
                  >
                    ×
                  </ActionButton>
                </div>
              ))}
            </div>
            <div className="inventory-form-actions">
              <ActionButton
                onClick={() =>
                  setAdjustmentLines((lines) => [...lines, { ...emptyAdjustmentLine }])
                }
                type="button"
                variant="ghost"
              >
                {t('Add line')}
              </ActionButton>
            </div>
          </FormCard>
          <SaveBar
            message={t('Post this adjustment to the append-only stock ledger.')}
            primaryAction={
              <ActionButton disabled={isSaving} type="submit">
                {t(isSaving ? 'Posting…' : 'Post adjustment')}
              </ActionButton>
            }
            secondaryActions={
              <ActionButton
                onClick={() => setShowAdjustment(false)}
                type="button"
                variant="secondary"
              >
                {t('Cancel')}
              </ActionButton>
            }
          />
        </form>
      )}

      <IndexTable
        ariaLabel={t('Stock balances')}
        columns="minmax(240px, 1.4fr) 110px 100px 110px 110px 120px 140px"
        empty={
          isLoading
            ? t('Loading inventory workspace…')
            : t('No stock records match the current filters.')
        }
        headers={[
          t('Product'),
          t('On hand'),
          t('Reserved'),
          t('Available'),
          t('Reorder level'),
          t('Average cost'),
          t('Stock value'),
        ]}
      >
        {balances.map((item) => (
          <IndexRow className={item.isLowStock ? 'is-warning' : ''} key={item.productId}>
            <IndexCell>
              <strong>{locale === 'ar' ? item.productNameArabic : item.productNameEnglish}</strong>
              <small>
                {item.productCode} · {item.primaryBarcode || t('No barcode')}
              </small>
            </IndexCell>
            <IndexCell className="is-numeric">
              {item.quantityOnHand} {item.unitOfMeasure}
            </IndexCell>
            <IndexCell className="is-numeric">{item.quantityReserved}</IndexCell>
            <IndexCell className="is-numeric">{item.availableQuantity}</IndexCell>
            <IndexCell className="is-numeric">{item.reorderLevel}</IndexCell>
            <IndexCell className="is-numeric">{money(item.averageUnitCost)}</IndexCell>
            <IndexCell className="is-numeric">
              <strong>{money(item.stockValue)}</strong>
              {item.isLowStock && <StatusBadge tone="warning">{t('Low')}</StatusBadge>}
            </IndexCell>
          </IndexRow>
        ))}
      </IndexTable>

      <IndexTable
        ariaLabel={t('Recent stock movements')}
        columns="minmax(190px, 1fr) minmax(200px, 1fr) 100px 130px 120px 180px"
        empty={isLoading ? t('Loading inventory workspace…') : t('No stock movements found.')}
        headers={[
          t('Transaction'),
          t('Product'),
          t('Change'),
          t('Before → After'),
          t('Cost'),
          t('Occurred'),
        ]}
      >
        {movements.map((item) => (
          <IndexRow key={item.id}>
            <IndexCell>
              <strong>{item.transactionNumber}</strong>
              <small>{t(item.transactionType.replaceAll('_', ' '))}</small>
              {/* Ledger reason bhi dikhate hain taaki adjustment ka audit context operator ko visible rahe. */}
              {item.reason && <small>{item.reason}</small>}
            </IndexCell>
            <IndexCell>
              <strong>{item.productName}</strong>
              <small>{item.productCode}</small>
            </IndexCell>
            <IndexCell
              className={`is-numeric ${item.quantityDelta > 0 ? 'is-positive' : 'is-negative'}`}
            >
              {item.quantityDelta > 0 ? '+' : ''}
              {item.quantityDelta}
            </IndexCell>
            <IndexCell className="is-numeric">
              {item.quantityBefore} → {item.quantityAfter}
            </IndexCell>
            <IndexCell className="is-numeric">{money(item.unitCost)}</IndexCell>
            <IndexCell>{formatTimestamp(item.occurredAtUtc)}</IndexCell>
          </IndexRow>
        ))}
      </IndexTable>
    </div>
  );
}
