import { type FormEvent, useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { PageHeader } from '../../shared/PageHeader';
import { Button, InlineAlert, TextInput } from '../../shared/ui';
import {
  changeProductBarcodeStatus,
  changeProductStatus,
  createProduct,
  createProductBarcode,
  getProduct,
  getProductOptions,
  getProducts,
  saveBranchProductSetting,
  updateProduct,
  updateProductBarcode,
} from './productsApi';
import type {
  BranchProductSetting,
  ProductBarcode,
  ProductDetails,
  ProductOptions,
  ProductSummary,
  SaveBarcodePayload,
  SaveBranchProductSettingPayload,
  SaveProductPayload,
} from './productTypes';
import '../employees/employees.css';
import './products.css';

interface ProductDraft {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  descriptionEnglish: string;
  descriptionArabic: string;
  brand: string;
  unitOfMeasure: string;
  costPrice: number;
  retailPrice: number;
  displayOrder: number;
  trackStock: boolean;
  versionNumber: number;
}

interface BarcodeDraft {
  id: string;
  barcode: string;
  barcodeType: string;
  isPrimary: boolean;
  versionNumber: number;
}

interface BranchSettingDraft {
  branchId: string;
  overridePrice: string;
  reorderLevel: number;
  isAvailableForSale: boolean;
  isActive: boolean;
  versionNumber?: number;
}

const emptyProduct: ProductDraft = {
  id: '', code: '', nameEnglish: '', nameArabic: '', descriptionEnglish: '', descriptionArabic: '',
  brand: '', unitOfMeasure: 'PCS', costPrice: 0, retailPrice: 0, displayOrder: 0, trackStock: true, versionNumber: 0,
};
const emptyBarcode: BarcodeDraft = { id: '', barcode: '', barcodeType: 'EAN13', isPrimary: true, versionNumber: 0 };
const emptyBranchSetting: BranchSettingDraft = { branchId: '', overridePrice: '', reorderLevel: 0, isAvailableForSale: true, isActive: true };

export function ProductsPage() {
  const { session } = useAuth();
  const { t, locale } = useLocale();
  const token = session?.accessToken;
  const canManage = session?.user.permissions.includes('products.manage') ?? false;
  const [options, setOptions] = useState<ProductOptions | null>(null);
  const [products, setProducts] = useState<ProductSummary[]>([]);
  const [selected, setSelected] = useState<ProductDetails | null>(null);
  const [productDraft, setProductDraft] = useState<ProductDraft>(emptyProduct);
  const [barcodeDraft, setBarcodeDraft] = useState<BarcodeDraft>(emptyBarcode);
  const [branchDraft, setBranchDraft] = useState<BranchSettingDraft>(emptyBranchSetting);
  const [branchId, setBranchId] = useState('');
  const [search, setSearch] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');
  const requestSequence = useRef(0);

  const loadList = useCallback(async () => {
    if (!token) return;
    const requestId = ++requestSequence.current;
    setIsLoading(true);
    setError(null);
    try {
      const result = await getProducts(token, { branchId, includeInactive, search });
      if (requestSequence.current === requestId) setProducts(result);
    } catch (requestError) {
      if (requestSequence.current === requestId) setError(asApiError(requestError, t('Unable to load products')));
    } finally {
      if (requestSequence.current === requestId) setIsLoading(false);
    }
  }, [branchId, includeInactive, search, t, token]);

  useEffect(() => {
    if (!token) return;
    let mounted = true;
    getProductOptions(token)
      .then((result) => mounted && setOptions(result))
      .catch((requestError) => mounted && setError(asApiError(requestError, t('Unable to load product options'))));
    return () => { mounted = false; };
  }, [t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 250);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  const loadSelected = useCallback(async (productId: string) => {
    if (!token) return;
    setError(null);
    try {
      const result = await getProduct(token, productId);
      setSelected(result);
      setProductDraft(toProductDraft(result));
      setBarcodeDraft(emptyBarcode);
      setBranchDraft(emptyBranchSetting);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load product details')));
    }
  }, [t, token]);

  async function refreshSelected(productId = selected?.id) {
    if (!productId) return;
    await loadSelected(productId);
    await loadList();
  }

  function startNewProduct() {
    setSelected(null);
    setProductDraft(emptyProduct);
    setBarcodeDraft(emptyBarcode);
    setBranchDraft(emptyBranchSetting);
    setNotice('');
    setError(null);
  }

  function discardProductChanges() {
    setProductDraft(selected ? toProductDraft(selected) : emptyProduct);
    setNotice('');
    setError(null);
  }

  async function submitProduct(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || isSaving) return;
    const payload: SaveProductPayload = {
      code: productDraft.code.trim(),
      nameEnglish: productDraft.nameEnglish.trim(),
      nameArabic: productDraft.nameArabic.trim(),
      descriptionEnglish: productDraft.descriptionEnglish.trim() || null,
      descriptionArabic: productDraft.descriptionArabic.trim() || null,
      brand: productDraft.brand.trim() || null,
      unitOfMeasure: productDraft.unitOfMeasure.trim(),
      costPrice: productDraft.costPrice,
      retailPrice: productDraft.retailPrice,
      displayOrder: productDraft.displayOrder,
      trackStock: productDraft.trackStock,
      ...(productDraft.id ? { versionNumber: productDraft.versionNumber } : {}),
    };
    setIsSaving(true);
    setError(null);
    setNotice('');
    try {
      const saved = productDraft.id
        ? await updateProduct(token, productDraft.id, payload)
        : await createProduct(token, payload);
      setSelected(saved);
      setProductDraft(toProductDraft(saved));
      setNotice(t(productDraft.id ? 'Product updated.' : 'Product created.'));
      await refreshSelected(saved.id);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save product')));
    } finally {
      setIsSaving(false);
    }
  }

  async function toggleProduct() {
    if (!token || !selected || isSaving) return;
    setIsSaving(true);
    setError(null);
    try {
      const saved = await changeProductStatus(token, selected);
      setSelected(saved);
      setProductDraft(toProductDraft(saved));
      setNotice(t(saved.isActive ? 'Product activated.' : 'Product deactivated.'));
      await loadList();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to change product status')));
    } finally {
      setIsSaving(false);
    }
  }

  async function submitBarcode(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !selected || isSaving) return;
    const payload: SaveBarcodePayload = {
      barcode: barcodeDraft.barcode.trim(),
      barcodeType: barcodeDraft.barcodeType.trim(),
      isPrimary: barcodeDraft.isPrimary,
      ...(barcodeDraft.id ? { versionNumber: barcodeDraft.versionNumber } : {}),
    };
    setIsSaving(true);
    setError(null);
    try {
      if (barcodeDraft.id) await updateProductBarcode(token, selected.id, barcodeDraft.id, payload);
      else await createProductBarcode(token, selected.id, payload);
      setBarcodeDraft(emptyBarcode);
      setNotice(t(barcodeDraft.id ? 'Barcode updated.' : 'Barcode created.'));
      await refreshSelected();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save barcode')));
    } finally {
      setIsSaving(false);
    }
  }

  async function toggleBarcode(barcode: ProductBarcode) {
    if (!token || !selected || isSaving) return;
    setIsSaving(true);
    setError(null);
    try {
      await changeProductBarcodeStatus(token, selected.id, barcode);
      await refreshSelected();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to change barcode status')));
    } finally {
      setIsSaving(false);
    }
  }

  async function submitBranchSetting(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !selected || !branchDraft.branchId || isSaving) return;
    const payload: SaveBranchProductSettingPayload = {
      overridePrice: branchDraft.overridePrice === '' ? null : Number(branchDraft.overridePrice),
      reorderLevel: branchDraft.reorderLevel,
      isAvailableForSale: branchDraft.isAvailableForSale,
      isActive: branchDraft.isActive,
      ...(branchDraft.versionNumber ? { versionNumber: branchDraft.versionNumber } : {}),
    };
    setIsSaving(true);
    setError(null);
    try {
      await saveBranchProductSetting(token, selected.id, branchDraft.branchId, payload);
      setBranchDraft(emptyBranchSetting);
      setNotice(t('Branch product setting saved.'));
      await refreshSelected();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save branch product setting')));
    } finally {
      setIsSaving(false);
    }
  }

  function editBranchSetting(setting: BranchProductSetting) {
    setBranchDraft({
      branchId: setting.branchId,
      overridePrice: setting.overridePrice?.toString() ?? '',
      reorderLevel: setting.reorderLevel,
      isAvailableForSale: setting.isAvailableForSale,
      isActive: setting.isActive,
      versionNumber: setting.versionNumber,
    });
  }

  const money = (value: number) => `${options?.currencySymbol ?? ''}${value.toFixed(options?.currencyDecimalDigits ?? 2)}`;

  return (
    <section className="dashboard-content phase2-page products-page">
      <PageHeader
        badge={`${products.length} ${t('products')}`}
        breadcrumbs={[t('Products')]}
        primaryAction={canManage && options?.canManageMaster ? (
          <Button leadingIcon="services" onClick={startNewProduct}>{t('Add product')}</Button>
        ) : undefined}
        subtitle={t('Manage products, barcodes, branch prices and stock settings.')}
        title={t('Products')}
      />

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <section className="resource-index product-resource-toolbar" aria-label={t('Product filters')}>
        <div className="resource-index__tabs" role="tablist" aria-label={t('Product views')}>
          <button className={!includeInactive ? 'is-active' : ''} onClick={() => setIncludeInactive(false)} role="tab" type="button">{t('Active')}</button>
          <button className={includeInactive ? 'is-active' : ''} onClick={() => setIncludeInactive(true)} role="tab" type="button">{t('All products')}</button>
        </div>
        <div className="resource-index__toolbar">
          <div className="resource-index__search">
            <TextInput aria-label={t('Search products')} icon="services" onChange={(event) => setSearch(event.target.value)} placeholder={t('Search code, name, brand or barcode')} value={search} />
          </div>
          <select aria-label={t('Branch')} onChange={(event) => setBranchId(event.target.value)} value={branchId}>
            <option value="">{t('All accessible branches')}</option>
            {options?.branches.map((branch) => <option key={branch.id} value={branch.id}>{branch.name}</option>)}
          </select>
          <span className="resource-index__meta">{isLoading ? t('Loading…') : `${products.length} ${t('products')}`}</span>
        </div>
      </section>

      <div className="resource-master-detail">
        <aside className="phase2-list" aria-label={t('Products')}>
          {isLoading && <p>{t('Loading products…')}</p>}
          {!isLoading && products.length === 0 && <p>{t('No products match the current filters.')}</p>}
          {products.map((product) => (
            <button className={`phase2-list-card ${selected?.id === product.id ? 'is-selected' : ''}`} key={product.id} onClick={() => void loadSelected(product.id)} type="button">
              <span><strong>{locale === 'ar' ? product.nameArabic : product.nameEnglish}</strong><small>{product.code} · {product.brand || t('No brand')}</small></span>
              <span className={`phase2-status ${product.isActive ? 'is-active' : ''}`}>{t(product.isActive ? 'Active' : 'Inactive')}</span>
              <small>{money(product.retailPrice)} · {product.primaryBarcode || t('No barcode')} · {product.totalQuantityOnHand} {product.unitOfMeasure}</small>
            </button>
          ))}
        </aside>

        <div className="phase2-workspace">
          {canManage && options?.canManageMaster && (
            <form className="phase2-card" onSubmit={submitProduct}>
              <div className="phase2-card__title">
                <div><h2>{t(productDraft.id ? 'Edit product' : 'Add product')}</h2><p>{t('Product information and retail pricing.')}</p></div>
                {selected && <Button disabled={isSaving} onClick={toggleProduct} type="button" variant="ghost">{t(selected.isActive ? 'Deactivate' : 'Activate')}</Button>}
              </div>
              <div className="phase2-grid">
                <label>{t('Product code')}<input required value={productDraft.code} onChange={(event) => setProductDraft((draft) => ({ ...draft, code: event.target.value }))} /></label>
                <label>{t('Brand')}<input value={productDraft.brand} onChange={(event) => setProductDraft((draft) => ({ ...draft, brand: event.target.value }))} /></label>
                <label>{t('English name')}<input required value={productDraft.nameEnglish} onChange={(event) => setProductDraft((draft) => ({ ...draft, nameEnglish: event.target.value }))} /></label>
                <label>{t('Arabic name')}<input dir="rtl" required value={productDraft.nameArabic} onChange={(event) => setProductDraft((draft) => ({ ...draft, nameArabic: event.target.value }))} /></label>
                <label>{t('Unit of measure')}<select value={productDraft.unitOfMeasure} onChange={(event) => setProductDraft((draft) => ({ ...draft, unitOfMeasure: event.target.value }))}>{['PCS','ML','L','G','KG','BOX','PACK'].map((unit) => <option key={unit}>{unit}</option>)}</select></label>
                <label>{t('Display order')}<input min={0} type="number" value={productDraft.displayOrder} onChange={(event) => setProductDraft((draft) => ({ ...draft, displayOrder: Number(event.target.value) }))} /></label>
                <label>{t('Cost price')}<input min={0} step="0.001" type="number" value={productDraft.costPrice} onChange={(event) => setProductDraft((draft) => ({ ...draft, costPrice: Number(event.target.value) }))} /></label>
                <label>{t('Retail price')}<input min={0} step="0.001" type="number" value={productDraft.retailPrice} onChange={(event) => setProductDraft((draft) => ({ ...draft, retailPrice: Number(event.target.value) }))} /></label>
              </div>
              <div className="phase2-grid"><label>{t('English description')}<textarea rows={3} value={productDraft.descriptionEnglish} onChange={(event) => setProductDraft((draft) => ({ ...draft, descriptionEnglish: event.target.value }))} /></label><label>{t('Arabic description')}<textarea dir="rtl" rows={3} value={productDraft.descriptionArabic} onChange={(event) => setProductDraft((draft) => ({ ...draft, descriptionArabic: event.target.value }))} /></label></div>
              <label className="phase2-check"><input checked={productDraft.trackStock} onChange={(event) => setProductDraft((draft) => ({ ...draft, trackStock: event.target.checked }))} type="checkbox" />{t('Track branch stock for this product')}</label>
              <div className="form-save-bar">
                <Button disabled={isSaving} onClick={discardProductChanges} type="button" variant="secondary">{t('Discard')}</Button>
                <Button disabled={isSaving} isLoading={isSaving} type="submit">{t(productDraft.id ? 'Save product' : 'Create product')}</Button>
              </div>
            </form>
          )}

          {selected && canManage && options?.canManageMaster && (
            <form className="phase2-card" onSubmit={submitBarcode}>
              <div className="phase2-card__title"><div><h2>{t('Product barcodes')}</h2><p>{t('Manage scan identities for this product.')}</p></div></div>
              <div className="phase2-grid"><label>{t('Barcode')}<input required value={barcodeDraft.barcode} onChange={(event) => setBarcodeDraft((draft) => ({ ...draft, barcode: event.target.value }))} /></label><label>{t('Barcode type')}<select value={barcodeDraft.barcodeType} onChange={(event) => setBarcodeDraft((draft) => ({ ...draft, barcodeType: event.target.value }))}>{['EAN13','EAN8','UPC','CODE128','SKU'].map((type) => <option key={type}>{type}</option>)}</select></label></div>
              <label className="phase2-check"><input checked={barcodeDraft.isPrimary} onChange={(event) => setBarcodeDraft((draft) => ({ ...draft, isPrimary: event.target.checked }))} type="checkbox" />{t('Primary barcode')}</label>
              <Button disabled={isSaving} type="submit">{t(barcodeDraft.id ? 'Update barcode' : 'Add barcode')}</Button>
              <div className="phase2-record-list">{selected.barcodes.map((barcode) => <article key={barcode.id}><span><strong>{barcode.barcode}</strong><small>{barcode.barcodeType} · {t(barcode.isPrimary ? 'Primary' : 'Alternate')} · {t(barcode.isActive ? 'Active' : 'Inactive')}</small></span><div><button onClick={() => setBarcodeDraft({ id: barcode.id, barcode: barcode.barcode, barcodeType: barcode.barcodeType, isPrimary: barcode.isPrimary, versionNumber: barcode.versionNumber })} type="button">{t('Edit')}</button><button onClick={() => void toggleBarcode(barcode)} type="button">{t(barcode.isActive ? 'Disable' : 'Enable')}</button></div></article>)}</div>
            </form>
          )}

          {selected && canManage && (
            <form className="phase2-card" onSubmit={submitBranchSetting}>
              <div className="phase2-card__title"><div><h2>{t('Pricing & reorder settings')}</h2><p>{t('Control branch availability, pricing and low-stock level.')}</p></div></div>
              <div className="phase2-grid">
                <label>{t('Branch')}<select required value={branchDraft.branchId} onChange={(event) => { const nextBranchId = event.target.value; const existing = selected.branchSettings.find((item) => item.branchId === nextBranchId); setBranchDraft(existing ? { branchId: existing.branchId, overridePrice: existing.overridePrice?.toString() ?? '', reorderLevel: existing.reorderLevel, isAvailableForSale: existing.isAvailableForSale, isActive: existing.isActive, versionNumber: existing.versionNumber } : { ...emptyBranchSetting, branchId: nextBranchId }); }}><option value="">{t('Select branch')}</option>{options?.branches.filter((branch) => branch.canManage).map((branch) => <option key={branch.id} value={branch.id}>{branch.name}</option>)}</select></label>
                <label>{t('Branch price override')}<input min={0} placeholder={money(selected.retailPrice)} step="0.001" type="number" value={branchDraft.overridePrice} onChange={(event) => setBranchDraft((draft) => ({ ...draft, overridePrice: event.target.value }))} /></label>
                <label>{t('Low-stock reorder level')}<input min={0} step="0.001" type="number" value={branchDraft.reorderLevel} onChange={(event) => setBranchDraft((draft) => ({ ...draft, reorderLevel: Number(event.target.value) }))} /></label>
              </div>
              <div className="products-toggle-row"><label className="phase2-check"><input checked={branchDraft.isAvailableForSale} onChange={(event) => setBranchDraft((draft) => ({ ...draft, isAvailableForSale: event.target.checked }))} type="checkbox" />{t('Available for sale')}</label><label className="phase2-check"><input checked={branchDraft.isActive} onChange={(event) => setBranchDraft((draft) => ({ ...draft, isActive: event.target.checked }))} type="checkbox" />{t('Branch setting active')}</label></div>
              <Button disabled={isSaving || !branchDraft.branchId} type="submit">{t('Save branch setting')}</Button>
              <div className="phase2-record-list">{selected.branchSettings.map((setting) => <article key={setting.id}><span><strong>{setting.branchName} · {money(setting.effectivePrice)}</strong><small>{t('Reorder at')} {setting.reorderLevel} · {t(setting.isAvailableForSale ? 'For sale' : 'Not for sale')} · {t(setting.isActive ? 'Active' : 'Inactive')}</small></span><div><button onClick={() => editBranchSetting(setting)} type="button">{t('Edit')}</button></div></article>)}</div>
            </form>
          )}

          {selected && (
            <div className="phase2-card">
              <div className="phase2-card__title"><div><h2>{t('Branch stock balances')}</h2><p>{t('Current on-hand, reserved and available quantities.')}</p></div></div>
              <div className="products-stock-table"><div className="products-stock-table__head"><span>{t('Branch')}</span><span>{t('On hand')}</span><span>{t('Reserved')}</span><span>{t('Available')}</span></div>{selected.stockBalances.map((balance) => <div key={balance.id}><strong>{balance.branchName}</strong><span>{balance.quantityOnHand}</span><span>{balance.quantityReserved}</span><span>{balance.availableQuantity}</span></div>)}{selected.stockBalances.length === 0 && <p>{t('Add a branch product setting to initialize its zero stock balance.')}</p>}</div>
            </div>
          )}

          {!selected && <div className="phase2-card phase2-empty"><h2>{t(canManage ? 'Add or select a product' : 'Select a product')}</h2><p>{t('Open a product to view barcodes, branch pricing and stock balances.')}</p></div>}
        </div>
      </div>
    </section>
  );
}

function toProductDraft(product: ProductDetails): ProductDraft {
  return {
    id: product.id,
    code: product.code,
    nameEnglish: product.nameEnglish,
    nameArabic: product.nameArabic,
    descriptionEnglish: product.descriptionEnglish ?? '',
    descriptionArabic: product.descriptionArabic ?? '',
    brand: product.brand ?? '',
    unitOfMeasure: product.unitOfMeasure,
    costPrice: product.costPrice,
    retailPrice: product.retailPrice,
    displayOrder: product.displayOrder,
    trackStock: product.trackStock,
    versionNumber: product.versionNumber,
  };
}

function asApiError(error: unknown, fallback: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallback);
}
