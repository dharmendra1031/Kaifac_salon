import { type FormEvent, useCallback, useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import {
  FilterBar,
  FormCard,
  FormLayout,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
  StatusBadge,
} from '../../shared/AdminSystem';
import { InlineAlert, TextInput, InputControl, ActionButton, TextAreaInput } from '../../shared/ui';
import { revealEditor } from '../../shared/revealEditor';
import { normalizePhoneInput, phoneLengthError } from '../../shared/phone';
import {
  createSupplier,
  getSupplier,
  getSuppliers,
  setSupplierStatus,
  updateSupplier,
} from './inventoryApi';
import type { SupplierDetails, SupplierSummary } from './inventoryTypes';
import { asApiError } from './InventoryPurchasePage';
import type { InventoryTabProps } from './InventoryPurchasePage';

interface SupplierDraft {
  id: number | null;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  contactPerson: string;
  mobile: string;
  email: string;
  taxRegistrationNumber: string;
  addressEnglish: string;
  addressArabic: string;
  paymentTermsDays: number;
  notes: string;
  versionNumber: number;
}

const emptySupplier: SupplierDraft = {
  id: null,
  code: '',
  nameEnglish: '',
  nameArabic: '',
  contactPerson: '',
  mobile: '',
  email: '',
  taxRegistrationNumber: '',
  addressEnglish: '',
  addressArabic: '',
  paymentTermsDays: 0,
  notes: '',
  versionNumber: 0,
};

export function SuppliersTab({
  options,
  permissions,
  token,
  onSupplierChanged,
}: InventoryTabProps & {
  onSupplierChanged: () => void;
}) {
  const { t, locale } = useLocale();
  const canManage = permissions.has('purchase.manage') && options.canManageSupplierMaster;
  const [items, setItems] = useState<SupplierSummary[]>([]);
  const [selected, setSelected] = useState<SupplierDetails | null>(null);
  const [draft, setDraft] = useState<SupplierDraft>({ ...emptySupplier });
  const [search, setSearch] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState<ReturnType<typeof asApiError> | null>(null);

  const loadList = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const result = await getSuppliers(token, {
        search,
        isActive: includeInactive ? undefined : true,
        pageSize: 200,
      });
      setItems(result.items);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load suppliers')));
    } finally {
      setIsLoading(false);
    }
  }, [includeInactive, search, t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 200);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  async function selectSupplier(id: number) {
    setError(null);
    try {
      const result = await getSupplier(token, id);
      setSelected(result);
      setDraft(toDraft(result));
      revealEditor('supplier-editor-workspace');
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load supplier details')));
    }
  }

  async function submitSupplier(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canManage || isSaving) return;
    const mobileError = phoneLengthError(draft.mobile, options);
    if (mobileError) {
      setError(new ApiError(0, t('Invalid mobile number'), t(mobileError)));
      return;
    }
    setIsSaving(true);
    setError(null);
    setNotice('');
    const payload = {
      code: draft.code.trim(),
      nameEnglish: draft.nameEnglish.trim(),
      nameArabic: draft.nameArabic.trim(),
      contactPerson: draft.contactPerson.trim() || null,
      mobile: draft.mobile.trim() || null,
      email: draft.email.trim() || null,
      taxRegistrationNumber: draft.taxRegistrationNumber.trim() || null,
      addressEnglish: draft.addressEnglish.trim() || null,
      addressArabic: draft.addressArabic.trim() || null,
      paymentTermsDays: draft.paymentTermsDays,
      notes: draft.notes.trim() || null,
      ...(draft.id ? { versionNumber: draft.versionNumber } : {}),
    };
    try {
      const wasUpdate = Boolean(draft.id);
      const result = wasUpdate
        ? await updateSupplier(token, draft.id ?? 0, payload)
        : await createSupplier(token, payload);
      setSelected(result);
      setDraft(toDraft(result));
      setNotice(t(wasUpdate ? 'Supplier updated.' : 'Supplier created.'));
      await loadList();
      onSupplierChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save supplier')));
    } finally {
      setIsSaving(false);
    }
  }

  async function toggleStatus() {
    if (!selected || !canManage || isSaving) return;
    setIsSaving(true);
    setError(null);
    try {
      const result = await setSupplierStatus(token, selected);
      setSelected(result);
      setDraft(toDraft(result));
      setNotice(t(result.isActive ? 'Supplier activated.' : 'Supplier deactivated.'));
      await loadList();
      onSupplierChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to change supplier status')));
    } finally {
      setIsSaving(false);
    }
  }

  function startNewSupplier() {
    setSelected(null);
    setDraft({ ...emptySupplier });
    revealEditor('supplier-editor-workspace');
    setNotice('');
    setError(null);
  }

  return (
    <div className="inventory-workspace">
      <FilterBar
        summary={isLoading ? t('Loading suppliers…') : `${items.length} ${t('Suppliers')}`}
      >
        <TextInput
          aria-label={t('Search suppliers')}
          onChange={(event) => setSearch(event.target.value)}
          placeholder={t('Code, name, mobile or email')}
          value={search}
        />
        <label className="inventory-check">
          <InputControl
            checked={includeInactive}
            onChange={(event) => setIncludeInactive(event.target.checked)}
            type="checkbox"
          />
          {t('Show inactive')}
        </label>
        {canManage && (
          <ActionButton onClick={startNewSupplier} variant="secondary">
            {t('New supplier')}
          </ActionButton>
        )}
      </FilterBar>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}
      {!canManage && (
        <InlineAlert
          title={t('Read-only supplier master')}
          message={t(
            'Supplier changes require purchase management access across every active salon branch.',
          )}
          tone="info"
        />
      )}

      <div className="admin-resource-editor">
        <IndexTable
          ariaLabel={t('Suppliers')}
          className="admin-resource-editor__index"
          columns="minmax(210px, 1fr) 90px"
          empty={t('No suppliers match the current filters.')}
          headers={[t('Supplier'), t('Status')]}
        >
          {items.map((item) => (
            <IndexRow
              className={selected?.id === item.id ? 'is-selected' : ''}
              key={item.id}
              onClick={() => void selectSupplier(item.id)}
            >
              <IndexCell>
                <strong>{locale === 'ar' ? item.nameArabic : item.nameEnglish}</strong>
                <small>
                  {item.code} · {item.contactPerson || t('No contact person')}
                </small>
                <small>{item.mobile || item.email || t('No contact details')}</small>
              </IndexCell>
              <IndexCell>
                <StatusBadge tone={item.isActive ? 'success' : 'neutral'}>
                  {t(item.isActive ? 'Active' : 'Inactive')}
                </StatusBadge>
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>

        <div className="admin-resource-editor__workspace" id="supplier-editor-workspace">
          {!canManage && !selected ? (
            <FormCard
              title={t('Select a supplier')}
              description={t('Review supplier details from the list.')}
            >
              <p>{t('Select a supplier to review its details.')}</p>
            </FormCard>
          ) : (
            <form onSubmit={submitSupplier}>
              <FormLayout
                main={
                  <FormCard
                    title={t(draft.id ? 'Edit supplier' : 'Create supplier')}
                    description={t('Supplier identity, contact details and payment terms.')}
                  >
                    <div className="inventory-form-grid">
                      <label>
                        {t('Supplier code')}
                        <InputControl
                          disabled={!canManage}
                          maxLength={50}
                          required
                          value={draft.code}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, code: event.target.value }))
                          }
                        />
                      </label>
                      <label>
                        {t('Contact person')}
                        <InputControl
                          disabled={!canManage}
                          value={draft.contactPerson}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, contactPerson: event.target.value }))
                          }
                        />
                      </label>
                      <label>
                        {t('English name')}
                        <InputControl
                          disabled={!canManage}
                          required
                          value={draft.nameEnglish}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, nameEnglish: event.target.value }))
                          }
                        />
                      </label>
                      <label>
                        {t('Arabic name')}
                        <InputControl
                          disabled={!canManage}
                          dir="rtl"
                          required
                          value={draft.nameArabic}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, nameArabic: event.target.value }))
                          }
                        />
                      </label>
                      <label>
                        {t('Mobile')}
                        <InputControl
                          disabled={!canManage}
                          inputMode="numeric"
                          maxLength={options.phoneMaxLength ?? 30}
                          pattern="[0-9]*"
                          value={draft.mobile}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, mobile: normalizePhoneInput(event.target.value, options) }))
                          }
                        />
                      </label>
                      <label>
                        {t('Email')}
                        <InputControl
                          disabled={!canManage}
                          type="email"
                          value={draft.email}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, email: event.target.value }))
                          }
                        />
                      </label>
                      <label>
                        {t('Tax registration number')}
                        <InputControl
                          disabled={!canManage}
                          value={draft.taxRegistrationNumber}
                          onChange={(event) =>
                            setDraft((value) => ({
                              ...value,
                              taxRegistrationNumber: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label>
                        {t('Payment terms days')}
                        <InputControl
                          disabled={!canManage}
                          min={0}
                          max={3650}
                          type="number"
                          value={draft.paymentTermsDays}
                          onChange={(event) =>
                            setDraft((value) => ({
                              ...value,
                              paymentTermsDays: Number(event.target.value),
                            }))
                          }
                        />
                      </label>
                      <label className="inventory-span-2">
                        {t('English address')}
                        <TextAreaInput
                          disabled={!canManage}
                          value={draft.addressEnglish}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, addressEnglish: event.target.value }))
                          }
                        />
                      </label>
                      <label className="inventory-span-2">
                        {t('Arabic address')}
                        <TextAreaInput
                          disabled={!canManage}
                          dir="rtl"
                          value={draft.addressArabic}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, addressArabic: event.target.value }))
                          }
                        />
                      </label>
                      <label className="inventory-span-2">
                        {t('Notes')}
                        <TextAreaInput
                          disabled={!canManage}
                          value={draft.notes}
                          onChange={(event) =>
                            setDraft((value) => ({ ...value, notes: event.target.value }))
                          }
                        />
                      </label>
                    </div>
                  </FormCard>
                }
                aside={
                  selected ? (
                    <FormCard
                      title={t('Status')}
                      description={t('Supplier availability across purchasing workflows.')}
                    >
                      <StatusBadge tone={selected.isActive ? 'success' : 'neutral'}>
                        {t(selected.isActive ? 'Active' : 'Inactive')}
                      </StatusBadge>
                      {canManage && (
                        <ActionButton
                          disabled={isSaving}
                          onClick={() => void toggleStatus()}
                          type="button"
                          variant="secondary"
                        >
                          {t(selected.isActive ? 'Deactivate' : 'Activate')}
                        </ActionButton>
                      )}
                    </FormCard>
                  ) : undefined
                }
              />
              {canManage && (
                <SaveBar
                  message={t(
                    draft.id ? 'Save supplier changes.' : 'Create the supplier master record.',
                  )}
                  primaryAction={
                    <ActionButton disabled={isSaving} type="submit">
                      {t(isSaving ? 'Saving…' : 'Save supplier')}
                    </ActionButton>
                  }
                  secondaryActions={
                    draft.id ? (
                      <ActionButton
                        onClick={() => selected && setDraft(toDraft(selected))}
                        type="button"
                        variant="secondary"
                      >
                        {t('Discard')}
                      </ActionButton>
                    ) : undefined
                  }
                />
              )}
            </form>
          )}
        </div>
      </div>
    </div>
  );
}

function toDraft(item: SupplierDetails): SupplierDraft {
  return {
    id: item.id,
    code: item.code,
    nameEnglish: item.nameEnglish,
    nameArabic: item.nameArabic,
    contactPerson: item.contactPerson ?? '',
    mobile: item.mobile ?? '',
    email: item.email ?? '',
    taxRegistrationNumber: item.taxRegistrationNumber ?? '',
    addressEnglish: item.addressEnglish ?? '',
    addressArabic: item.addressArabic ?? '',
    paymentTermsDays: item.paymentTermsDays,
    notes: item.notes ?? '',
    versionNumber: item.versionNumber,
  };
}
