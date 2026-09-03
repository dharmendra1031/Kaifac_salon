import { type FormEvent, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import {
  FilterBar,
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
} from '../../shared/AdminSystem';
import { InlineAlert, TextInput, InputControl, ActionButton } from '../../shared/ui';
import { renderCode128Svg } from './barcodeSvg';
import { getBarcodeLabels } from './inventoryApi';
import type { BarcodeLabel } from './inventoryTypes';
import { asApiError } from './InventoryPurchasePage';
import type { InventoryTabProps } from './InventoryPurchasePage';

const htmlEscapes: Readonly<Record<string, string>> = {
  '&': '&amp;',
  '<': '&lt;',
  '>': '&gt;',
  "'": '&#39;',
  '"': '&quot;',
};

export function BarcodeLabelsTab({
  branch,
  options,
  token,
}: Omit<InventoryTabProps, 'permissions'>) {
  const { t, locale } = useLocale();
  const [search, setSearch] = useState('');
  const [selectedIds, setSelectedIds] = useState<number[]>([]);
  const [copies, setCopies] = useState(1);
  const [usePrimary, setUsePrimary] = useState(true);
  const [labels, setLabels] = useState<BarcodeLabel[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<ReturnType<typeof asApiError> | null>(null);

  const filteredProducts = options.products.filter((product) => {
    const term = search.trim().toLocaleLowerCase();
    if (!term) return true;
    return (
      product.code.toLocaleLowerCase().includes(term) ||
      product.nameEnglish.toLocaleLowerCase().includes(term) ||
      product.nameArabic.toLocaleLowerCase().includes(term) ||
      Boolean(product.primaryBarcode?.toLocaleLowerCase().includes(term))
    );
  });

  function toggleProduct(productId: number) {
    setSelectedIds((ids) =>
      ids.includes(productId) ? ids.filter((id) => id !== productId) : [...ids, productId],
    );
  }

  async function createPreview(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (selectedIds.length === 0 || isLoading) return;
    setIsLoading(true);
    setError(null);
    try {
      const result = await getBarcodeLabels(token, {
        branchId: branch.id,
        productIds: selectedIds,
        copiesPerProduct: copies,
        usePrimaryBarcode: usePrimary,
      });
      result.forEach((label) => renderCode128Svg(label.barcode));
      setLabels(result);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to prepare barcode labels')));
    } finally {
      setIsLoading(false);
    }
  }

  function printLabels() {
    if (labels.length === 0) return;
    let cards: string;
    try {
      cards = labels
        .flatMap((label) =>
          Array.from(
            { length: label.copies },
            () => `
        <article class="label">
          <strong>${escapeHtml(locale === 'ar' ? label.productNameArabic : label.productNameEnglish)}</strong>
          <small>${escapeHtml(label.productCode)} - ${escapeHtml(label.branchName)}</small>
          <div class="barcode">${renderCode128Svg(label.barcode, 62)}</div>
          <small class="barcode-text">${escapeHtml(label.barcode)}</small>
          <small>${escapeHtml(label.barcodeType)} - ${escapeHtml(label.currencyCode)} ${label.price.toFixed(branch.currencyDecimalDigits)}</small>
        </article>`,
          ),
        )
        .join('');
    } catch (renderError) {
      setError(asApiError(renderError, t('Unable to render one or more barcode values.')));
      return;
    }

    const windowRef = window.open('', '_blank', 'width=980,height=760');
    if (!windowRef) {
      setError(asApiError(new Error(), t('Allow pop-ups to print barcode labels.')));
      return;
    }
    const salonName = document.documentElement.dataset.salonName?.trim() || 'Salon';
    const printTitle = `${salonName} ${t('Barcode labels')}`;
    windowRef.opener = null;
    windowRef.document
      .write(`<!doctype html><html><head><meta charset="utf-8"><title>${escapeHtml(printTitle)}</title><style>
      *{box-sizing:border-box}body{font-family:Arial,sans-serif;margin:0;padding:12mm;color:#303030}.sheet{display:grid;grid-template-columns:repeat(3,1fr);gap:4mm}.label{height:42mm;border:1px solid #d5d5d5;border-radius:3mm;padding:3mm;display:flex;flex-direction:column;align-items:center;justify-content:center;text-align:center;break-inside:avoid}.label strong{font-size:11px}.label small{font-size:8px;color:#616161}.barcode{height:17mm;margin:2mm 0 1mm;width:100%}.barcode svg{display:block;height:100%;width:100%}.barcode-text{color:#303030!important;font-family:monospace;letter-spacing:1px}@media print{body{padding:0}.label{border-color:#111}}</style></head><body><main class="sheet">${cards}</main><script>window.onload=()=>window.print();</script></body></html>`);
    windowRef.document.close();
  }

  return (
    <div className="inventory-workspace inventory-label-layout">
      <FilterBar summary={`${selectedIds.length} ${t('selected')}`}>
        <TextInput
          aria-label={t('Search products')}
          onChange={(event) => setSearch(event.target.value)}
          placeholder={t('Search product or barcode')}
          value={search}
        />
      </FilterBar>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}

      <div className="admin-split-grid">
        <form onSubmit={createPreview}>
          <FormCard
            title={t('Select products')}
            description={t('Choose products and label options for this branch.')}
          >
            <IndexTable
              ariaLabel={t('Products')}
              columns="42px minmax(220px, 1fr) 130px"
              empty={t('No products match the search.')}
              headers={['', t('Product'), t('Price')]}
            >
              {filteredProducts.map((product) => (
                <IndexRow
                  className={selectedIds.includes(product.id) ? 'is-selected' : ''}
                  key={product.id}
                  onClick={() => toggleProduct(product.id)}
                >
                  <IndexCell className="is-centered">
                    <InputControl
                      aria-label={`${t('Select product')} ${product.code}`}
                      checked={selectedIds.includes(product.id)}
                      onChange={() => toggleProduct(product.id)}
                      onClick={(event) => event.stopPropagation()}
                      type="checkbox"
                    />
                  </IndexCell>
                  <IndexCell>
                    <strong>{locale === 'ar' ? product.nameArabic : product.nameEnglish}</strong>
                    <small>
                      {product.code} - {product.primaryBarcode || t('No primary barcode')}
                    </small>
                  </IndexCell>
                  <IndexCell className="is-numeric">
                    {branch.currencyCode}{' '}
                    {(product.branchPrice ?? product.retailPrice).toFixed(
                      branch.currencyDecimalDigits,
                    )}
                  </IndexCell>
                </IndexRow>
              ))}
            </IndexTable>

            <div className="inventory-form-grid">
              <label>
                {t('Copies per product')}
                <InputControl
                  max={100}
                  min={1}
                  onChange={(event) => setCopies(Number(event.target.value))}
                  required
                  type="number"
                  value={copies}
                />
              </label>
              <label className="inventory-check">
                <InputControl
                  checked={usePrimary}
                  onChange={(event) => setUsePrimary(event.target.checked)}
                  type="checkbox"
                />
                {t('Require primary barcode')}
              </label>
            </div>
          </FormCard>
          <SaveBar
            message={t('Generate a printable preview for the selected products.')}
            primaryAction={
              <ActionButton disabled={isLoading || selectedIds.length === 0} type="submit">
                {t(isLoading ? 'Preparing...' : 'Create label preview')}
              </ActionButton>
            }
          />
        </form>

        <FormCard
          title={t('Barcode labels')}
          description={t(
            'The preview shows up to six copies per product. Printing includes every requested copy.',
          )}
        >
          {labels.length > 0 && (
            <div className="inventory-form-actions">
              <ActionButton onClick={printLabels} variant="secondary">
                {t('Print labels')}
              </ActionButton>
            </div>
          )}
          <div className="inventory-label-preview">
            {labels.flatMap((label) =>
              Array.from({ length: Math.min(label.copies, 6) }, (_, index) => (
                <article key={`${label.productId}-${index}`}>
                  <strong>
                    {locale === 'ar' ? label.productNameArabic : label.productNameEnglish}
                  </strong>
                  <small>
                    {label.productCode} - {label.branchName}
                  </small>
                  <span
                    className="inventory-barcode-svg"
                    dangerouslySetInnerHTML={{ __html: renderCode128Svg(label.barcode) }}
                  />
                  <small className="inventory-barcode-text">{label.barcode}</small>
                  <small>
                    {label.barcodeType} - {label.currencyCode}{' '}
                    {label.price.toFixed(branch.currencyDecimalDigits)}
                  </small>
                </article>
              )),
            )}
            {labels.length === 0 && (
              <p className="inventory-empty">
                {t('Select products and create a preview before printing.')}
              </p>
            )}
          </div>
        </FormCard>
      </div>
    </div>
  );
}

function escapeHtml(value: string): string {
  return value.replace(/[&<>'"]/g, (character) => htmlEscapes[character] ?? character);
}
