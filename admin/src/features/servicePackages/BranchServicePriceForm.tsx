import { useEffect, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import { Field, Icon, InlineAlert, TextInput, ActionButton, SelectInput } from '../../shared/ui';
import { createBranchServicePrice, updateBranchServicePrice } from './servicePackagesApi';
import {
  branchPriceToDraft,
  emptyBranchPriceDraft,
  isServiceAssignedToBranch,
  type BranchServicePrice,
  type BranchServicePriceDraft,
  type ServicePackageOptions,
} from './servicePackageTypes';

interface BranchServicePriceFormProps {
  token: string;
  value: BranchServicePrice | null;
  options: ServicePackageOptions;
  onClose: () => void;
  onSaved: (value: BranchServicePrice) => void;
}

export function BranchServicePriceForm({
  token,
  value,
  options,
  onClose,
  onSaved,
}: BranchServicePriceFormProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<BranchServicePriceDraft>(() =>
    value ? branchPriceToDraft(value) : emptyBranchPriceDraft(options),
  );
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = value !== null;
  const assignmentsUnavailable = options.services.some((service) => !Array.isArray(service.branchIds));

  const selectableBranches = useMemo(
    () =>
      options.branches.filter(
        (branch) => (branch.isActive && branch.canManage) || branch.id === Number(draft.branchId),
      ),
    [draft.branchId, options.branches],
  );
  const selectableServices = useMemo(
    () =>
      options.services.filter(
        (service) =>
          (service.isActive &&
            service.isCategoryActive &&
            isServiceAssignedToBranch(service, Number(draft.branchId))) ||
          service.id === Number(draft.serviceId),
      ),
    [draft.branchId, draft.serviceId, options.services],
  );
  const selectedBranch = options.branches.find((branch) => branch.id === Number(draft.branchId));
  const selectedService = options.services.find(
    (service) => service.id === Number(draft.serviceId),
  );
  const hasBlockedSelection =
    selectedBranch == null ||
    selectedService == null ||
    !selectedBranch.isActive ||
    !selectedBranch.canManage ||
    !selectedService.isActive ||
    !selectedService.isCategoryActive ||
    !isServiceAssignedToBranch(selectedService, selectedBranch.id);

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

  function update(field: keyof BranchServicePriceDraft, next: string) {
    setDraft((current) => ({
      ...current,
      [field]: next,
      ...(field === 'branchId' &&
      !options.services.some(
        (service) =>
          String(service.id) === current.serviceId &&
          isServiceAssignedToBranch(service, Number(next)),
      )
        ? { serviceId: '' }
        : {}),
    }));
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current || hasBlockedSelection) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);

    try {
      const saved = value
        ? await updateBranchServicePrice(token, value, draft)
        : await createBranchServicePrice(token, draft);
      onSaved(saved);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save branch service price')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={requestClose}>
      <section
        aria-busy={isSubmitting}
        aria-labelledby="branch-price-editor-title"
        aria-modal="true"
        className="editor-panel branch-price-editor"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Branch pricing')}</span>
            <h2 id="branch-price-editor-title">
              {value ? t('Edit service price') : t('Add service price')}
            </h2>
            <p>
              {t(
                'Override the salon service price for one authorized branch and a controlled date range.',
              )}
            </p>
          </div>
          <ActionButton
            aria-label={t('Close branch price editor')}
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        {error && <InlineAlert title={error.title} message={error.message} />}
        {assignmentsUnavailable && (
          <InlineAlert
            title={t('Service availability unavailable')}
            message={t(
              'Service branch assignments could not be verified. Update the server and reload before setting branch prices.',
            )}
            tone="info"
          />
        )}
        {isEditing && (
          <InlineAlert
            message={t(
              'Branch and service are fixed for an existing price rule. Deactivate this rule and create a new one to price a different branch or service.',
            )}
            title={t('Historical identity protected')}
            tone="info"
          />
        )}
        {hasBlockedSelection && (
          <InlineAlert
            message={t(
              'This rule references a missing, inactive, read-only or unavailable branch/service. Close the editor to preserve it, or restore the referenced records and permission before changing its price or dates.',
            )}
            title={t('Price rule cannot be saved')}
            tone="info"
          />
        )}

        <form className="editor-form branch-price-form" onSubmit={handleSubmit}>
          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'branchId')}
              htmlFor="branch-price-branch"
              label={t('Branch')}
            >
              <span className="select-shell">
                <SelectInput
                  disabled={isSubmitting || isEditing}
                  id="branch-price-branch"
                  onChange={(event) => update('branchId', event.target.value)}
                  required
                  value={draft.branchId}
                >
                  <option value="">{t('Select branch')}</option>
                  {selectableBranches.map((branch) => (
                    <option key={branch.id} value={branch.id}>
                      {branch.name} ({branch.code})
                      {!branch.isActive
                        ? ` — ${t('Inactive')}`
                        : branch.canManage
                          ? ''
                          : ` — ${t('Read only')}`}
                    </option>
                  ))}
                </SelectInput>
              </span>
            </Field>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'serviceId')}
              htmlFor="branch-price-service"
              label={t('Service')}
            >
              <span className="select-shell">
                <SelectInput
                  disabled={isSubmitting || isEditing}
                  id="branch-price-service"
                  onChange={(event) => update('serviceId', event.target.value)}
                  required
                  value={draft.serviceId}
                >
                  <option value="">{t('Select service')}</option>
                  {selectableServices.map((service) => (
                    <option key={service.id} value={service.id}>
                      {service.nameEnglish} ({service.code})
                      {service.isActive && service.isCategoryActive ? '' : ` — ${t('Inactive')}`}
                    </option>
                  ))}
                </SelectInput>
              </span>
            </Field>
          </div>

          <div className="branch-price-comparison">
            <span>
              <small>{t('Salon default')}</small>
              <strong>
                {options.currencySymbol}{' '}
                {(selectedService?.defaultPrice ?? 0).toFixed(options.currencyDecimalDigits)}
              </strong>
            </span>
            <Icon name="arrow" size={20} />
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'price')}
              htmlFor="branch-price-value"
              label={t('Branch price ({currency})', { currency: options.currencyCode })}
            >
              <TextInput
                disabled={isSubmitting}
                id="branch-price-value"
                min="0"
                onChange={(event) => update('price', event.target.value)}
                required
                step={10 ** -options.currencyDecimalDigits}
                type="number"
                value={draft.price}
              />
            </Field>
          </div>

          <div className="form-grid form-grid--two">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'effectiveFrom')}
              htmlFor="branch-price-from"
              label={t('Effective from')}
            >
              <TextInput
                disabled={isSubmitting}
                id="branch-price-from"
                onChange={(event) => update('effectiveFrom', event.target.value)}
                required
                type="date"
                value={draft.effectiveFrom}
              />
            </Field>
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'effectiveTo')}
              htmlFor="branch-price-to"
              label={t('Effective to')}
              optional
            >
              <TextInput
                disabled={isSubmitting}
                id="branch-price-to"
                min={draft.effectiveFrom || undefined}
                onChange={(event) => update('effectiveTo', event.target.value)}
                type="date"
                value={draft.effectiveTo}
              />
            </Field>
          </div>

          <InlineAlert
            message={t(
              'Overlapping active price periods for the same branch and service are blocked.',
            )}
            title={t('Date-range protection')}
            tone="info"
          />

          <footer className="editor-panel__actions">
            <ActionButton
              disabled={isSubmitting}
              onClick={requestClose}
              type="button"
              variant="ghost"
            >
              {t('Cancel')}
            </ActionButton>
            <ActionButton disabled={hasBlockedSelection} isLoading={isSubmitting} type="submit">
              {value ? t('Save price') : t('Create price')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}
