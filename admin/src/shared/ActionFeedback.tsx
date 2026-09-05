import { useEffect, useRef, useState } from 'react';
import { useAdminLocaleContext } from '../app/LocaleContext';
import { apiMutationFeedbackEvent, type ApiMutationFeedback } from '../core/apiClient';
import { Icon } from './ui';

type VisibleFeedback = ApiMutationFeedback & { visible: boolean };

export function ActionFeedback() {
  const { t } = useAdminLocaleContext();
  const [feedback, setFeedback] = useState<VisibleFeedback | null>(null);
  const dismissTimer = useRef<number | null>(null);

  useEffect(() => {
    function handleFeedback(event: Event) {
      const detail = (event as CustomEvent<ApiMutationFeedback>).detail;
      if (!detail) return;

      if (dismissTimer.current) window.clearTimeout(dismissTimer.current);
      setFeedback((current) =>
        current && current.id > detail.id ? current : { ...detail, visible: true },
      );

      if (detail.phase === 'success') {
        dismissTimer.current = window.setTimeout(() => {
          setFeedback((current) =>
            current?.id === detail.id ? { ...current, visible: false } : current,
          );
        }, 3500);
      }
    }

    window.addEventListener(apiMutationFeedbackEvent, handleFeedback);
    return () => {
      window.removeEventListener(apiMutationFeedbackEvent, handleFeedback);
      if (dismissTimer.current) window.clearTimeout(dismissTimer.current);
    };
  }, []);

  if (!feedback?.visible) return null;

  const isPending = feedback.phase === 'pending';
  const title = isPending
    ? t('Saving changes...')
    : feedback.phase === 'success'
      ? t('Changes saved')
      : t('Action failed');
  const message = isPending
    ? t('Please wait while your changes are being saved.')
    : feedback.phase === 'success'
      ? t('Your update was completed successfully.')
      : feedback.message || t('Please check the form and try again.');

  const dismiss = () => setFeedback((current) => (current ? { ...current, visible: false } : null));

  return (
    <div className="action-feedback-layer" role="presentation">
      <div
        aria-busy={isPending || undefined}
        aria-live={feedback.phase === 'error' ? 'assertive' : 'polite'}
        aria-modal="true"
        className={`action-feedback action-feedback--${feedback.phase}`}
        role={feedback.phase === 'error' ? 'alertdialog' : 'dialog'}
      >
        {!isPending && (
          <button
            aria-label={t('Close')}
            className="action-feedback__close"
            onClick={dismiss}
            type="button"
          >
            <Icon name="close" size={19} />
          </button>
        )}
        <span className="action-feedback__icon">
          {isPending ? (
            <span className="spinner" />
          ) : (
            <Icon name={feedback.phase === 'success' ? 'check' : 'alert'} size={30} />
          )}
        </span>
        <span className="action-feedback__copy">
          <strong>{title}</strong>
          <small>{message}</small>
        </span>
        {isPending ? (
          <span className="action-feedback__progress" aria-hidden="true" />
        ) : (
          <button autoFocus className="action-feedback__confirm" onClick={dismiss} type="button">
            {t('Okay')}
          </button>
        )}
      </div>
    </div>
  );
}
