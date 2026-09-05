import { useEffect, useMemo, useRef, useState } from 'react';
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
import { postLoyaltyMovement } from './loyaltyApi';
import {
  createLoyaltyIdempotencyKey,
  createMovementDraft,
  type LoyaltyAccountSummary,
  type LoyaltyMovementDraft,
  type LoyaltyMovementType,
  type LoyaltyOptions,
  type LoyaltyTransaction,
} from './loyaltyTypes';

interface LoyaltyMovementDialogProps {
  token: string;
  account: LoyaltyAccountSummary;
  options: LoyaltyOptions;
  type: LoyaltyMovementType;
  onClose: () => void;
  onSaved: (transaction: LoyaltyTransaction) => void;
}

export function LoyaltyMovementDialog({
  token,
  account,
  options,
  type,
  onClose,
  onSaved,
}: LoyaltyMovementDialogProps) {
  const { t } = useLocale();
  // Dialog copy local object me duplicate nahi hoti; sab labels central localization source se resolve hote hain.
  const copy = movementCopy(type, t);
  const [draft, setDraft] = useState<LoyaltyMovementDraft>(() => createMovementDraft(options));
  const [idempotencyKey] = useState(() => createLoyaltyIdempotencyKey(type));
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const submitLock = useRef(false);

  const adjustableBranches = useMemo(
    () => options.branches.filter((branch) => branch.isActive && branch.canAdjust),
    [options.branches],
  );
  const parsedPoints = Number.parseInt(draft.points, 10);
  const pointsAreValid =
    Number.isSafeInteger(parsedPoints) &&
    parsedPoints >= -1_000_000_000 &&
    parsedPoints <= 1_000_000_000 &&
    (type === 'ADJUSTMENT' ? parsedPoints !== 0 : parsedPoints > 0);
  const canSubmit = draft.branchId.length > 0 && pointsAreValid && draft.reason.trim().length >= 3;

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

  function updateDraft(change: Partial<LoyaltyMovementDraft>) {
    setError(null);
    setDraft((current) => ({ ...current, ...change }));
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current || !canSubmit) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);

    try {
      const transaction = await postLoyaltyMovement(
        token,
        account.customerId,
        type,
        draft,
        idempotencyKey,
      );
      onSaved(transaction);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to record {type} transaction', { type: type.toLowerCase() })),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  const pointsFieldName = type === 'ADJUSTMENT' ? 'pointsDelta' : 'points';

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={requestClose}>
      <section
        aria-busy={isSubmitting}
        aria-labelledby="loyalty-movement-title"
        aria-modal="true"
        className="editor-panel editor-panel--compact loyalty-dialog"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Immutable points ledger')}</span>
            <h2 id="loyalty-movement-title">{copy.title}</h2>
            <p>{copy.description}</p>
          </div>
          <ActionButton
            aria-label={t('Close loyalty transaction dialog')}
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        {error && <InlineAlert title={error.title} message={error.message} />}

        <div className="loyalty-dialog__customer">
          <span className="avatar">{account.customerName.slice(0, 1).toUpperCase()}</span>
          <span>
            <strong>{account.customerName}</strong>
            <small>
              {account.customerCode} · {account.customerMobile}
            </small>
          </span>
          <span>
            <small>{t('Current balance')}</small>
            <strong>
              {account.currentPoints.toLocaleString()} {t('pts')}
            </strong>
          </span>
        </div>

        <form className="editor-form loyalty-dialog__form" onSubmit={handleSubmit}>
          <Field
            error={getFieldError(error?.fieldErrors ?? {}, 'branchId')}
            htmlFor="loyalty-branch"
            label={t('Branch')}
          >
            <span className="select-shell">
              <SelectInput
                disabled={isSubmitting}
                id="loyalty-branch"
                onChange={(event) => updateDraft({ branchId: event.target.value })}
                required
                value={draft.branchId}
              >
                <option value="">{t('Select an authorized branch')}</option>
                {adjustableBranches.map((branch) => (
                  <option key={branch.id} value={branch.id}>
                    {branch.name} · {branch.code}
                  </option>
                ))}
              </SelectInput>
            </span>
          </Field>

          <Field
            error={getFieldError(error?.fieldErrors ?? {}, pointsFieldName)}
            hint={type === 'ADJUSTMENT' ? t('Use a minus sign to deduct points.') : undefined}
            htmlFor="loyalty-points"
            label={copy.pointsLabel}
          >
            <TextInput
              disabled={isSubmitting}
              id="loyalty-points"
              inputMode="numeric"
              max="1000000000"
              min={type === 'ADJUSTMENT' ? '-1000000000' : '1'}
              onChange={(event) => updateDraft({ points: event.target.value })}
              placeholder={type === 'ADJUSTMENT' ? t('Example: -25 or 50') : t('Example: 100')}
              required
              step="1"
              type="number"
              value={draft.points}
            />
          </Field>

          <Field
            error={getFieldError(error?.fieldErrors ?? {}, 'reason')}
            htmlFor="loyalty-reason"
            label={t('Reason')}
          >
            <TextAreaInput
              className="textarea-input"
              disabled={isSubmitting}
              id="loyalty-reason"
              maxLength={500}
              minLength={3}
              onChange={(event) => updateDraft({ reason: event.target.value })}
              placeholder={t('Explain why this points transaction is being recorded')}
              required
              rows={4}
              value={draft.reason}
            />
          </Field>

          <div className="loyalty-dialog__reference-grid">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'referenceType')}
              htmlFor="loyalty-reference-type"
              label={t('Reference type')}
              optional
            >
              <TextInput
                disabled={isSubmitting}
                id="loyalty-reference-type"
                maxLength={80}
                onChange={(event) => updateDraft({ referenceType: event.target.value })}
                placeholder="CUSTOMER_CARE"
                value={draft.referenceType}
              />
            </Field>
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'referenceId')}
              htmlFor="loyalty-reference-id"
              label={t('Reference ID')}
              optional
            >
              <TextInput
                disabled={isSubmitting}
                id="loyalty-reference-id"
                maxLength={160}
                onChange={(event) => updateDraft({ referenceId: event.target.value })}
                placeholder="case-001"
                value={draft.referenceId}
              />
            </Field>
          </div>

          <InlineAlert
            message={t(
              'Saving creates a new immutable ledger row. Existing transactions and balances are never edited directly.',
            )}
            title={t('Ledger protection')}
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
            <ActionButton disabled={!canSubmit} isLoading={isSubmitting} type="submit">
              {copy.action}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}

function movementCopy(
  type: LoyaltyMovementType,
  t: (source: string, values?: Record<string, string | number>) => string,
) {
  switch (type) {
    case 'EARN':
      return {
        title: t('Earn loyalty points'),
        action: t('Add points'),
        description: t('Create a manual positive points entry for this customer.'),
        pointsLabel: t('Points to add'),
      };
    case 'REDEEM':
      return {
        title: t('Redeem loyalty points'),
        action: t('Redeem points'),
        description: t('Deduct points while preserving the immutable ledger history.'),
        pointsLabel: t('Points to redeem'),
      };
    case 'EXPIRE':
      return {
        title: t('Expire loyalty points'),
        action: t('Expire points'),
        description: t(
          'Record an approved manual expiry. Automatic expiry jobs are not active yet.',
        ),
        pointsLabel: t('Points to expire'),
      };
    default:
      return {
        title: t('Adjust loyalty points'),
        action: t('Save adjustment'),
        description: t('Use a positive or negative signed value for an audited correction.'),
        pointsLabel: t('Signed points adjustment'),
      };
  }
}
