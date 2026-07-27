import { useEffect, useMemo, useRef, useState } from 'react';
import { ApiError, getFieldError } from '../../core/apiClient';
import { Field, Icon, InlineAlert,
  ActionButton,
  SelectInput,
  TextAreaInput
} from '../../shared/ui';
import { reverseLoyaltyTransaction } from './loyaltyApi';
import {
  createLoyaltyIdempotencyKey,
  createReversalDraft,
  type LoyaltyOptions,
  type LoyaltyReversalDraft,
  type LoyaltyTransaction,
} from './loyaltyTypes';

interface LoyaltyReversalDialogProps {
  token: string;
  options: LoyaltyOptions;
  transaction: LoyaltyTransaction;
  onClose: () => void;
  onSaved: (transaction: LoyaltyTransaction) => void;
}

export function LoyaltyReversalDialog({
  token,
  options,
  transaction,
  onClose,
  onSaved,
}: LoyaltyReversalDialogProps) {
  const [draft, setDraft] = useState<LoyaltyReversalDraft>(() =>
    createReversalDraft(options),
  );
  const [idempotencyKey] = useState(() => createLoyaltyIdempotencyKey('reversal'));
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const submitLock = useRef(false);
  const adjustableBranches = useMemo(
    () => options.branches.filter((branch) => branch.isActive && branch.canAdjust),
    [options.branches],
  );
  const canSubmit = draft.branchId.length > 0 && draft.reason.trim().length >= 3;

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

  function updateDraft(change: Partial<LoyaltyReversalDraft>) {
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
      const reversal = await reverseLoyaltyTransaction(
        token,
        transaction.id,
        draft,
        idempotencyKey,
      );
      onSaved(reversal);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to reverse loyalty transaction'),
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
        aria-labelledby="loyalty-reversal-title"
        aria-modal="true"
        className="editor-panel editor-panel--compact loyalty-dialog loyalty-reversal-dialog"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">Correct without rewriting history</span>
            <h2 id="loyalty-reversal-title">Reverse transaction</h2>
            <p>
              A new opposite ledger entry will be created. The original entry remains unchanged.
            </p>
          </div>
          <ActionButton
            aria-label="Close reversal dialog"
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        {error && <InlineAlert title={error.title} message={error.message} />}

        <div className="loyalty-reversal-summary">
          <span>
            <small>Original type</small>
            <strong>{transaction.transactionType}</strong>
          </span>
          <span>
            <small>Original movement</small>
            <strong className={transaction.pointsDelta >= 0 ? 'is-positive' : 'is-negative'}>
              {formatSignedPoints(transaction.pointsDelta)}
            </strong>
          </span>
          <span>
            <small>Reversal movement</small>
            <strong className={transaction.pointsDelta <= 0 ? 'is-positive' : 'is-negative'}>
              {formatSignedPoints(-transaction.pointsDelta)}
            </strong>
          </span>
          <span>
            <small>Customer</small>
            <strong>{transaction.customerName}</strong>
          </span>
        </div>

        <form className="editor-form loyalty-dialog__form" onSubmit={handleSubmit}>
          <Field
            error={getFieldError(error?.fieldErrors ?? {}, 'branchId')}
            htmlFor="loyalty-reversal-branch"
            label="Reversal branch"
          >
            <span className="select-shell">
              <SelectInput
                disabled={isSubmitting}
                id="loyalty-reversal-branch"
                onChange={(event) => updateDraft({ branchId: event.target.value })}
                required
                value={draft.branchId}
              >
                <option value="">Select an authorized branch</option>
                {adjustableBranches.map((branch) => (
                  <option key={branch.id} value={branch.id}>
                    {branch.name} · {branch.code}
                  </option>
                ))}
              </SelectInput>
            </span>
          </Field>

          <Field
            error={getFieldError(error?.fieldErrors ?? {}, 'reason')}
            htmlFor="loyalty-reversal-reason"
            label="Reversal reason"
          >
            <TextAreaInput
              autoFocus
              className="textarea-input"
              disabled={isSubmitting}
              id="loyalty-reversal-reason"
              maxLength={500}
              minLength={3}
              onChange={(event) => updateDraft({ reason: event.target.value })}
              placeholder="Explain why the original entry must be reversed"
              required
              rows={5}
              value={draft.reason}
            />
          </Field>

          <InlineAlert
            message="A reversal cannot itself be reversed, and each original transaction can have only one reversal."
            title="Permanent correction record"
            tone="info"
          />

          <footer className="editor-panel__actions">
            <ActionButton
              disabled={isSubmitting}
              onClick={requestClose}
              type="button"
              variant="ghost"
            >
              Keep original
            </ActionButton>
            <ActionButton disabled={!canSubmit} isLoading={isSubmitting} type="submit">
              Create reversal
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}

function formatSignedPoints(value: number): string {
  return `${value > 0 ? '+' : ''}${value.toLocaleString()} pts`;
}
