import { useEffect, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import {
  Field,
  Icon,
  InlineAlert,
  TextInput,
  ActionButton,
  SelectInput,
  TextAreaInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { createSalonService, updateSalonService } from './servicesApi';
import {
  emptyServiceDraft,
  serviceToDraft,
  type SalonService,
  type SalonServiceDraft,
  type ServiceCategory,
} from './serviceTypes';

interface ServiceFormProps {
  token: string;
  service: SalonService | null;
  categories: ServiceCategory[];
  currencyCode: string;
  currencyDecimalDigits: number;
  onClose: () => void;
  onSaved: (service: SalonService) => void;
}

export function ServiceForm({
  token,
  service,
  categories,
  currencyCode,
  currencyDecimalDigits,
  onClose,
  onSaved,
}: ServiceFormProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<SalonServiceDraft>(() => {
    if (service) {
      const serviceDraft = serviceToDraft(service);
      const currentCategoryIsActive = categories.some(
        (category) => category.id === service.categoryId,
      );
      // Inactive category ko backend update target ke roop me accept nahi karta. Editor
      // phir bhi open hota hai taaki service ko seedha kisi active category me move kar sakein.
      return currentCategoryIsActive ? serviceDraft : { ...serviceDraft, categoryId: '' };
    }
    return {
      ...emptyServiceDraft,
      categoryId: categories[0] ? String(categories[0].id) : '',
      price: (0).toFixed(currencyDecimalDigits),
    };
  });
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = Boolean(service);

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

  function updateDraft(field: keyof SalonServiceDraft, value: string) {
    setDraft((current) => ({ ...current, [field]: value }));
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current) return;

    setError(null);

    const categoryId = Number(draft.categoryId);
    const durationMinutes = Number(draft.durationMinutes);
    const price = Number(draft.price);
    const displayOrder = Number(draft.displayOrder);
    const fieldErrors: Record<string, string[]> = {};

    if (!Number.isSafeInteger(categoryId) || categoryId <= 0) {
      fieldErrors.categoryId = [t('Select category')];
    }
    if (!Number.isInteger(durationMinutes)) {
      fieldErrors.durationMinutes = [t('Duration must be a whole number.')];
    }
    if (!Number.isFinite(price)) {
      fieldErrors.price = [t('Enter a valid price.')];
    }
    if (!Number.isInteger(displayOrder)) {
      fieldErrors.displayOrder = [t('Display order must be a whole number.')];
    }

    if (Object.keys(fieldErrors).length > 0) {
      setError(
        new ApiError(
          400,
          t('Check the service details'),
          t('Correct the highlighted fields and try again.'),
          fieldErrors,
        ),
      );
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
        descriptionEnglish: draft.descriptionEnglish.trim() || null,
        descriptionArabic: draft.descriptionArabic.trim() || null,
        durationMinutes,
        price,
        displayOrder,
        ...(service ? { versionNumber: service.versionNumber } : {}),
      };

      const savedService = service
        ? await updateSalonService(token, service.id, payload)
        : await createSalonService(token, payload);

      onSaved(savedService);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save service')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  const priceStep =
    currencyDecimalDigits === 0 ? '1' : `0.${'0'.repeat(Math.max(currencyDecimalDigits - 1, 0))}1`;

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={requestClose}>
      <section
        aria-busy={isSubmitting}
        aria-labelledby="service-editor-title"
        aria-modal="true"
        className="editor-panel"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Service master')}</span>
            <h2 id="service-editor-title">{isEditing ? t('Edit service') : t('Add service')}</h2>
            <p>{t('Store bilingual names, duration and pricing in one controlled record.')}</p>
          </div>
          <ActionButton
            aria-label={t('Close service form')}
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        {error && <InlineAlert title={error.title} message={error.message} />}

        <form className="editor-form" onSubmit={handleSubmit}>
          <ImageUploadField
            label={t('Service image')}
            onChange={(imageUrl) => updateDraft('imageUrl', imageUrl)}
            purpose="service"
            token={token}
            value={draft.imageUrl}
          />
          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'categoryId')}
              htmlFor="service-category"
              label={t('Category')}
            >
              <span className="select-shell">
                <SelectInput
                  disabled={isSubmitting}
                  id="service-category"
                  onChange={(event) => updateDraft('categoryId', event.target.value)}
                  required
                  value={draft.categoryId}
                >
                  <option value="">{t('Select category')}</option>
                  {categories.map((category) => (
                    <option key={category.id} value={category.id}>
                      {category.nameEnglish} — {category.nameArabic}
                    </option>
                  ))}
                </SelectInput>
              </span>
            </Field>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'code')}
              htmlFor="service-code"
              label={t('Service code')}
            >
              <TextInput
                autoFocus
                disabled={isSubmitting}
                id="service-code"
                maxLength={50}
                onChange={(event) => updateDraft('code', event.target.value)}
                placeholder="HAIR_CUT"
                required
                value={draft.code}
              />
            </Field>
          </div>

          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'nameEnglish')}
              htmlFor="service-name-en"
              label={t('English name')}
            >
              <TextInput
                disabled={isSubmitting}
                id="service-name-en"
                maxLength={160}
                onChange={(event) => updateDraft('nameEnglish', event.target.value)}
                placeholder="Hair Cut"
                required
                value={draft.nameEnglish}
              />
            </Field>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'nameArabic')}
              htmlFor="service-name-ar"
              label={t('Arabic name')}
            >
              <TextInput
                dir="rtl"
                disabled={isSubmitting}
                id="service-name-ar"
                maxLength={160}
                onChange={(event) => updateDraft('nameArabic', event.target.value)}
                placeholder="قص الشعر"
                required
                value={draft.nameArabic}
              />
            </Field>
          </div>

          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'descriptionEnglish')}
              htmlFor="service-description-en"
              label={t('English description')}
              optional
            >
              <TextAreaInput
                className="textarea-input"
                disabled={isSubmitting}
                id="service-description-en"
                maxLength={1000}
                onChange={(event) => updateDraft('descriptionEnglish', event.target.value)}
                placeholder={t('Short service description')}
                rows={3}
                value={draft.descriptionEnglish}
              />
            </Field>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'descriptionArabic')}
              htmlFor="service-description-ar"
              label={t('Arabic description')}
              optional
            >
              <TextAreaInput
                className="textarea-input"
                dir="rtl"
                disabled={isSubmitting}
                id="service-description-ar"
                maxLength={1000}
                onChange={(event) => updateDraft('descriptionArabic', event.target.value)}
                placeholder="وصف مختصر للخدمة"
                rows={3}
                value={draft.descriptionArabic}
              />
            </Field>
          </div>

          <div className="form-grid form-grid--three">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'durationMinutes')}
              htmlFor="service-duration"
              label={t('Duration (minutes)')}
            >
              <TextInput
                disabled={isSubmitting}
                id="service-duration"
                inputMode="numeric"
                min="5"
                max="720"
                onChange={(event) => updateDraft('durationMinutes', event.target.value)}
                required
                type="number"
                value={draft.durationMinutes}
              />
            </Field>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'price')}
              htmlFor="service-price"
              label={t('Price ({currency})', { currency: currencyCode })}
            >
              <TextInput
                disabled={isSubmitting}
                id="service-price"
                inputMode="decimal"
                min="0"
                onChange={(event) => updateDraft('price', event.target.value)}
                required
                step={priceStep}
                type="number"
                value={draft.price}
              />
            </Field>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'displayOrder')}
              htmlFor="service-display-order"
              label={t('Display order')}
            >
              <TextInput
                disabled={isSubmitting}
                id="service-display-order"
                inputMode="numeric"
                min="0"
                max="9999"
                onChange={(event) => updateDraft('displayOrder', event.target.value)}
                required
                type="number"
                value={draft.displayOrder}
              />
            </Field>
          </div>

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
              {isEditing ? t('Save service') : t('Create service')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}
