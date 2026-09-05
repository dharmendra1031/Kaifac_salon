import { useEffect, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import { Field, Icon, InlineAlert, ActionButton, TextAreaInput } from '../../shared/ui';
import { cancelMembershipSubscription } from './membershipSubscriptionsApi';
import type { MembershipSubscription } from './membershipSubscriptionTypes';

interface MembershipSubscriptionCancelDialogProps {
  token: string;
  value: MembershipSubscription;
  onClose: () => void;
  onSaved: (value: MembershipSubscription) => void;
}

export function MembershipSubscriptionCancelDialog({
  token,
  value,
  onClose,
  onSaved,
}: MembershipSubscriptionCancelDialogProps) {
  const { t } = useLocale();
  const [reason, setReason] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const submitLock = useRef(false);
  const canSubmit = reason.trim().length >= 3;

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

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current || !canSubmit) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);

    try {
      const saved = await cancelMembershipSubscription(token, value, reason);
      onSaved(saved);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to cancel membership subscription')),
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
        aria-labelledby="membership-cancel-title"
        aria-modal="true"
        className="editor-panel editor-panel--compact membership-cancel-dialog"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Membership lifecycle')}</span>
            <h2 id="membership-cancel-title">{t('Cancel subscription')}</h2>
            <p>
              {t(
                'Cancel {customer}’s {plan} membership. The purchase snapshot and audit history will remain available.',
                {
                  customer: value.customerName,
                  plan: value.planNameEnglish,
                },
              )}
            </p>
          </div>
          <ActionButton
            aria-label={t('Close cancellation dialog')}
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
            error={getFieldError(error?.fieldErrors ?? {}, 'reason')}
            htmlFor="membership-cancel-reason"
            label={t('Cancellation reason')}
          >
            <TextAreaInput
              autoFocus
              className="textarea-input"
              disabled={isSubmitting}
              id="membership-cancel-reason"
              maxLength={500}
              minLength={3}
              onChange={(event) => setReason(event.target.value)}
              placeholder={t('Explain why this subscription is being cancelled')}
              required
              rows={5}
              value={reason}
            />
          </Field>

          <InlineAlert
            message={t(
              'Expired memberships cannot be cancelled. A cancelled membership cannot be renewed.',
            )}
            title={t('Lifecycle rule')}
            tone="info"
          />

          <footer className="editor-panel__actions">
            <ActionButton
              disabled={isSubmitting}
              onClick={requestClose}
              type="button"
              variant="ghost"
            >
              {t('Keep subscription')}
            </ActionButton>
            <ActionButton disabled={!canSubmit} isLoading={isSubmitting} type="submit">
              {t('Cancel subscription')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}
