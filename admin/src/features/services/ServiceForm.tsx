import { useEffect, useMemo, useRef, useState } from 'react';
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
import { createSalonService, updateSalonService } from './servicesApi';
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
  services: SalonService[];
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

  // Branch validation error aaye to closed dropdown ke trigger par focus jayega.
  branchIds: 'service-branch-select-trigger',
} satisfies Record<string, string>;

export function ServiceForm({
  token,
  service,
  categories,
  branches,
  services,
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
  const [branchPriceInputs, setBranchPriceInputs] = useState<Record<number, string>>({});
  const [branchDropdownOpen, setBranchDropdownOpen] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const submitLock = useRef(false);

  const isEditing = Boolean(service);
  const existingService = !service
    ? services.find((item) =>
        item.nameEnglish.trim().toLocaleLowerCase() === draft.nameEnglish.trim().toLocaleLowerCase() &&
        item.nameEnglish.trim().length > 0 &&
        item.branchIds.some((id) => draft.branchIds.includes(id)),
      )
    : undefined;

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

  const allVisibleBranchesSelected =
    visibleBranches.length > 0 &&
    visibleBranches.every((branch) =>
      draft.branchIds.includes(branch.id),
    );

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !submitLock.current) {
        onClose();
      }
    }

    window.addEventListener('keydown', handleKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', handleKeyDown);
    };
  }, [onClose]);

  function requestClose() {
    if (!submitLock.current) {
      onClose();
    }
  }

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
    setDraft((current) => ({
      ...current,
      branchIds: current.branchIds.includes(branchId)
        ? current.branchIds.filter((id) => id !== branchId)
        : [...current.branchIds, branchId],
    }));

    setError(null);
  }

  function toggleAllVisibleBranches() {
    setDraft((current) => {
      const visibleIds = visibleBranches.map(
        (branch) => branch.id,
      );

      const allSelected = visibleIds.every((id) =>
        current.branchIds.includes(id),
      );

      if (allSelected) {
        return {
          ...current,
          branchIds: current.branchIds.filter(
            (id) => !visibleIds.includes(id),
          ),
        };
      }

      return {
        ...current,
        branchIds: Array.from(
          new Set([
            ...current.branchIds,
            ...visibleIds,
          ]),
        ),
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

    setError(null);

    const categoryId = Number(draft.categoryId);
    const durationMinutes = Number(draft.durationMinutes);
    const price = Number(draft.price);
    const displayOrder = Number(draft.displayOrder);
    const branchPrices = draft.branchIds.map((branchId) => {
      const enteredPrice = branchPriceInputs[branchId] ?? draft.price;
      return { branchId, price: Number(enteredPrice), isEmpty: !enteredPrice.trim() };
    });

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

    if (!Number.isFinite(price)) {
      fieldErrors.price = [
        t('Enter a valid price.'),
      ];
    }

    if (!service && branchPrices.some((item) =>
      item.isEmpty || !Number.isFinite(item.price) || item.price < 0
    )) {
      fieldErrors.branchPrices = [t('Enter a valid price for every selected branch.')];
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

    if (Object.keys(fieldErrors).length > 0) {
      const validationError = new ApiError(
        400,
        t('Check the service details'),
        t('Correct the highlighted fields and try again.'),
        fieldErrors,
      );

      setError(validationError);

      // Branch error ho to dropdown khol do,
      // taaki user ko immediately samajh aaye issue kahan hai.
      if (fieldErrors.branchIds) {
        setBranchDropdownOpen(true);
      }

      //window.requestAnimationFrame(() => {
      //  focusFirstErrorField(
      //    validationError.fieldErrors,
      //    serviceFieldIds,
      //  );
      //});

      window.requestAnimationFrame(() => {
        const branchTrigger = document.getElementById(
          'service-branch-select-trigger',
        );

        branchTrigger?.scrollIntoView({
          behavior: 'smooth',
          block: 'center',
        });

        branchTrigger?.focus();
      });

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
        ...(!service ? {
          branchPrices: branchPrices.map(({ branchId, price: branchPrice }) => ({
            branchId,
            price: branchPrice,
          })),
        } : {}),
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
        className="editor-panel editor-panel--wide"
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
              {t('Set this branch service name, price and image.')}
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
            message={t('This service already exists in the selected branch. Edit it to change its price or image.')}
          />
        )}
        {existingService && (
          <ActionButton
            disabled={isSubmitting}
            onClick={() => onEditExisting(existingService)}
            type="button"
          >
            {t('Edit existing service')}: {existingService.nameEnglish}
          </ActionButton>
        )}

        <form
          className="editor-form"
          noValidate
          onSubmit={handleSubmit}
        >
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

                  // Agar edit me same category hi selected hai,
                  // existing service code ko change nahi karna.
                  if (
                    service &&
                    String(service.categoryId) === String(value)
                  ) {
                    setDraft((current) => ({
                      ...current,
                      categoryId: value,
                      code: service.code,
                    }));
                    return;
                  }

                  const prefix = `${selectedCategory.code}-`;

                  const highestServiceNumber = services
                    .filter(
                      (item) =>
                        String(item.categoryId) === String(value) &&
                        item.code.startsWith(prefix) &&
                        (!service || item.id !== service.id),
                    )
                    .reduce((highest, item) => {
                      const suffix = item.code.slice(prefix.length);
                      const serviceNumber = Number.parseInt(
                        suffix,
                        10,
                      );

                      if (!Number.isFinite(serviceNumber)) {
                        return highest;
                      }

                      return Math.max(highest, serviceNumber);
                    }, 0);

                  setDraft((current) => ({
                    ...current,
                    categoryId: value,
                    code: `${selectedCategory.code}-${highestServiceNumber + 1}`,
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

            <Field
              error={getFieldError(
                error?.fieldErrors ?? {},
                'code',
              )}
              htmlFor="service-code"
              label={t('Service code')}
            >
              {/*<TextInput*/}
              {/*  autoFocus*/}
              {/*  disabled={isSubmitting}*/}
              {/*  id="service-code"*/}
              {/*  inputMode="numeric"*/}
              {/*  maxLength={50}*/}
              {/*  onChange={(event) =>*/}
              {/*    updateDraft(*/}
              {/*      'code',*/}
              {/*      event.target.value.replace(*/}
              {/*        /\D/g,*/}
              {/*        '',*/}
              {/*      ),*/}
              {/*    )*/}
              {/*  }*/}
              {/*  pattern="[0-9]+"*/}
              {/*  placeholder="001"*/}
              {/*  required*/}
              {/*  value={draft.code}*/}
              {/*/>*/}

              <TextInput
                disabled
                id="service-code"
                value={draft.code}
              />
            </Field>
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
                'Price ({currency})',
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

          <Field
            error={getFieldError(
              error?.fieldErrors ?? {},
              'branchIds',
            )}
            htmlFor="service-branch-select-trigger"
            label={t('Branches')}
            hint={t(
              'The base price and image are shared. Use branch price overrides for different prices.',
            )}
          >
            <div className="service-branch-select">
              <button
                aria-expanded={
                  branchDropdownOpen
                }
                className="service-branch-select__trigger"
                disabled={isSubmitting}
                id="service-branch-select-trigger"
                onClick={() =>
                  setBranchDropdownOpen(
                    (current) =>
                      !current,
                  )
                }
                type="button"
              >
                <span>
                  {draft.branchIds
                    .length === 0
                    ? t(
                      'Select branches',
                    )
                    : draft.branchIds.map((id) => branches.find((branch) => branch.id === id)?.name).filter(Boolean).join(', ')}
                </span>

                <Icon
                  name="chevronDown"
                  size={18}
                />
              </button>

              {branchDropdownOpen && (
                <div className="service-branch-select__menu">
                  <TextInput
                    autoComplete="off"
                    disabled={isSubmitting}
                    id="service-branch-filter"
                    onChange={(event) =>
                      setBranchSearch(
                        event.target.value,
                      )
                    }
                    placeholder={t(
                      'Search branches',
                    )}
                    value={branchSearch}
                  />

                  <div className="service-branch-select__options">
                    <label className="service-branch-select__row service-branch-select__row--all">
                      <input
                        checked={
                          allVisibleBranchesSelected
                        }
                        className="service-branch-select__checkbox"
                        disabled={
                          isSubmitting ||
                          visibleBranches.length ===
                          0
                        }
                        onChange={
                          toggleAllVisibleBranches
                        }
                        type="checkbox"
                      />

                      <span className="service-branch-select__branch">
                        <strong>
                          {t('Select all shown')}
                        </strong>
                      </span>
                    </label>

                    {visibleBranches.length ===
                      0 ? (
                      <div className="service-branch-select__empty">
                        {t(
                          'No branches found',
                        )}
                      </div>
                    ) : (
                      visibleBranches.map(
                        (branch) => (
                          <label
                            className="service-branch-select__row"
                            key={
                              branch.id
                            }
                          >
                            <input
                              checked={draft.branchIds.includes(
                                branch.id,
                              )}
                              className="service-branch-select__checkbox"
                              disabled={
                                isSubmitting
                              }
                              onChange={() =>
                                toggleBranch(
                                  branch.id,
                                )
                              }
                              type="checkbox"
                            />

                            <span className="service-branch-select__branch">
                              <strong>
                                {
                                  branch.name
                                }
                              </strong>

                              <small>
                                {
                                  branch.code
                                }
                              </small>
                            </span>
                          </label>
                        ),
                      )
                    )}
                  </div>
                </div>
              )}
            </div>
          </Field>

          {!service && draft.branchIds.length > 0 && (
            <div className="form-grid form-grid--two" id="service-branch-prices">
              {draft.branchIds.map((branchId) => {
                const branchName = branches.find((branch) => branch.id === branchId)?.name ?? String(branchId);
                return (
                  <Field
                    key={branchId}
                    error={getFieldError(error?.fieldErrors ?? {}, 'branchPrices')}
                    htmlFor={`service-branch-price-${branchId}`}
                    label={`${branchName} · ${t('Price ({currency})', { currency: currencyCode })}`}
                  >
                    <TextInput
                      disabled={isSubmitting}
                      id={`service-branch-price-${branchId}`}
                      inputMode="decimal"
                      min="0"
                      onChange={(event) => setBranchPriceInputs((current) => ({
                        ...current,
                        [branchId]: event.target.value,
                      }))}
                      required
                      step={priceStep}
                      type="number"
                      value={branchPriceInputs[branchId] ?? draft.price}
                    />
                  </Field>
                );
              })}
            </div>
          )}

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
