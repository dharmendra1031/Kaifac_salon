import { useEffect, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import {
  Field,
  Icon,
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  TextAreaInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { createMembershipPlan, updateMembershipPlan } from './membershipPlansApi';
import {
  emptyMembershipPlanDraft,
  membershipPlanToDraft,
  type MembershipPlan,
  type MembershipPlanBranchDraft,
  type MembershipPlanDraft,
  type MembershipPlanOptions,
} from './membershipPlanTypes';

interface MembershipPlanFormProps {
  token: string;
  value: MembershipPlan | null;
  options: MembershipPlanOptions;
  onClose: () => void;
  onSaved: (value: MembershipPlan) => void;
}

export function MembershipPlanForm({
  token,
  value,
  options,
  onClose,
  onSaved,
}: MembershipPlanFormProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<MembershipPlanDraft>(() => buildInitialDraft(value, options));
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = value !== null;
  const hasActiveBranch = draft.branches.some((branch) => branch.isActive);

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

  function updateField(field: keyof Omit<MembershipPlanDraft, 'branches'>, next: string) {
    setDraft((current) => ({ ...current, [field]: next }));
  }

  function updateBranch(branchId: string, change: Partial<MembershipPlanBranchDraft>) {
    setDraft((current) => ({
      ...current,
      branches: current.branches.map((branch) =>
        branch.branchId === branchId ? { ...branch, ...change } : branch,
      ),
    }));
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current || !hasActiveBranch) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);

    try {
      const saved = value
        ? await updateMembershipPlan(token, value, draft)
        : await createMembershipPlan(token, draft);
      onSaved(saved);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save membership plan')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  const branchError = getFieldError(error?.fieldErrors ?? {}, 'branches');

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={requestClose}>
      <section
        aria-busy={isSubmitting}
        aria-labelledby="membership-plan-editor-title"
        aria-modal="true"
        className="editor-panel membership-plan-editor"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Customer benefits')}</span>
            <h2 id="membership-plan-editor-title">
              {isEditing ? t('Edit membership plan') : t('Create membership plan')}
            </h2>
            <p>{t('Configure bilingual membership pricing, validity and branch availability.')}</p>
          </div>
          <ActionButton
            aria-label={t('Close membership plan editor')}
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        {error && <InlineAlert title={error.title} message={error.message} />}

        <form className="editor-form membership-plan-form" onSubmit={handleSubmit}>
          <ImageUploadField
            label={t('Membership artwork')}
            onChange={(artworkUrl) => updateField('artworkUrl', artworkUrl)}
            purpose="membership"
            token={token}
            value={draft.artworkUrl}
          />
          <section className="membership-form-section">
            <header>
              <h3>{t('Plan details')}</h3>
              <p>{t('English and Arabic names are required for customer-facing screens.')}</p>
            </header>

            <div className="form-grid form-grid--three">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'code')}
                htmlFor="membership-plan-code"
                label={t('Plan code')}
              >
                <TextInput
                  autoFocus
                  disabled={isSubmitting}
                  id="membership-plan-code"
                  maxLength={50}
                  onChange={(event) => updateField('code', event.target.value.toUpperCase())}
                  placeholder="GOLD-12M"
                  required
                  value={draft.code}
                />
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'price')}
                htmlFor="membership-plan-price"
                label={t('Plan price ({currency})', { currency: options.currencyCode })}
              >
                <TextInput
                  disabled={isSubmitting}
                  id="membership-plan-price"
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
                htmlFor="membership-plan-validity"
                label={t('Validity days')}
              >
                <TextInput
                  disabled={isSubmitting}
                  id="membership-plan-validity"
                  max="3650"
                  min="1"
                  onChange={(event) => updateField('validityDays', event.target.value)}
                  required
                  type="number"
                  value={draft.validityDays}
                />
              </Field>
            </div>

            <div className="form-grid form-grid--three">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'discountPercentage')}
                htmlFor="membership-plan-discount"
                label={t('Service discount (%)')}
              >
                <TextInput
                  disabled={isSubmitting}
                  id="membership-plan-discount"
                  max="100"
                  min="0"
                  onChange={(event) => updateField('discountPercentage', event.target.value)}
                  required
                  step="0.01"
                  type="number"
                  value={draft.discountPercentage}
                />
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'displayOrder')}
                htmlFor="membership-plan-order"
                label={t('Display order')}
              >
                <TextInput
                  disabled={isSubmitting}
                  id="membership-plan-order"
                  max="9999"
                  min="0"
                  onChange={(event) => updateField('displayOrder', event.target.value)}
                  required
                  type="number"
                  value={draft.displayOrder}
                />
              </Field>
            </div>

            <div className="form-grid form-grid--two">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'nameEnglish')}
                htmlFor="membership-plan-name-en"
                label={t('English name')}
              >
                <TextInput
                  disabled={isSubmitting}
                  id="membership-plan-name-en"
                  maxLength={160}
                  onChange={(event) => updateField('nameEnglish', event.target.value)}
                  required
                  value={draft.nameEnglish}
                />
              </Field>
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'nameArabic')}
                htmlFor="membership-plan-name-ar"
                label={t('Arabic name')}
              >
                <TextInput
                  dir="rtl"
                  disabled={isSubmitting}
                  id="membership-plan-name-ar"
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
                htmlFor="membership-plan-description-en"
                label={t('English benefits description')}
                optional
              >
                <TextAreaInput
                  className="textarea-input"
                  disabled={isSubmitting}
                  id="membership-plan-description-en"
                  maxLength={1000}
                  onChange={(event) => updateField('descriptionEnglish', event.target.value)}
                  rows={3}
                  value={draft.descriptionEnglish}
                />
              </Field>
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'descriptionArabic')}
                htmlFor="membership-plan-description-ar"
                label={t('Arabic benefits description')}
                optional
              >
                <TextAreaInput
                  className="textarea-input"
                  dir="rtl"
                  disabled={isSubmitting}
                  id="membership-plan-description-ar"
                  maxLength={1000}
                  onChange={(event) => updateField('descriptionArabic', event.target.value)}
                  rows={3}
                  value={draft.descriptionArabic}
                />
              </Field>
            </div>
          </section>

          <section className="membership-form-section">
            <header>
              <h3>{t('Branch availability')}</h3>
              <p>{t('Select at least one active branch. Override price is optional.')}</p>
            </header>

            {branchError && <p className="membership-field-error">{branchError}</p>}
            {!hasActiveBranch && (
              <InlineAlert
                message={t('Select at least one active branch before saving the plan.')}
                title={t('Branch required')}
                tone="info"
              />
            )}

            <div className="membership-branch-list">
              {options.branches.map((branch) => {
                const rule = draft.branches.find((item) => item.branchId === String(branch.id));
                if (!rule) return null;

                return (
                  <article
                    className={`membership-branch-editor ${rule.isActive ? 'is-selected' : ''}`}
                    key={branch.id}
                  >
                    <label className="membership-branch-toggle">
                      <InputControl
                        checked={rule.isActive}
                        disabled={isSubmitting || !branch.isActive || !branch.canManage}
                        onChange={(event) =>
                          updateBranch(String(branch.id), { isActive: event.target.checked })
                        }
                        type="checkbox"
                      />
                      <span>
                        <strong>{branch.name}</strong>
                        <small>
                          {branch.code}
                          {!branch.isActive
                            ? ` · ${t('Branch inactive')}`
                            : branch.canManage
                              ? ''
                              : ` · ${t('Read only')}`}
                        </small>
                      </span>
                    </label>

                    <Field
                      htmlFor={`membership-branch-price-${branch.id}`}
                      label={t('Override price ({currency})', { currency: options.currencyCode })}
                      optional
                    >
                      <TextInput
                        disabled={isSubmitting || !rule.isActive}
                        id={`membership-branch-price-${branch.id}`}
                        min="0"
                        onChange={(event) =>
                          updateBranch(String(branch.id), { overridePrice: event.target.value })
                        }
                        step={10 ** -options.currencyDecimalDigits}
                        type="number"
                        value={rule.overridePrice}
                      />
                    </Field>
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
            <ActionButton disabled={!hasActiveBranch} isLoading={isSubmitting} type="submit">
              {isEditing ? t('Save plan') : t('Create plan')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}

function buildInitialDraft(
  value: MembershipPlan | null,
  options: MembershipPlanOptions,
): MembershipPlanDraft {
  if (!value) return emptyMembershipPlanDraft(options);

  const draft = membershipPlanToDraft(value);
  const branches = new Map(draft.branches.map((branch) => [branch.branchId, branch]));

  for (const branch of options.branches) {
    if (!branches.has(String(branch.id))) {
      branches.set(String(branch.id), {
        branchId: String(branch.id),
        overridePrice: '',
        isActive: false,
      });
    }
  }

  return { ...draft, branches: [...branches.values()] };
}
