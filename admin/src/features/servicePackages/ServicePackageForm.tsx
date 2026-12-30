import { DateInput } from '../../../../shared/DateInput';
import { useEffect, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import {
  Field,
  Icon,
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
  TextAreaInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { createServicePackage, updateServicePackage } from './servicePackagesApi';
import {
  emptyPackageDraft,
  newPackageItem,
  packageToDraft,
  type PackageBranchDraft,
  type PackageItemDraft,
  type ServicePackage,
  type ServicePackageDraft,
  type ServicePackageOptions,
} from './servicePackageTypes';

interface ServicePackageFormProps {
  token: string;
  value: ServicePackage | null;
  options: ServicePackageOptions;
  onClose: () => void;
  onSaved: (value: ServicePackage) => void;
}

export function ServicePackageForm({
  token,
  value,
  options,
  onClose,
  onSaved,
}: ServicePackageFormProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<ServicePackageDraft>(() => buildInitialDraft(value, options));
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = Boolean(value);

  const servicesById = useMemo(
    () => new Map(options.services.map((service) => [String(service.id), service])),
    [options.services],
  );

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !submitLock.current) onClose();
    }

    window.addEventListener('keydown', handleKeyDown);
    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', handleKeyDown);
    };
  }, [onClose]);

  function requestClose() {
    if (!submitLock.current) onClose();
  }

  function updateField(field: keyof Omit<ServicePackageDraft, 'items' | 'branches'>, next: string) {
    setDraft((current) => ({ ...current, [field]: next }));
  }

  function updateItem(key: string, change: Partial<PackageItemDraft>) {
    setDraft((current) => ({
      ...current,
      items: current.items.map((item) => (item.key === key ? { ...item, ...change } : item)),
    }));
  }

  function addItem() {
    setDraft((current) => ({
      ...current,
      items: [...current.items, newPackageItem(current.items.length)],
    }));
  }

  function removeItem(key: string) {
    setDraft((current) => ({
      ...current,
      items: current.items.filter((item) => item.key !== key),
    }));
  }

  function updateBranch(branchId: string, change: Partial<PackageBranchDraft>) {
    setDraft((current) => ({
      ...current,
      branches: current.branches.map((branch) =>
        branch.branchId === branchId ? { ...branch, ...change } : branch,
      ),
    }));
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);

    try {
      const saved = value
        ? await updateServicePackage(token, value, draft)
        : await createServicePackage(token, draft);
      onSaved(saved);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save service package')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  const itemError = getFieldError(error?.fieldErrors ?? {}, 'items');
  const branchError = getFieldError(error?.fieldErrors ?? {}, 'branches');

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={requestClose}>
      <section
        aria-busy={isSubmitting}
        aria-labelledby="service-package-editor-title"
        aria-modal="true"
        className="editor-panel package-editor"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Service package')}</span>
            <h2 id="service-package-editor-title">
              {isEditing ? t('Edit package') : t('Create package')}
            </h2>
            <p>
              {t(
                'Bundle active salon services with controlled quantity, validity and branch pricing.',
              )}
            </p>
          </div>
          <ActionButton
            aria-label={t('Close package editor')}
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        {error && <InlineAlert title={error.title} message={error.message} />}

        <form className="editor-form package-form" onSubmit={handleSubmit}>
          <ImageUploadField
            label={t('Package banner')}
            onChange={(bannerImageUrl) => updateField('bannerImageUrl', bannerImageUrl)}
            purpose="package"
            token={token}
            value={draft.bannerImageUrl}
          />
          <section className="package-form-section">
            <header>
              <h3>{t('Package details')}</h3>
              <p>{t('English and Arabic labels are required for customer-facing screens.')}</p>
            </header>

            <div className="form-grid form-grid--three">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'code')}
                htmlFor="package-code"
                label={t('Package code')}
              >
                <TextInput
                  autoFocus
                  disabled={isSubmitting}
                  id="package-code"
                  maxLength={50}
                  onChange={(event) => updateField('code', event.target.value.toUpperCase())}
                  placeholder="BRIDAL-01"
                  required
                  value={draft.code}
                />
              </Field>
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'price')}
                htmlFor="package-price"
                label={t('Package price ({currency})', { currency: options.currencyCode })}
              >
                <TextInput
                  disabled={isSubmitting}
                  id="package-price"
                  min="0"
                  onChange={(event) => updateField('price', event.target.value)}
                  required
                  step={10 ** -options.currencyDecimalDigits}
                  type="number"
                  value={draft.price}
                />
              </Field>
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'validityDays')}
                htmlFor="package-validity"
                label={t('Validity days')}
              >
                <TextInput
                  disabled={isSubmitting}
                  id="package-validity"
                  max="3650"
                  min="1"
                  onChange={(event) => updateField('validityDays', event.target.value)}
                  required
                  type="number"
                  value={draft.validityDays}
                />
              </Field>
            </div>

            <div className="form-grid form-grid--two">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'nameEnglish')}
                htmlFor="package-name-en"
                label={t('English name')}
              >
                <TextInput
                  disabled={isSubmitting}
                  id="package-name-en"
                  maxLength={160}
                  onChange={(event) => updateField('nameEnglish', event.target.value)}
                  required
                  value={draft.nameEnglish}
                />
              </Field>
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'nameArabic')}
                htmlFor="package-name-ar"
                label={t('Arabic name')}
              >
                <TextInput
                  dir="rtl"
                  disabled={isSubmitting}
                  id="package-name-ar"
                  maxLength={160}
                  onChange={(event) => updateField('nameArabic', event.target.value)}
                  required
                  value={draft.nameArabic}
                />
              </Field>
            </div>

            <div className="form-grid form-grid--two">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'descriptionEnglish')}
                htmlFor="package-description-en"
                label={t('English description')}
                optional
              >
                <TextAreaInput
                  className="textarea-input"
                  disabled={isSubmitting}
                  id="package-description-en"
                  maxLength={1000}
                  onChange={(event) => updateField('descriptionEnglish', event.target.value)}
                  rows={3}
                  value={draft.descriptionEnglish}
                />
              </Field>
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'descriptionArabic')}
                htmlFor="package-description-ar"
                label={t('Arabic description')}
                optional
              >
                <TextAreaInput
                  className="textarea-input"
                  dir="rtl"
                  disabled={isSubmitting}
                  id="package-description-ar"
                  maxLength={1000}
                  onChange={(event) => updateField('descriptionArabic', event.target.value)}
                  rows={3}
                  value={draft.descriptionArabic}
                />
              </Field>
            </div>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'displayOrder')}
              htmlFor="package-display-order"
              label={t('Display order')}
            >
              <TextInput
                disabled={isSubmitting}
                id="package-display-order"
                max="9999"
                min="0"
                onChange={(event) => updateField('displayOrder', event.target.value)}
                required
                type="number"
                value={draft.displayOrder}
              />
            </Field>
          </section>

          <section className="package-form-section">
            <header className="package-section-heading">
              <div>
                <h3>{t('Included services')}</h3>
                <p>
                  {t(
                    'Each service can appear once. Quantity will later control customer package usage.',
                  )}
                </p>
              </div>
              <ActionButton
                disabled={isSubmitting || draft.items.length >= 100}
                onClick={addItem}
                type="button"
                variant="secondary"
              >
                + {t('Add service')}
              </ActionButton>
            </header>

            {itemError && <p className="package-field-error">{itemError}</p>}

            <div className="package-item-list">
              {draft.items.map((item, index) => {
                const selected = servicesById.get(item.serviceId);
                return (
                  <article className="package-item-editor" key={item.key}>
                    <span className="package-item-index">{index + 1}</span>
                    <div className="package-item-editor__fields">
                      <Field htmlFor={`package-service-${item.key}`} label={t('Service')}>
                        <span className="select-shell">
                          <SelectInput
                            disabled={isSubmitting}
                            id={`package-service-${item.key}`}
                            onChange={(event) =>
                              updateItem(item.key, { serviceId: event.target.value })
                            }
                            required
                            value={item.serviceId}
                          >
                            <option value="">{t('Select service')}</option>
                            {options.services.map((service) => (
                              <option
                                disabled={!service.isActive || !service.isCategoryActive}
                                key={service.id}
                                value={service.id}
                              >
                                {service.nameEnglish} ({service.code})
                                {!service.isActive || !service.isCategoryActive
                                  ? ` — ${t('Inactive')}`
                                  : ''}
                              </option>
                            ))}
                          </SelectInput>
                        </span>
                      </Field>

                      <Field htmlFor={`package-quantity-${item.key}`} label={t('Allowed quantity')}>
                        <TextInput
                          disabled={isSubmitting}
                          id={`package-quantity-${item.key}`}
                          max="999"
                          min="1"
                          onChange={(event) =>
                            updateItem(item.key, { allowedQuantity: event.target.value })
                          }
                          required
                          type="number"
                          value={item.allowedQuantity}
                        />
                      </Field>

                      <Field
                        htmlFor={`package-item-validity-${item.key}`}
                        label={t('Item validity days')}
                        optional
                      >
                        <TextInput
                          disabled={isSubmitting}
                          id={`package-item-validity-${item.key}`}
                          max={draft.validityDays || '3650'}
                          min="1"
                          onChange={(event) =>
                            updateItem(item.key, { validityDaysOverride: event.target.value })
                          }
                          type="number"
                          value={item.validityDaysOverride}
                        />
                      </Field>

                      <Field htmlFor={`package-item-order-${item.key}`} label={t('Order')}>
                        <TextInput
                          disabled={isSubmitting}
                          id={`package-item-order-${item.key}`}
                          max="9999"
                          min="0"
                          onChange={(event) =>
                            updateItem(item.key, { displayOrder: event.target.value })
                          }
                          required
                          type="number"
                          value={item.displayOrder}
                        />
                      </Field>
                    </div>

                    <div className="package-item-editor__meta">
                      <small>
                        {selected
                          ? t('Default {symbol} {price}', {
                              symbol: options.currencySymbol,
                              price: selected.defaultPrice.toFixed(options.currencyDecimalDigits),
                            })
                          : t('Choose an active service')}
                      </small>
                      <ActionButton
                        disabled={isSubmitting || draft.items.length === 1}
                        onClick={() => removeItem(item.key)}
                        type="button"
                      >
                        {t('Remove')}
                      </ActionButton>
                    </div>
                  </article>
                );
              })}
            </div>
          </section>

          <section className="package-form-section">
            <header>
              <h3>{t('Branch availability')}</h3>
              <p>{t('Select at least one active branch. Override price is optional.')}</p>
            </header>

            {branchError && <p className="package-field-error">{branchError}</p>}

            <div className="package-branch-list">
              {options.branches.map((branch) => {
                const rule = draft.branches.find((item) => item.branchId === String(branch.id));
                if (!rule) return null;

                return (
                  <article
                    className={`package-branch-editor ${rule.isActive ? 'is-selected' : ''}`}
                    key={branch.id}
                  >
                    <label className="package-branch-toggle">
                      <InputControl
                        checked={rule.isActive}
                        disabled={isSubmitting || !branch.isActive}
                        onChange={(event) =>
                          updateBranch(String(branch.id), { isActive: event.target.checked })
                        }
                        type="checkbox"
                      />
                      <span>
                        <strong>{branch.name}</strong>
                        <small>
                          {branch.code}
                          {branch.isActive ? '' : ` · ${t('Branch inactive')}`}
                        </small>
                      </span>
                    </label>

                    <div className="form-grid form-grid--three">
                      <Field
                        htmlFor={`package-branch-price-${branch.id}`}
                        label={t('Override price ({currency})', { currency: options.currencyCode })}
                        optional
                      >
                        <TextInput
                          disabled={isSubmitting || !rule.isActive}
                          id={`package-branch-price-${branch.id}`}
                          min="0"
                          onChange={(event) =>
                            updateBranch(String(branch.id), { overridePrice: event.target.value })
                          }
                          step={10 ** -options.currencyDecimalDigits}
                          type="number"
                          value={rule.overridePrice}
                        />
                      </Field>
                      <Field
                        htmlFor={`package-branch-from-${branch.id}`}
                        label={t('Available from')}
                        optional
                      >
                        <DateInput
                          disabled={isSubmitting || !rule.isActive}
                          id={`package-branch-from-${branch.id}`}
                          onChange={(isoDate) =>
                            updateBranch(String(branch.id), { availableFrom: isoDate })
                          }
                          type="date"
                          value={rule.availableFrom}
                        />
                      </Field>
                      <Field
                        htmlFor={`package-branch-to-${branch.id}`}
                        label={t('Available to')}
                        optional
                      >
                        <DateInput
                          disabled={isSubmitting || !rule.isActive}
                          id={`package-branch-to-${branch.id}`}
                          min={rule.availableFrom || undefined}
                          onChange={(isoDate) =>
                            updateBranch(String(branch.id), { availableTo: isoDate })
                          }
                          type="date"
                          value={rule.availableTo}
                        />
                      </Field>
                    </div>
                  </article>
                );
              })}
            </div>
          </section>

          <footer className="editor-panel__actions">
            <ActionButton
              disabled={isSubmitting}
              onClick={requestClose}
              type="button"
              variant="ghost"
            >
              {t('Cancel')}
            </ActionButton>
            <ActionButton isLoading={isSubmitting} type="submit">
              {isEditing ? t('Save package') : t('Create package')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}

function buildInitialDraft(
  value: ServicePackage | null,
  options: ServicePackageOptions,
): ServicePackageDraft {
  if (!value) return emptyPackageDraft(options);

  const draft = packageToDraft(value);
  const branches = new Map(draft.branches.map((branch) => [branch.branchId, branch]));
  for (const branch of options.branches) {
    if (!branches.has(String(branch.id))) {
      branches.set(String(branch.id), {
        branchId: String(branch.id),
        overridePrice: '',
        availableFrom: '',
        availableTo: '',
        isActive: false,
      });
    }
  }

  return { ...draft, branches: [...branches.values()] };
}
