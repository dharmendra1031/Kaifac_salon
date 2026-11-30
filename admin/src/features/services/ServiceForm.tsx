import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import { focusFirstErrorField } from '../../shared/formFocus';
import { SearchableSelect } from '../../shared/SearchableSelect';
import {
  Field,
  Icon,
  InlineAlert,
  TextInput,
  ActionButton,
  TextAreaInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { createSalonService, getServices, updateSalonService } from './servicesApi';
import { setBranchPriceMode, setBranchPriceValue } from './serviceBranchPrices';
import {
  emptyServiceDraft,
  serviceToDraft,
  type SalonService,
  type SalonServiceDraft,
  type ServiceBranchOption,
  type ServiceCategory,
} from './serviceTypes';

interface ServiceFormProps {
  token: string;
  service: SalonService | null;
  categories: ServiceCategory[];
  branches: ServiceBranchOption[];
  currencyCode: string;
  currencyDecimalDigits: number;
  onClose: () => void;
  onEditExisting: (service: SalonService) => void;
  onSaved: (service: SalonService) => void;
}

const serviceFieldIds = {
  categoryId: 'service-category',
  code: 'service-code',
  nameEnglish: 'service-name-en',
  nameArabic: 'service-name-ar',
  descriptionEnglish: 'service-description-en',
  descriptionArabic: 'service-description-ar',
  durationMinutes: 'service-duration',
  price: 'service-price',
  displayOrder: 'service-display-order',

  branchIds: 'service-branches',
  branchPrices: 'service-branches',
} satisfies Record<string, string>;

export function ServiceForm({
  token,
  service,
  categories,
  branches,
  currencyCode,
  currencyDecimalDigits,
  onClose,
  onEditExisting,
  onSaved,
}: ServiceFormProps) {
  const { t } = useLocale();

  const [draft, setDraft] = useState<SalonServiceDraft>(() => {
    if (service) {
      const serviceDraft = serviceToDraft(service);

      const currentCategoryIsActive = categories.some(
        (category) => category.id === service.categoryId,
      );

      return currentCategoryIsActive
        ? serviceDraft
        : {
          ...serviceDraft,
          categoryId: '',
        };
    }

    return {
      ...emptyServiceDraft,
      // categoryId: categories[0] ? String(categories[0].id) : '',
      categoryId: '',
      price: (0).toFixed(currencyDecimalDigits),

      // New service me koi branch default select nahi hogi.
      branchIds: [],
    };
  });

  const [branchSearch, setBranchSearch] = useState('');
  const [existingMatches, setExistingMatches] = useState<SalonService[]>([]);
  const [isCheckingMatches, setIsCheckingMatches] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const submitLock = useRef(false);
  const [initialDraft] = useState(draft);
  const hasUnsavedChanges = JSON.stringify(draft) !== JSON.stringify(initialDraft);

  const isEditing = Boolean(service);
  const pricesUnavailable = Boolean(service && !Array.isArray(service.branchPrices));
  const hasLegacyCode = Boolean(service && /^BS[1-9][0-9]*-S[1-9][0-9]*$/.test(service.code));
  const sharedDetailsChanged = draft.nameEnglish.trim() !== initialDraft.nameEnglish.trim() ||
    draft.nameArabic.trim() !== initialDraft.nameArabic.trim() ||
    draft.categoryId !== initialDraft.categoryId ||
    Number(draft.durationMinutes) !== Number(initialDraft.durationMinutes) ||
    draft.imageUrl !== initialDraft.imageUrl ||
    draft.descriptionEnglish !== initialDraft.descriptionEnglish ||
    draft.descriptionArabic !== initialDraft.descriptionArabic ||
    Number(draft.displayOrder) !== Number(initialDraft.displayOrder);
  const affectedBranches = isEditing ? branches.flatMap((branch) => {
    const before = initialDraft.branchPrices.find((row) => row.branchId === branch.id);
    const after = draft.branchIds.includes(branch.id)
      ? draft.branchPrices.find((row) => row.branchId === branch.id)
      : undefined;
    const beforePrice = before && Number(before.mode === 'custom' ? before.price : initialDraft.price);
    const nextPrice = after && (after.mode === 'custom' ? after.price : draft.price);
    const afterPrice = nextPrice === undefined ? undefined : nextPrice.trim() ? Number(nextPrice) : NaN;
    if ((!before && !after) ||
      (beforePrice === afterPrice && before?.mode === after?.mode && !sharedDetailsChanged)) {
      return [];
    }
    return [{ branch, beforePrice, afterPrice, mode: after?.mode }];
  }) : [];
  // Parent catalog contains only the current page; look up matches across the salon.
  const lookupEnglish = draft.nameEnglish.trim();
  const lookupArabic = draft.nameArabic.trim();
  useEffect(() => {
    const namesChanged = !service ||
      Number(draft.categoryId) !== service.categoryId ||
      lookupEnglish.toLocaleLowerCase() !== service.nameEnglish.trim().toLocaleLowerCase() ||
      lookupArabic.toLocaleLowerCase() !== service.nameArabic.trim().toLocaleLowerCase();
    if (!draft.categoryId || !namesChanged || (!lookupEnglish && !lookupArabic)) {
      setExistingMatches([]);
      setIsCheckingMatches(false);
      return;
    }

    let cancelled = false;
    setExistingMatches([]);
    setIsCheckingMatches(false);
    const timer = window.setTimeout(async () => {
      const searches = Array.from(new Set([lookupEnglish, lookupArabic]
        .filter((value) => value.length >= 2)));
      if (searches.length === 0) return;
      setIsCheckingMatches(true);
      const matches = new Map<number, SalonService>();
      try {
        for (const search of searches) {
          let page = 1;
          while (!cancelled) {
            const result = await getServices(token, {
              branchId: '', categoryId: draft.categoryId, includeInactive: false,
              search, page, pageSize: 100,
            });
            for (const item of result.items) {
              const sameEnglish = lookupEnglish.length > 0 &&
                item.nameEnglish.trim().toLocaleLowerCase() === lookupEnglish.toLocaleLowerCase();
              const sameArabic = lookupArabic.length > 0 &&
                item.nameArabic.trim().toLocaleLowerCase() === lookupArabic.toLocaleLowerCase();
              if (item.categoryId === Number(draft.categoryId) &&
                  (sameEnglish || sameArabic) && item.id !== service?.id)
                matches.set(item.id, item);
            }
            if (result.items.length === 0 || page * result.pageSize >= result.totalCount) break;
            page += 1;
          }
        }
        if (!cancelled) setExistingMatches([...matches.values()].sort((a, b) => a.id - b.id));
      } catch {
        // The backend is still the authoritative uniqueness guard.
        if (!cancelled) setExistingMatches([]);
      } finally {
        if (!cancelled) setIsCheckingMatches(false);
      }
    }, 350);
    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [service, token, lookupEnglish, lookupArabic, draft.categoryId]);
  const existingService = existingMatches[0];

  const visibleBranches = useMemo(() => {
    const query = branchSearch.trim().toLocaleLowerCase();

    if (!query) {
      return branches;
    }

    return branches.filter((branch) =>
      `${branch.code} ${branch.name}`
        .toLocaleLowerCase()
        .includes(query),
    );
  }, [branchSearch, branches]);

  const requestClose = useCallback(() => {
    if (submitLock.current) return;
    if (hasUnsavedChanges && !window.confirm(t('Discard unsaved changes?'))) return;
    onClose();
  }, [hasUnsavedChanges, onClose, t]);

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') requestClose();
    }

    window.addEventListener('keydown', handleKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', handleKeyDown);
    };
  }, [requestClose]);

  function updateDraft(
    field: keyof SalonServiceDraft,
    value: string,
  ) {
    setDraft((current) => ({
      ...current,
      [field]: value,
    }));
  }

  function toggleBranch(branchId: number) {
    setDraft((current) => {
      const active = current.branchIds.includes(branchId);
      return {
        ...current,
        branchIds: active
          ? current.branchIds.filter((id) => id !== branchId)
          : [...current.branchIds, branchId],
        branchPrices: current.branchPrices.some((row) => row.branchId === branchId)
          ? current.branchPrices
          : [...current.branchPrices, { branchId, mode: 'base', price: current.price }],
      };
    });

    setError(null);
  }

  async function handleSubmit(
    event: React.FormEvent<HTMLFormElement>,
  ) {
    event.preventDefault();

    if (submitLock.current) {
      return;
    }

    if (pricesUnavailable) return;

    setError(null);
    if (existingService) {
      setError(new ApiError(409, t('Service already exists'),
        t('This service already exists in this category. Edit its master and assign branches instead of creating a duplicate.')));
      return;
    }

    const categoryId = Number(draft.categoryId);
    const durationMinutes = Number(draft.durationMinutes);
    const price = Number(draft.price);
    const displayOrder = Number(draft.displayOrder);

    const fieldErrors: Record<string, string[]> = {};

    if (
      !Number.isSafeInteger(categoryId) ||
      categoryId <= 0
    ) {
      fieldErrors.categoryId = [
        t('Select category'),
      ];
    }

    if (!Number.isInteger(durationMinutes) || durationMinutes < 5 || durationMinutes > 720) {
      fieldErrors.durationMinutes = [
        t('Duration must be between 5 and 720 minutes.'),
      ];
    }

    if (!Number.isFinite(price) || price < 0) {
      fieldErrors.price = [
        t('Enter a valid price.'),
      ];
    }

    if (!Number.isInteger(displayOrder)) {
      fieldErrors.displayOrder = [
        t('Display order must be a whole number.'),
      ];
    }

    // At least one branch compulsory hai.
    if (draft.branchIds.length === 0) {
      fieldErrors.branchIds = [
        t('Select at least one branch for this service.'),
      ];
    }

    if (draft.branchPrices.some((row) => draft.branchIds.includes(row.branchId) && row.mode === 'custom' &&
      (!Number.isFinite(Number(row.price)) || Number(row.price) < 0 || row.price.trim() === ''))) {
      fieldErrors.branchPrices = [t('Enter a valid price.')];
    }

    if (Object.keys(fieldErrors).length > 0) {
      const validationError = new ApiError(
        400,
        t('Check the service details'),
        t('Correct the highlighted fields and try again.'),
        fieldErrors,
      );

      setError(validationError);

      window.requestAnimationFrame(() => {
        focusFirstErrorField(validationError.fieldErrors, serviceFieldIds);
      });

      return;
    }

    if (service && initialDraft.branchIds.length > 0 &&
      (draft.categoryId !== initialDraft.categoryId ||
        Number(draft.durationMinutes) !== Number(initialDraft.durationMinutes)) &&
      !window.confirm(t('Changing the category or duration affects all assigned branches and booking availability. Continue?'))) {
      return;
    }

    submitLock.current = true;
    setIsSubmitting(true);

    try {
      const payload = {
        categoryId,
        code: draft.code.trim(),
        nameEnglish: draft.nameEnglish.trim(),
        nameArabic: draft.nameArabic.trim(),
        imageUrl: draft.imageUrl.trim() || null,
        descriptionEnglish:
          draft.descriptionEnglish.trim() || null,
        descriptionArabic:
          draft.descriptionArabic.trim() || null,
        durationMinutes,
        price,
        displayOrder,
        branchIds: draft.branchIds,
        branchPrices: draft.branchPrices
          .filter((row) => row.mode === 'custom' && draft.branchIds.includes(row.branchId))
          .map((row) => ({ branchId: row.branchId, price: Number(row.price) })),
        ...(service
          ? {
            versionNumber: service.versionNumber,
          }
          : {}),
      };

      const savedService = service
        ? await updateSalonService(
          token,
          service.id,
          payload,
        )
        : await createSalonService(
          token,
          payload,
        );

      onSaved(savedService);
    } catch (requestError) {
      const apiError =
        requestError instanceof ApiError
          ? requestError
          : new ApiError(
            0,
            t('Unable to save service'),
          );

      setError(apiError);

      window.requestAnimationFrame(() => {
        focusFirstErrorField(
          apiError.fieldErrors,
          serviceFieldIds,
        );
      });
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  const priceStep =
    currencyDecimalDigits === 0
      ? '1'
      : `0.${'0'.repeat(
        Math.max(currencyDecimalDigits - 1, 0),
      )}1`;

  return (
    <div
      className="editor-backdrop"
      role="presentation"
      onMouseDown={requestClose}
    >
      <section
        aria-busy={isSubmitting}
        aria-labelledby="service-editor-title"
        aria-modal="true"
        className="editor-panel editor-panel--wide service-editor-panel"
        onMouseDown={(event) =>
          event.stopPropagation()
        }
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">
              {t('Service master')}
            </span>

            <h2 id="service-editor-title">
              {isEditing
                ? t('Edit service')
                : t('Add service')}
            </h2>

            <p>
              {t('Set service details and branch prices.')}
            </p>
          </div>

          <ActionButton
            aria-label={t('Close service form')}
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon
              name="close"
              size={20}
            />
          </ActionButton>
        </header>

        {error &&
          Object.keys(
            error.fieldErrors ?? {},
          ).length === 0 && (
            <InlineAlert
              title={error.title}
              message={error.message}
            />
          )}

        {existingService && (
          <InlineAlert
            title={t('Service already exists')}
            message={t('This service already exists in this category. Edit its master and assign branches instead of creating a duplicate.')}
          />
        )}
        {pricesUnavailable && (
          <InlineAlert
            title={t('Unable to save service')}
            message={t('Branch prices are unavailable. Refresh after the backend update.')}
          />
        )}
        {isCheckingMatches && !service && (
          <p role="status">{t('Checking for existing services...')}</p>
        )}
        {existingMatches.map((match) => (
          <ActionButton
            key={match.id}
            disabled={isSubmitting}
            onClick={() => {
              if (hasUnsavedChanges && !window.confirm(t('Discard unsaved changes?'))) return;
              onEditExisting(match);
            }}
            type="button"
          >
            {t('Edit existing service')}: {match.nameEnglish} · {match.code} (ID {match.id})
          </ActionButton>
        ))}

        <form
          className="editor-form service-editor-form"
          noValidate
          onSubmit={handleSubmit}
        >
          <section className="service-form-section" aria-label={t('Service details')}>
            <h3>{t('Service details')}</h3>
            <p className="service-form-note">{t('Category and duration are shared master settings across all branches. Set different prices in branch settings.')}</p>
          <details className="service-form-advanced">
            <summary>{t('Service image (optional)')}</summary>
          <ImageUploadField
            label={t('Service image')}
            onChange={(imageUrl) =>
              updateDraft(
                'imageUrl',
                imageUrl,
              )
            }
            purpose="service"
            token={token}
            value={draft.imageUrl}
          />

          </details>

          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'categoryId',
              )}
              htmlFor="service-category"
              label={t('Category')}
            >
              <SearchableSelect
                disabled={isSubmitting}
                id="service-category"
                onChange={(value) => {
                  // Changing category changes the service identity, so clear stale duplicate errors.
                  setError(null);
                  const selectedCategory = categories.find(
                    (category) =>
                      String(category.id) === String(value),
                  );

                  if (!selectedCategory) {
                    setDraft((current) => ({
                      ...current,
                      categoryId: '',
                      code: '',
                    }));
                    return;
                  }

                  if (
                    service &&
                    (hasLegacyCode || String(service.categoryId) === String(value))
                  ) {
                    setDraft((current) => ({
                      ...current,
                      categoryId: value,
                      code: service.code,
                    }));
                    return;
                  }

                  // Server generates codes; paginated UI rows cannot determine the next code.
                  setDraft((current) => ({
                    ...current,
                    categoryId: value,
                    code: service?.code ?? '',
                  }));
                }}                options={categories.map(
                  (category) => ({
                    value: String(
                      category.id,
                    ),
                    label:
                      `${category.nameEnglish} — ${category.nameArabic}`,
                  }),
                )}
                placeholder={t(
                  'Select category',
                )}
                required
                searchPlaceholder={t(
                  'Search categories',
                )}
                value={draft.categoryId}
              />
            </Field>

            {service && String(service.categoryId) !== draft.categoryId && (
              <p className="service-form-note">{t('Service code will be regenerated on save.')}</p>
            )}
            {service ? (
              <Field htmlFor="service-code" label={t('Service code')}>
                <TextInput disabled id="service-code" value={draft.code} />
              </Field>
            ) : (
              <p className="service-form-note">{t('Service code is generated when saved.')}</p>
            )}
          </div>

          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'nameEnglish',
              )}
              htmlFor="service-name-en"
              label={t('English name')}
            >
              {/*<TextInput*/}
              {/*  autoFocus*/}
              {/*  disabled={isSubmitting}*/}
              {/*  id="service-name-en"*/}
              {/*  maxLength={160}*/}
              {/*  onChange={(event) =>*/}
              {/*    updateDraft(*/}
              {/*      'nameEnglish',*/}
              {/*      event.target.value,*/}
              {/*    )*/}
              {/*  }*/}
               
              {/*  required*/}
              {/*  value={draft.nameEnglish}*/}
              {/*/>*/}

              <TextInput
                autoFocus
                disabled={isSubmitting}
                id="service-name-en"
                maxLength={160}
                onChange={(event) =>
                  updateDraft('nameEnglish', event.target.value)
                }
                onBlur={() => {
                  if (!draft.nameArabic.trim() && draft.nameEnglish.trim()) {
                    updateDraft('nameArabic', draft.nameEnglish.trim());
                  }
                }}
                placeholder="Service Name"
                required
                value={draft.nameEnglish}
              />
            </Field>

            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'nameArabic',
              )}
              htmlFor="service-name-ar"
              label={t('Arabic name')}
            >
              <TextInput
                dir="rtl"
                disabled={isSubmitting}
                id="service-name-ar"
                maxLength={160}
                onChange={(event) =>
                  updateDraft(
                    'nameArabic',
                    event.target.value,
                  )
                }
                placeholder="قص الشعر"
                required
                value={draft.nameArabic}
              />
            </Field>
          </div>

          <details className="service-form-advanced">
            <summary>{t('Descriptions (optional)')}</summary>
          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'descriptionEnglish',
              )}
              htmlFor="service-description-en"
              label={t(
                'English description',
              )}
            >
              <TextAreaInput
                className="textarea-input"
                disabled={isSubmitting}
                id="service-description-en"
                maxLength={1000}
                onChange={(event) =>
                  updateDraft(
                    'descriptionEnglish',
                    event.target.value,
                  )
                }
                placeholder={t(
                  'Short service description',
                )}
                rows={3}
                value={
                  draft.descriptionEnglish
                }
              />
            </Field>

            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'descriptionArabic',
              )}
              htmlFor="service-description-ar"
              label={t(
                'Arabic description',
              )}
              optional
            >
              <TextAreaInput
                className="textarea-input"
                dir="rtl"
                disabled={isSubmitting}
                id="service-description-ar"
                maxLength={1000}
                onChange={(event) =>
                  updateDraft(
                    'descriptionArabic',
                    event.target.value,
                  )
                }
                placeholder="وصف مختصر للخدمة"
                rows={3}
                value={
                  draft.descriptionArabic
                }
              />
            </Field>
          </div>

          </details>
          </section>

          <section className="service-form-section" aria-label={t('Base service settings')}>
            <h3>{t('Base service settings')}</h3>
          <div className="form-grid form-grid--three">
            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'durationMinutes',
              )}
              htmlFor="service-duration"
              label={t(
                'Duration (minutes)',
              )}
              optional
            >
              <TextInput
                disabled={isSubmitting}
                id="service-duration"
                inputMode="numeric"
                min="5"
                max="720"
                onChange={(event) =>
                  updateDraft(
                    'durationMinutes',
                    event.target.value,
                  )
                }
                type="number"
                value={
                  draft.durationMinutes
                }
              />
            </Field>
            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'price',
              )}
              htmlFor="service-price"
              label={t(
                'Base price ({currency})',
                {
                  currency:
                    currencyCode,
                },
              )}
            >
              <TextInput
                disabled={isSubmitting}
                id="service-price"
                inputMode="decimal"
                min="0"
                onChange={(event) =>
                  updateDraft(
                    'price',
                    event.target.value,
                  )
                }
                onFocus={(event) =>
                  event.currentTarget.select()
                }
                required
                step={priceStep}
                type="number"
                value={draft.price}
              />
            </Field>

            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'displayOrder',
              )}
              htmlFor="service-display-order"
              label={t(
                'Display order',
              )}
            >
              <TextInput
                disabled={isSubmitting}
                id="service-display-order"
                inputMode="numeric"
                min="0"
                max="9999"
                onChange={(event) =>
                  updateDraft(
                    'displayOrder',
                    event.target.value,
                  )
                }
                required
                type="number"
                value={
                  draft.displayOrder
                }
              />
            </Field>
          </div>

          </section>

          <section className="service-form-section" aria-label={t('Branch availability and prices')}>
            <h3>{t('Branch availability and prices')}</h3>
          <div className="service-branches" id="service-branches" tabIndex={-1}>
            <div className="service-branches__heading">
              <div>
                <strong>{t('Branches and prices')}</strong>
                <p>{t('Activate a branch, then choose its price.')}</p>
              </div>
              {branches.length > 6 && (
                <TextInput
                  aria-label={t('Search branches')}
                  disabled={isSubmitting}
                  onChange={(event) => setBranchSearch(event.target.value)}
                  placeholder={t('Search branches')}
                  value={branchSearch}
                />
              )}
            </div>
            {(getFieldError(error?.fieldErrors ?? {}, 'branchIds') ||
              getFieldError(error?.fieldErrors ?? {}, 'branchPrices')) && (
              <p className="service-branches__error" role="alert">
                {getFieldError(error?.fieldErrors ?? {}, 'branchIds') ||
                  getFieldError(error?.fieldErrors ?? {}, 'branchPrices')}
              </p>
            )}
            {visibleBranches.map((branch) => {
              const active = draft.branchIds.includes(branch.id);
              const row = draft.branchPrices.find((item) => item.branchId === branch.id);
              return (
                <div className="service-branches__row" key={branch.id}>
                  <label className="service-branches__toggle">
                    <input
                      aria-checked={active}
                      checked={active}
                      disabled={isSubmitting || !branch.canManage}
                      onChange={() => toggleBranch(branch.id)}
                      role="switch"
                      type="checkbox"
                    />
                    <span>
                      <strong>{branch.name}</strong>
                      <small>{branch.canManage ? branch.code : t('No permission to edit this branch.')}</small>
                    </span>
                  </label>
                  {active && row && (
                    <div className="service-branches__pricing">
                      <select
                        aria-label={`${branch.name} ${t('Price type')}`}
                        disabled={isSubmitting || !branch.canManage}
                        onChange={(event) => setDraft((current) => ({
                          ...current,
                          branchPrices: current.branchPrices.map((item) =>
                            item.branchId === branch.id
                              ? setBranchPriceMode(item, event.target.value as 'base' | 'custom', Number(current.price))
                              : item),
                        }))}
                        value={row.mode}
                      >
                        <option value="base">{t('Base price')}</option>
                        <option value="custom">{t('Custom price')}</option>
                      </select>
                      <TextInput
                        aria-label={`${branch.name} ${t('Price ({currency})', { currency: currencyCode })}`}
                        disabled={isSubmitting || !branch.canManage}
                        inputMode="decimal"
                        min="0"
                        onChange={(event) => setDraft((current) => ({
                          ...current,
                          branchPrices: current.branchPrices.map((item) =>
                            item.branchId === branch.id
                              ? setBranchPriceValue(item, event.target.value)
                              : item),
                        }))}
                        step={priceStep}
                        readOnly={row.mode === 'base'}
                        type="number"
                        value={row.mode === 'base' ? draft.price : row.price}
                      />
                    </div>
                  )}
                  {service?.scheduledPriceBranchIds?.includes(branch.id) && (
                    <small className="service-branches__scheduled">
                      {t('A future price is scheduled for this branch.')}
                    </small>
                  )}
                </div>
              );
            })}
            {visibleBranches.length === 0 && <p>{t('No branches found')}</p>}
            {affectedBranches.length > 0 && (
              <div className="service-branches__impact">
                <strong>{t('Branches affected by this edit')}</strong>
                {sharedDetailsChanged && <p>{t('Service details apply to every assigned branch.')}</p>}
                <ul>
                  {affectedBranches.map(({ branch, beforePrice, afterPrice, mode }) => (
                    <li key={branch.id}>
                      <strong>{branch.name}</strong>{' · '}
                      {afterPrice === undefined
                        ? t('Service will no longer be available in this branch.')
                        : !Number.isFinite(afterPrice)
                          ? t('Enter a valid price.')
                          : `${afterPrice.toFixed(currencyDecimalDigits)} ${currencyCode}`}
                      {mode && <small>{' · '}{t(mode === 'custom' ? 'Custom price' : 'Base price')}</small>}
                      {beforePrice !== undefined && afterPrice !== undefined &&
                        Number.isFinite(afterPrice) && beforePrice !== afterPrice && (
                          <small>{' · '}{t('Previous price')}{' '}
                            {beforePrice.toFixed(currencyDecimalDigits)} {currencyCode}
                          </small>
                        )}
                    </li>
                  ))}
                </ul>
              </div>
            )}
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

            <ActionButton
              disabled={pricesUnavailable}
              isLoading={isSubmitting}
              type="submit"
            >
              {isEditing
                ? t('Save service')
                : t(
                  'Create service',
                )}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}
