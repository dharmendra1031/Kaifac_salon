import { type FormEvent, useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import {
  AdminPage,
  FilterBar,
  FormCard,
  FormLayout,
  IndexCell,
  IndexRow,
  IndexTable,
  PageTabs,
  SaveBar,
} from '../../shared/AdminSystem';
import {
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
  TextAreaInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { ImageGalleryUploadField } from '../../shared/ImageGalleryUploadField';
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

interface ProductDraft {
  id: number | null;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  primaryImageUrl: string;
  galleryImageUrls: string[];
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
  id: number | null;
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
  id: null,
  code: '',
  nameEnglish: '',
  nameArabic: '',
  primaryImageUrl: '',
  galleryImageUrls: [],
  descriptionEnglish: '',
  descriptionArabic: '',
  brand: '',
  unitOfMeasure: 'PCS',
  costPrice: 0,
  retailPrice: 0,
  displayOrder: 0,
  trackStock: true,
  versionNumber: 0,
};
const emptyBarcode: BarcodeDraft = {
  id: null,
  barcode: '',
  barcodeType: 'EAN13',
  isPrimary: true,
  versionNumber: 0,
};
const emptyBranchSetting: BranchSettingDraft = {
  branchId: '',
  overridePrice: '',
  reorderLevel: 0,
  isAvailableForSale: true,
  isActive: true,
};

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
  const detailRequestSequence = useRef(0);

  useEffect(
    () => () => {
      requestSequence.current += 1;
      detailRequestSequence.current += 1;
    },
    [],
  );

  const loadList = useCallback(async () => {
    if (!token) return;
    const requestId = ++requestSequence.current;
    setIsLoading(true);
    setError(null);
    try {
      const result = await getProducts(token, { branchId, includeInactive, search });
      if (requestSequence.current === requestId) setProducts(result);
    } catch (requestError) {
      if (requestSequence.current === requestId)
        setError(asApiError(requestError, t('Unable to load products')));
    } finally {
      if (requestSequence.current === requestId) setIsLoading(false);
    }
  }, [branchId, includeInactive, search, t, token]);

  useEffect(() => {
    if (!token) return;
    let mounted = true;
    getProductOptions(token)
      .then((result) => mounted && setOptions(result))
      .catch(
        (requestError) =>
          mounted && setError(asApiError(requestError, t('Unable to load product options'))),
      );
    return () => {
      mounted = false;
    };
  }, [t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 250);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  const loadSelected = useCallback(
    async (productId: number) => {
      if (!token) return;
      const requestId = ++detailRequestSequence.current;
      setError(null);
      try {
        const result = await getProduct(token, productId);
        if (detailRequestSequence.current !== requestId) return;
        setSelected(result);
        setProductDraft(toProductDraft(result));
        setBarcodeDraft(emptyBarcode);
        setBranchDraft(emptyBranchSetting);
      } catch (requestError) {
        if (detailRequestSequence.current === requestId) {
          setError(asApiError(requestError, t('Unable to load product details')));
        }
      }
    },
    [t, token],
  );

  async function refreshSelected(productId = selected?.id) {
    if (!productId) return;
    await loadSelected(productId);
    await loadList();
  }

  function startNewProduct() {
    detailRequestSequence.current += 1;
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
      primaryImageUrl: productDraft.primaryImageUrl.trim() || null,
      galleryImageUrlsJson: productDraft.galleryImageUrls.length
        ? JSON.stringify(productDraft.galleryImageUrls)
        : null,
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
      await saveBranchProductSetting(token, selected.id, Number(branchDraft.branchId), payload);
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
      branchId: String(setting.branchId),
      overridePrice: setting.overridePrice?.toString() ?? '',
      reorderLevel: setting.reorderLevel,
      isAvailableForSale: setting.isAvailableForSale,
      isActive: setting.isActive,
      versionNumber: setting.versionNumber,
    });
  }

  const money = (value: number) =>
    `${options?.currencySymbol ?? ''}${value.toFixed(options?.currencyDecimalDigits ?? 2)}`;

  return (
    <AdminPage
      badge={`${products.length} ${t('products')}`}
      breadcrumbs={[t('Products')]}
      className="products-page"
      primaryAction={
        canManage && options?.canManageMaster ? (
          <ActionButton leadingIcon="services" onClick={startNewProduct}>
            {t('Add product')}
          </ActionButton>
        ) : undefined
      }
      subtitle={t('Manage products, barcodes, branch prices and stock settings.')}
      title={t('Products')}
    >
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <PageTabs label={t('Product views')}>
        <ActionButton
          aria-selected={!includeInactive}
          className={!includeInactive ? 'is-active' : ''}
          onClick={() => setIncludeInactive(false)}
          type="button"
        >
          {t('Active')}
        </ActionButton>
        <ActionButton
          aria-selected={includeInactive}
          className={includeInactive ? 'is-active' : ''}
          onClick={() => setIncludeInactive(true)}
          type="button"
        >
          {t('All products')}
        </ActionButton>
      </PageTabs>

      <FilterBar summary={isLoading ? t('Loading…') : `${products.length} ${t('products')}`}>
        <TextInput
          aria-label={t('Search products')}
          icon="services"
          onChange={(event) => setSearch(event.target.value)}
          placeholder={t('Search code, name, brand or barcode')}
          value={search}
        />
        <SelectInput
          aria-label={t('Branch')}
          onChange={(event) => setBranchId(event.target.value)}
          value={branchId}
        >
          <option value="">{t('All accessible branches')}</option>
          {options?.branches.map((branch) => (
            <option key={branch.id} value={branch.id}>
              {branch.name}
            </option>
          ))}
        </SelectInput>
      </FilterBar>

      <div className="admin-resource-editor">
        <IndexTable
          ariaLabel={t('Products')}
          className="admin-resource-editor__index"
          columns="minmax(220px, 1fr) 92px"
          empty={t('No products match the current filters.')}
          headers={[t('Product'), t('Status')]}
        >
          {products.map((product) => (
            <IndexRow
              className={selected?.id === product.id ? 'is-selected' : ''}
              key={product.id}
              onClick={() => void loadSelected(product.id)}
            >
              <IndexCell>
                <strong>{locale === 'ar' ? product.nameArabic : product.nameEnglish}</strong>
                <small>
                  {product.code} · {product.brand || t('No brand')}
                </small>
                <small>
                  {money(product.retailPrice)} · {product.primaryBarcode || t('No barcode')} ·{' '}
                  {product.totalQuantityOnHand} {product.unitOfMeasure}
                </small>
              </IndexCell>
              <IndexCell>
                <span className={`phase2-status ${product.isActive ? 'is-active' : ''}`}>
                  {t(product.isActive ? 'Active' : 'Inactive')}
                </span>
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>

        <div className="admin-resource-editor__workspace">
          {canManage && options?.canManageMaster && (
            <form onSubmit={submitProduct}>
              <FormLayout
                main={
                  <FormCard
                    title={t(productDraft.id ? 'Edit product' : 'Add product')}
                    description={t('Product information and retail pricing.')}
                  >
                    <ImageUploadField
                      label={t('Primary product image')}
                      onChange={(primaryImageUrl) =>
                        setProductDraft((draft) => ({ ...draft, primaryImageUrl }))
                      }
                      purpose="product"
                      token={token ?? ''}
                      value={productDraft.primaryImageUrl}
                    />
                    <ImageGalleryUploadField
                      label={t('Product gallery')}
                      onChange={(galleryImageUrls) =>
                        setProductDraft((draft) => ({ ...draft, galleryImageUrls }))
                      }
                      purpose="product"
                      token={token ?? ''}
                      values={productDraft.galleryImageUrls}
                    />
                    <div className="phase2-grid">
                      <label>
                        {t('Product code')}
                        <InputControl
                          required
                          value={productDraft.code}
                          onChange={(event) =>
                            setProductDraft((draft) => ({ ...draft, code: event.target.value }))
                          }
                        />
                      </label>
                      <label>
                        {t('Brand')}
                        <InputControl
                          value={productDraft.brand}
                          onChange={(event) =>
                            setProductDraft((draft) => ({ ...draft, brand: event.target.value }))
                          }
                        />
                      </label>
                      <label>
                        {t('English name')}
                        <InputControl
                          required
                          value={productDraft.nameEnglish}
                          onChange={(event) =>
                            setProductDraft((draft) => ({
                              ...draft,
                              nameEnglish: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label>
                        {t('Arabic name')}
                        <InputControl
                          dir="rtl"
                          required
                          value={productDraft.nameArabic}
                          onChange={(event) =>
                            setProductDraft((draft) => ({
                              ...draft,
                              nameArabic: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label>
                        {t('Unit of measure')}
                        <SelectInput
                          value={productDraft.unitOfMeasure}
                          onChange={(event) =>
                            setProductDraft((draft) => ({
                              ...draft,
                              unitOfMeasure: event.target.value,
                            }))
                          }
                        >
                          {['PCS', 'ML', 'L', 'G', 'KG', 'BOX', 'PACK'].map((unit) => (
                            <option key={unit}>{unit}</option>
                          ))}
                        </SelectInput>
                      </label>
                      <label>
                        {t('Display order')}
                        <InputControl
                          min={0}
                          type="number"
                          value={productDraft.displayOrder}
                          onChange={(event) =>
                            setProductDraft((draft) => ({
                              ...draft,
                              displayOrder: Number(event.target.value),
                            }))
                          }
                        />
                      </label>
                      <label>
                        {t('Cost price')}
                        <InputControl
                          min={0}
                          step="0.001"
                          type="number"
                          value={productDraft.costPrice}
                          onChange={(event) =>
                            setProductDraft((draft) => ({
                              ...draft,
                              costPrice: Number(event.target.value),
                            }))
                          }
                        />
                      </label>
                      <label>
                        {t('Retail price')}
                        <InputControl
                          min={0}
                          step="0.001"
                          type="number"
                          value={productDraft.retailPrice}
                          onChange={(event) =>
                            setProductDraft((draft) => ({
                              ...draft,
                              retailPrice: Number(event.target.value),
                            }))
                          }
                        />
                      </label>
                    </div>
                    <div className="phase2-grid">
                      <label>
                        {t('English description')}
                        <TextAreaInput
                          rows={3}
                          value={productDraft.descriptionEnglish}
                          onChange={(event) =>
                            setProductDraft((draft) => ({
                              ...draft,
                              descriptionEnglish: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label>
                        {t('Arabic description')}
                        <TextAreaInput
                          dir="rtl"
                          rows={3}
                          value={productDraft.descriptionArabic}
                          onChange={(event) =>
                            setProductDraft((draft) => ({
                              ...draft,
                              descriptionArabic: event.target.value,
                            }))
                          }
                        />
                      </label>
                    </div>
                  </FormCard>
                }
                aside={
                  <FormCard title={t('Status')} description={t('Sales and inventory behavior.')}>
                    <label className="phase2-check">
                      <InputControl
                        checked={productDraft.trackStock}
                        onChange={(event) =>
                          setProductDraft((draft) => ({
                            ...draft,
                            trackStock: event.target.checked,
                          }))
                        }
                        type="checkbox"
                      />
                      {t('Track branch stock for this product')}
                    </label>
                    {selected && (
                      <ActionButton
                        disabled={isSaving}
                        onClick={toggleProduct}
                        type="button"
                        variant="secondary"
                      >
                        {t(selected.isActive ? 'Deactivate' : 'Activate')}
                      </ActionButton>
                    )}
                  </FormCard>
                }
              />
              <SaveBar
                message={t(
                  productDraft.id
                    ? 'Save product changes'
                    : 'Create the product to continue with barcodes and branch settings.',
                )}
                primaryAction={
                  <ActionButton disabled={isSaving} isLoading={isSaving} type="submit">
                    {t(productDraft.id ? 'Save product' : 'Create product')}
                  </ActionButton>
                }
                secondaryActions={
                  <ActionButton
                    disabled={isSaving}
                    onClick={discardProductChanges}
                    type="button"
                    variant="secondary"
                  >
                    {t('Discard')}
                  </ActionButton>
                }
              />
            </form>
          )}

          {selected && canManage && options?.canManageMaster && (
            <form onSubmit={submitBarcode}>
              <FormCard
                title={t('Product barcodes')}
                description={t('Manage scan identities for this product.')}
              >
                <div className="phase2-grid">
                  <label>
                    {t('Barcode')}
                    <InputControl
                      required
                      value={barcodeDraft.barcode}
                      onChange={(event) =>
                        setBarcodeDraft((draft) => ({ ...draft, barcode: event.target.value }))
                      }
                    />
                  </label>
                  <label>
                    {t('Barcode type')}
                    <SelectInput
                      value={barcodeDraft.barcodeType}
                      onChange={(event) =>
                        setBarcodeDraft((draft) => ({ ...draft, barcodeType: event.target.value }))
                      }
                    >
                      {['EAN13', 'EAN8', 'UPC', 'CODE128', 'SKU'].map((type) => (
                        <option key={type}>{type}</option>
                      ))}
                    </SelectInput>
                  </label>
                </div>
                <label className="phase2-check">
                  <InputControl
                    checked={barcodeDraft.isPrimary}
                    onChange={(event) =>
                      setBarcodeDraft((draft) => ({ ...draft, isPrimary: event.target.checked }))
                    }
                    type="checkbox"
                  />
                  {t('Primary barcode')}
                </label>
                <ActionButton disabled={isSaving} type="submit">
                  {t(barcodeDraft.id ? 'Update barcode' : 'Add barcode')}
                </ActionButton>
                <div className="phase2-record-list">
                  {selected.barcodes.map((barcode) => (
                    <article key={barcode.id}>
                      <span>
                        <strong>{barcode.barcode}</strong>
                        <small>
                          {barcode.barcodeType} · {t(barcode.isPrimary ? 'Primary' : 'Alternate')} ·{' '}
                          {t(barcode.isActive ? 'Active' : 'Inactive')}
                        </small>
                      </span>
                      <div>
                        <ActionButton
                          onClick={() =>
                            setBarcodeDraft({
                              id: barcode.id,
                              barcode: barcode.barcode,
                              barcodeType: barcode.barcodeType,
                              isPrimary: barcode.isPrimary,
                              versionNumber: barcode.versionNumber,
                            })
                          }
                          type="button"
                        >
                          {t('Edit')}
                        </ActionButton>
                        <ActionButton onClick={() => void toggleBarcode(barcode)} type="button">
                          {t(barcode.isActive ? 'Disable' : 'Enable')}
                        </ActionButton>
                      </div>
                    </article>
                  ))}
                </div>
              </FormCard>
            </form>
          )}

          {selected && canManage && (
            <form onSubmit={submitBranchSetting}>
              <FormCard
                title={t('Pricing & reorder settings')}
                description={t('Control branch availability, pricing and low-stock level.')}
              >
                <div className="phase2-grid">
                  <label>
                    {t('Branch')}
                    <SelectInput
                      required
                      value={branchDraft.branchId}
                      onChange={(event) => {
                        const nextBranchId = event.target.value;
                        const existing = selected.branchSettings.find(
                          (item) => item.branchId === Number(nextBranchId),
                        );
                        setBranchDraft(
                          existing
                            ? {
                                branchId: String(existing.branchId),
                                overridePrice: existing.overridePrice?.toString() ?? '',
                                reorderLevel: existing.reorderLevel,
                                isAvailableForSale: existing.isAvailableForSale,
                                isActive: existing.isActive,
                                versionNumber: existing.versionNumber,
                              }
                            : { ...emptyBranchSetting, branchId: nextBranchId },
                        );
                      }}
                    >
                      <option value="">{t('Select branch')}</option>
                      {options?.branches
                        .filter((branch) => branch.canManage)
                        .map((branch) => (
                          <option key={branch.id} value={branch.id}>
                            {branch.name}
                          </option>
                        ))}
                    </SelectInput>
                  </label>
                  <label>
                    {t('Branch price override')}
                    <InputControl
                      min={0}
                      placeholder={money(selected.retailPrice)}
                      step="0.001"
                      type="number"
                      value={branchDraft.overridePrice}
                      onChange={(event) =>
                        setBranchDraft((draft) => ({ ...draft, overridePrice: event.target.value }))
                      }
                    />
                  </label>
                  <label>
                    {t('Low-stock reorder level')}
                    <InputControl
                      min={0}
                      step="0.001"
                      type="number"
                      value={branchDraft.reorderLevel}
                      onChange={(event) =>
                        setBranchDraft((draft) => ({
                          ...draft,
                          reorderLevel: Number(event.target.value),
                        }))
                      }
                    />
                  </label>
                </div>
                <div className="products-toggle-row">
                  <label className="phase2-check">
                    <InputControl
                      checked={branchDraft.isAvailableForSale}
                      onChange={(event) =>
                        setBranchDraft((draft) => ({
                          ...draft,
                          isAvailableForSale: event.target.checked,
                        }))
                      }
                      type="checkbox"
                    />
                    {t('Available for sale')}
                  </label>
                  <label className="phase2-check">
                    <InputControl
                      checked={branchDraft.isActive}
                      onChange={(event) =>
                        setBranchDraft((draft) => ({ ...draft, isActive: event.target.checked }))
                      }
                      type="checkbox"
                    />
                    {t('Branch setting active')}
                  </label>
                </div>
                <ActionButton disabled={isSaving || !branchDraft.branchId} type="submit">
                  {t('Save branch setting')}
                </ActionButton>
                <div className="phase2-record-list">
                  {selected.branchSettings.map((setting) => (
                    <article key={setting.id}>
                      <span>
                        <strong>
                          {setting.branchName} · {money(setting.effectivePrice)}
                        </strong>
                        <small>
                          {t('Reorder at')} {setting.reorderLevel} ·{' '}
                          {t(setting.isAvailableForSale ? 'For sale' : 'Not for sale')} ·{' '}
                          {t(setting.isActive ? 'Active' : 'Inactive')}
                        </small>
                      </span>
                      <div>
                        <ActionButton onClick={() => editBranchSetting(setting)} type="button">
                          {t('Edit')}
                        </ActionButton>
                      </div>
                    </article>
                  ))}
                </div>
              </FormCard>
            </form>
          )}

          {selected && (
            <FormCard
              title={t('Branch stock balances')}
              description={t('Current on-hand, reserved and available quantities.')}
            >
              <div className="products-stock-table">
                <div className="products-stock-table__head">
                  <span>{t('Branch')}</span>
                  <span>{t('On hand')}</span>
                  <span>{t('Reserved')}</span>
                  <span>{t('Available')}</span>
                </div>
                {selected.stockBalances.map((balance) => (
                  <div key={balance.id}>
                    <strong>{balance.branchName}</strong>
                    <span>{balance.quantityOnHand}</span>
                    <span>{balance.quantityReserved}</span>
                    <span>{balance.availableQuantity}</span>
                  </div>
                ))}
                {selected.stockBalances.length === 0 && (
                  <p>{t('Add a branch product setting to initialize its zero stock balance.')}</p>
                )}
              </div>
            </FormCard>
          )}

          {!selected && !canManage && (
            <FormCard title={t('Select a product')}>
              <p>{t('Open a product to view barcodes, branch pricing and stock balances.')}</p>
            </FormCard>
          )}
        </div>
      </div>
    </AdminPage>
  );
}

function toProductDraft(product: ProductDetails): ProductDraft {
  return {
    id: product.id,
    code: product.code,
    nameEnglish: product.nameEnglish,
    nameArabic: product.nameArabic,
    primaryImageUrl: product.primaryImageUrl ?? '',
    galleryImageUrls: parseImageUrls(product.galleryImageUrlsJson),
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

function parseImageUrls(value?: string | null): string[] {
  try {
    return value ? (JSON.parse(value) as string[]) : [];
  } catch {
    return [];
  }
}

function asApiError(error: unknown, fallback: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallback);
}
