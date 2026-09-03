import { FormCard, StatusBadge, type StatusTone } from '../../shared/AdminSystem';
import { ActionButton, Icon } from '../../shared/ui';
import type { LifecycleAction } from './appointmentsApi';
import type { AppointmentDetails, AppointmentStatus } from './appointmentTypes';

type Translate = (key: string) => string;

interface AppointmentDetailsPanelProps {
  appointment: AppointmentDetails;
  canCancel: boolean;
  canComplete: boolean;
  canManage: boolean;
  locale: string;
  onClose: () => void;
  onEdit: () => void;
  onLifecycle: (action: LifecycleAction) => void;
  saving: boolean;
  t: Translate;
}

export function AppointmentDetailsPanel({
  appointment,
  canCancel,
  canComplete,
  canManage,
  locale,
  onClose,
  onEdit,
  onLifecycle,
  saving,
  t,
}: AppointmentDetailsPanelProps) {
  const actions = lifecycleActions(appointment.status, canManage, canComplete, canCancel);
  const notes = [
    { label: t('Internal notes'), value: appointment.notes },
    { label: t('Customer notes'), value: appointment.customerNotes },
    { label: t('Cancellation reason'), value: appointment.cancellationReason },
    { label: t('No-show reason'), value: appointment.noShowReason },
  ].filter((item) => Boolean(item.value));

  return (
    <div
      className="appointment-overlay"
      onMouseDown={(event) => event.target === event.currentTarget && onClose()}
      role="presentation"
    >
      <section
        aria-label={t('Appointment details')}
        aria-modal="true"
        className="appointment-modal appointment-details"
        role="dialog"
      >
        <header className="appointment-modal__header">
          <div>
            <span className="eyebrow">{appointment.appointmentNumber}</span>
            <h2>{appointment.customerDisplayName}</h2>
            <p>
              {formatDate(appointment.localAppointmentDate, locale)} ·{' '}
              {trimTime(appointment.localStartTime)}–{trimTime(appointment.localEndTime)} ·{' '}
              {appointment.branchName}
            </p>
          </div>
          <ActionButton aria-label={t('Close')} onClick={onClose} type="button">
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        <div className="appointment-detail-grid">
          <div>
            <small>{t('Status')}</small>
            <StatusBadge tone={appointmentTone(appointment.status)}>
              {t(statusLabel(appointment.status))}
            </StatusBadge>
          </div>
          <div>
            <small>{t('Source')}</small>
            <strong>{t(sourceLabel(appointment.source))}</strong>
          </div>
          <div>
            <small>{t('Contact')}</small>
            <strong>
              {appointment.customerMobile || appointment.guestMobileNormalized || '—'}
            </strong>
          </div>
          <div>
            <small>{t('Timezone')}</small>
            <strong>{appointment.timeZoneId}</strong>
          </div>
        </div>

        <FormCard title={t('Services and employees')}>
          <div className="appointment-service-summary-list">
            {appointment.services.map((service) => (
              <article className="appointment-service-summary" key={service.id}>
                <div>
                  <strong>
                    {locale === 'ar' ? service.serviceNameArabic : service.serviceNameEnglish}
                  </strong>
                  <small>
                    {service.durationMinutes} {t('minutes')} · {service.unitPrice}
                  </small>
                </div>
                <span>
                  {service.employees
                    .map((employee) =>
                      locale === 'ar' ? employee.employeeNameArabic : employee.employeeNameEnglish,
                    )
                    .join(', ')}
                </span>
              </article>
            ))}
          </div>
        </FormCard>

        {notes.length > 0 && (
          <FormCard title={t('Notes')}>
            <div className="appointment-note-list">
              {notes.map((note) => (
                <div key={note.label}>
                  <small>{note.label}</small>
                  <p>{note.value}</p>
                </div>
              ))}
            </div>
          </FormCard>
        )}

        <FormCard title={t('Status history')}>
          <div className="appointment-timeline">
            {appointment.statusHistory.map((item) => (
              <div key={item.id}>
                <span />
                <div>
                  <strong>{t(statusLabel(item.toStatus))}</strong>
                  <small>
                    {formatDateTime(item.changedAtUtc, locale, appointment.timeZoneId)}
                    {item.reason ? ` · ${item.reason}` : ''}
                  </small>
                </div>
              </div>
            ))}
          </div>
        </FormCard>

        <footer className="appointment-modal__footer">
          {canManage && !isTerminal(appointment.status) && (
            <ActionButton disabled={saving} onClick={onEdit} variant="secondary">
              {t('Edit appointment')}
            </ActionButton>
          )}
          <div className="appointment-lifecycle-actions">
            {actions.map((action) => (
              <ActionButton
                disabled={saving}
                key={action}
                onClick={() => onLifecycle(action)}
                variant={action === 'cancel' || action === 'no-show' ? 'ghost' : 'primary'}
              >
                {t(lifecycleLabel(action))}
              </ActionButton>
            ))}
          </div>
        </footer>
      </section>
    </div>
  );
}

function lifecycleActions(
  status: AppointmentStatus,
  canManage: boolean,
  canComplete: boolean,
  canCancel: boolean,
): LifecycleAction[] {
  const actions: LifecycleAction[] = [];
  if (canManage && status === 'BOOKED') actions.push('confirm');
  if (canManage && (status === 'BOOKED' || status === 'CONFIRMED')) actions.push('check-in');
  if (canManage && status === 'CHECKED_IN') actions.push('start');
  if (canComplete && status === 'IN_SERVICE') actions.push('complete');
  if (canCancel && !isTerminal(status)) actions.push('cancel');
  if (canCancel && (status === 'BOOKED' || status === 'CONFIRMED')) actions.push('no-show');
  return actions;
}

function isTerminal(status: AppointmentStatus): boolean {
  return status === 'COMPLETED' || status === 'CANCELLED' || status === 'NO_SHOW';
}

function statusLabel(status: string): string {
  return status
    .replaceAll('_', ' ')
    .toLowerCase()
    .replace(/\b\w/g, (value) => value.toUpperCase());
}

function sourceLabel(source: string): string {
  return source
    .replaceAll('_', ' ')
    .toLowerCase()
    .replace(/\b\w/g, (value) => value.toUpperCase());
}

function lifecycleLabel(action: LifecycleAction): string {
  return {
    confirm: 'Confirm',
    'check-in': 'Check in',
    start: 'Start service',
    complete: 'Complete',
    cancel: 'Cancel appointment',
    'no-show': 'Mark no-show',
  }[action];
}

function appointmentTone(status: string): StatusTone {
  if (status === 'COMPLETED') return 'success';
  if (status === 'CANCELLED' || status === 'NO_SHOW') return 'critical';
  if (status === 'CHECKED_IN' || status === 'IN_SERVICE') return 'warning';
  if (status === 'CONFIRMED') return 'info';
  return 'neutral';
}

function trimTime(value: string): string {
  return value?.slice(0, 5) ?? '';
}

function formatDate(value: string, locale: string): string {
  const date = new Date(`${value}T00:00:00`);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(locale === 'ar' ? 'ar' : 'en', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  }).format(date);
}

function formatDateTime(value: string, locale: string, timeZone: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  try {
    return new Intl.DateTimeFormat(locale === 'ar' ? 'ar' : 'en', {
      dateStyle: 'medium',
      timeStyle: 'short',
      timeZone,
    }).format(date);
  } catch {
    return date.toLocaleString();
  }
}
