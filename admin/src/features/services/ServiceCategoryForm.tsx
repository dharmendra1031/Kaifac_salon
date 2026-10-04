import { useEffect, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import { focusField, focusFirstErrorField } from '../../shared/formFocus';
import { Field, Icon, InlineAlert, TextInput, ActionButton } from '../../shared/ui';
import { createServiceCategory, updateServiceCategory } from './servicesApi';
import {
  categoryToDraft,
  emptyCategoryDraft,
  type ServiceCategory,
  type ServiceCategoryDraft,
} from './serviceTypes';

interface ServiceCategoryFormProps {
  token: string;
  category: ServiceCategory | null;
  suggestedCode: string;
  onClose: () => void;
  onSaved: (category: ServiceCategory) => void;
}

const categoryFieldIds = {
  code: 'category-code',
  nameEnglish: 'category-name-en',
  nameArabic: 'category-name-ar',
  displayOrder: 'category-display-order',
} satisfies Record<string, string>;

export function ServiceCategoryForm({
  token,
  category,
  suggestedCode,
  onClose,
  onSaved,
}: ServiceCategoryFormProps) {
  const { t } = useLocale();
  //const [draft, setDraft] = useState<ServiceCategoryDraft>(() =>
  //  category ? categoryToDraft(category) : emptyCategoryDraft,
  //);

  const [draft, setDraft] = useState<ServiceCategoryDraft>(() =>
    category
      ? categoryToDraft(category)
      : {
        ...emptyCategoryDraft,
        code: suggestedCode,
      },
  );
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = Boolean(category);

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

  function updateDraft(field: keyof ServiceCategoryDraft, value: string) {
    setDraft((current) => ({ ...current, [field]: value }));
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current) return;

    setError(null);

    const displayOrder = Number(draft.displayOrder);
    if (!Number.isInteger(displayOrder)) {
      const displayOrderError = t('Display order must be a whole number.');
      setError(
        new ApiError(400, t('Check the category details'), displayOrderError, {
          displayOrder: [displayOrderError],
        }),
      );
      focusField('category-display-order');
      return;
    }

    submitLock.current = true;
    setIsSubmitting(true);
    try {
      const payload = {
        code: draft.code.trim(),
        nameEnglish: draft.nameEnglish.trim(),
        nameArabic: draft.nameArabic.trim(),
        displayOrder,
        ...(category ? { versionNumber: category.versionNumber } : {}),
      };

      const savedCategory = category
        ? await updateServiceCategory(token, category.id, payload)
        : await createServiceCategory(token, payload);

      onSaved(savedCategory);
    } catch (requestError) {
      const apiError =
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save category'));
      setError(apiError);
      focusFirstErrorField(apiError.fieldErrors, categoryFieldIds);
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={requestClose}>
      <section
        aria-busy={isSubmitting}
        aria-labelledby="category-editor-title"
        aria-modal="true"
        className="editor-panel editor-panel--compact"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Service category')}</span>
            <h2 id="category-editor-title">{isEditing ? t('Edit category') : t('Add category')}</h2>
            <p>{t('Keep English and Arabic names together in one master record.')}</p>
          </div>
          <ActionButton
            aria-label={t('Close category form')}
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
          <Field
            error={getFieldError(error?.fieldErrors ?? {}, 'code')}
            htmlFor="category-code"
            label={t('Category code')}
          >
            {/*<TextInput*/}
            {/*  autoFocus*/}
            {/*  disabled={isSubmitting}*/}
            {/*  id="category-code"*/}
            {/*  inputMode="numeric"*/}
            {/*  maxLength={50}*/}
            {/*  onChange={(event) => updateDraft('code', event.target.value.replace(/\D/g, '').slice(0, 50))}*/}
            {/*  pattern="[0-9]+"*/}
            {/*  placeholder="100"*/}
            {/*  required*/}
            {/*  value={draft.code}*/}
            {/*/>*/}

            <TextInput
              disabled
              id="category-code"
              value={draft.code}
            />
          </Field>

          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'nameEnglish')}
              htmlFor="category-name-en"
              label={t('English name')}
            >
              <TextInput
                autoFocus
                disabled={isSubmitting}
                id="category-name-en"
                maxLength={160}
                onChange={(event) =>
                  updateDraft('nameEnglish', event.target.value)
                }
                onBlur={() => {
                  if (!draft.nameArabic.trim() && draft.nameEnglish.trim()) {
                    updateDraft('nameArabic', draft.nameEnglish.trim());
                  }
                }}
                placeholder="CategoryName "
                required
                value={draft.nameEnglish}
              />
            </Field>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'nameArabic')}
              htmlFor="category-name-ar"
              label={t('Arabic name')}
            >
              <TextInput
                dir="rtl"
                disabled={isSubmitting}
                id="category-name-ar"
                maxLength={160}
                onChange={(event) => updateDraft('nameArabic', event.target.value)}
                placeholder="خدمات الشعر"
                required
                value={draft.nameArabic}
              />
            </Field>
          </div>

          <Field
            error={getFieldError(error?.fieldErrors ?? {}, 'displayOrder')}
            htmlFor="category-display-order"
            label={t('Display order')}
            hint={t('Lower numbers appear first.')}
          >
            <TextInput
              disabled={isSubmitting}
              id="category-display-order"
              inputMode="numeric"
              min="0"
              max="9999"
              onChange={(event) => updateDraft('displayOrder', event.target.value)}
              required
              type="number"
              value={draft.displayOrder}
            />
          </Field>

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
              {isEditing ? t('Save category') : t('Create category')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}
