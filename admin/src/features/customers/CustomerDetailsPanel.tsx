import { useEffect, useState } from 'react';
import { adminLocaleTag } from '../../app/localeFormatting';
import { useLocale } from '../../app/LocaleProvider';
import { Icon, ActionButton } from '../../shared/ui';
import type { Customer, CustomerOptions } from './customerTypes';
import { issueCustomerAppActivation } from './customersApi';
import { ApiError } from '../../core/apiClient';

interface CustomerDetailsPanelProps {
  customer: Customer;
  options: CustomerOptions;
  canManage: boolean;
  onClose: () => void;
  onEdit: () => void;
  token: string;
}

export function CustomerDetailsPanel({
  customer,
  options,
  canManage,
  onClose,
  onEdit,
  token,
}: CustomerDetailsPanelProps) {
  const { locale, t } = useLocale();
  const localeTag = adminLocaleTag(locale);
  const [activation, setActivation] = useState<{ code: string; expiresAtUtc: string } | null>(null);
  const [activationError, setActivationError] = useState<string | null>(null);
  const [isIssuingActivation, setIsIssuingActivation] = useState(false);
  const language = options.languages.find((item) => item.code === customer.preferredLanguageCode);
  const address = [
    customer.addressLine1,
    customer.addressLine2,
    customer.locality,
    customer.administrativeArea,
    customer.postalCode,
  ].filter(Boolean);

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        onClose();
      }
    }

    window.addEventListener('keydown', handleKeyDown);
    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', handleKeyDown);
    };
  }, [onClose]);

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={onClose}>
      <section
        aria-labelledby="customer-details-title"
        aria-modal="true"
        className="customer-details-panel"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="customer-details-panel__header">
          <div className="customer-profile-heading">
            <span className="customer-avatar customer-avatar--large">
              {initials(customer.fullName)}
            </span>
            <div>
              <span className="eyebrow">{customer.code}</span>
              <h2 id="customer-details-title">{customer.fullName}</h2>
              <span className={`status-badge ${customer.isActive ? 'is-active' : ''}`}>
                {customer.isActive ? t('Active customer') : t('Inactive customer')}
              </span>
            </div>
          </div>
          <ActionButton
            aria-label={t('Close customer details')}
            className="icon-button"
            onClick={onClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        <div className="customer-details-panel__body">
          <section className="customer-detail-section">
            <h3>{t('Contact')}</h3>
            <dl className="customer-detail-grid">
              <Detail
                label={t('Mobile')}
                value={`${options.phoneCountryCode} ${customer.mobile}`}
                emptyLabel={t('Not provided')}
              />
              <Detail
                label={t('WhatsApp')}
                value={
                  customer.whatsApp ? `${options.phoneCountryCode} ${customer.whatsApp}` : null
                }
                emptyLabel={t('Not provided')}
              />
              <Detail label={t('Email')} value={customer.email} emptyLabel={t('Not provided')} />
            </dl>
          </section>

          <section className="customer-detail-section">
            <h3>{t('Profile')}</h3>
            <dl className="customer-detail-grid">
              <Detail
                label={t('Gender')}
                value={formatGender(customer.gender, t)}
                emptyLabel={t('Not provided')}
              />
              <Detail
                label={t('Date of birth')}
                value={formatDate(customer.dateOfBirth, localeTag)}
                emptyLabel={t('Not provided')}
              />
              <Detail
                label={t('Preferred language')}
                value={language ? `${language.name} — ${language.nativeName}` : null}
                emptyLabel={t('Not provided')}
              />
              <Detail
                label={t('Last visit')}
                value={formatDateTime(
                  customer.lastVisitAtUtc,
                  options.timeZoneId,
                  localeTag,
                  t('Salon timezone unavailable'),
                )}
                emptyLabel={t('Not provided')}
              />
            </dl>
          </section>

          <section className="customer-detail-section">
            <h3>{t('Address')}</h3>
            <p>{address.length > 0 ? address.join(', ') : t('No address added.')}</p>
          </section>

          <section className="customer-detail-section">
            <h3>{t('Internal notes')}</h3>
            <p className="customer-notes-copy">{customer.notes || t('No internal notes added.')}</p>
          </section>

          <section className="customer-detail-section customer-visit-placeholder">
            <Icon name="calendar" size={24} />
            <div>
              <h3>{t('Visit history')}</h3>
              <p>
                {t(
                  'Appointment and billing history will appear here when those modules are connected.',
                )}
              </p>
            </div>
          </section>

          {canManage && customer.isActive && (
            <section className="customer-detail-section">
              <h3>{t('Customer mobile app')}</h3>
              <p>
                {t(
                  'Issue a one-time activation code valid for 24 hours. A new code revokes any previous unused code.',
                )}
              </p>
              {activation && (
                <div className="customer-notes-copy">
                  <strong>{t('Activation code')}</strong>
                  <p>
                    <code>{activation.code}</code>
                  </p>
                  <small>
                    {t('Expires {date}', {
                      date:
                        formatDateTime(
                          activation.expiresAtUtc,
                          options.timeZoneId,
                          localeTag,
                          t('Salon timezone unavailable'),
                        ) ?? '',
                    })}
                  </small>
                </div>
              )}
              {activationError && (
                <p className="form-error" role="alert">
                  {activationError}
                </p>
              )}
              <ActionButton
                disabled={isIssuingActivation}
                onClick={() => void issueActivation()}
                type="button"
                variant="secondary"
              >
                {isIssuingActivation
                  ? t('Issuing code…')
                  : activation
                    ? t('Issue new code')
                    : t('Issue activation code')}
              </ActionButton>
            </section>
          )}
        </div>

        <footer className="customer-details-panel__actions">
          <ActionButton onClick={onClose} variant="ghost">
            {t('Close')}
          </ActionButton>
          {canManage && <ActionButton onClick={onEdit}>{t('Edit customer')}</ActionButton>}
        </footer>
      </section>
    </div>
  );

  async function issueActivation() {
    setIsIssuingActivation(true);
    setActivationError(null);
    try {
      const result = await issueCustomerAppActivation(token, customer.id);
      setActivation({ code: result.activationCode, expiresAtUtc: result.expiresAtUtc });
    } catch (error) {
      setActivationError(
        error instanceof ApiError ? error.message : t('Unable to issue an activation code.'),
      );
    } finally {
      setIsIssuingActivation(false);
    }
  }
}

function Detail({
  label,
  value,
  emptyLabel,
}: {
  label: string;
  value: string | null;
  emptyLabel: string;
}) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{value || emptyLabel}</dd>
    </div>
  );
}

function initials(value: string): string {
  return value
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('');
}

function formatGender(value: string | null, t: (source: string) => string): string | null {
  if (!value) return null;
  const label = value
    .toLowerCase()
    .split('_')
    .map((part) => part.charAt(0).toUpperCase() + part.slice(1))
    .join(' ');
  return t(label);
}

function formatDate(value: string | null, localeTag: string): string | null {
  if (!value) return null;
  const date = new Date(`${value}T00:00:00`);
  return Number.isNaN(date.getTime())
    ? value
    : date.toLocaleDateString(localeTag, {
        day: '2-digit',
        month: 'short',
        year: 'numeric',
      });
}

function formatDateTime(
  value: string | null,
  timeZoneId: string,
  localeTag: string,
  invalidTimeZoneLabel: string,
): string | null {
  if (!value) return null;
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;

  try {
    return date.toLocaleString(localeTag, {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      timeZone: timeZoneId,
    });
  } catch (error) {
    if (error instanceof RangeError) {
      return invalidTimeZoneLabel;
    }

    throw error;
  }
}
