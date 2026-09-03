import {
  IndexCell,
  IndexRow,
  IndexTable,
  StatusBadge,
  type StatusTone,
} from '../../shared/AdminSystem';
import { ActionButton, Icon } from '../../shared/ui';
import type { AppointmentSummary } from './appointmentTypes';

type Translate = (key: string) => string;

interface AppointmentCollectionProps {
  appointments: AppointmentSummary[];
  locale: string;
  onOpen: (id: number) => void;
  t: Translate;
}

interface CalendarWorkspaceProps extends Omit<AppointmentCollectionProps, 'appointments'> {
  appointments: Map<string, AppointmentSummary[]>;
  dates: string[];
}

export function CalendarWorkspace({
  appointments,
  dates,
  locale,
  onOpen,
  t,
}: CalendarWorkspaceProps) {
  return (
    <section
      aria-label={t('Appointment calendar')}
      className={`appointments-calendar${appointments.size === 0 ? ' is-empty' : ''}`}
    >
      {dates.map((date) => {
        const items = appointments.get(date) ?? [];
        return (
          <article className="appointments-day" key={date}>
            <header>
              <div>
                <strong>{formatWeekday(date, locale)}</strong>
                <span>{formatDate(date, locale)}</span>
              </div>
              <small>{items.length}</small>
            </header>
            <div className="appointments-day__body">
              {items.length > 0 ? (
                items.map((appointment) => (
                  <ActionButton
                    className={`appointment-card status-${statusClass(appointment.status)}`}
                    key={appointment.id}
                    onClick={() => onOpen(appointment.id)}
                    type="button"
                  >
                    <span className="appointment-card__time">
                      {trimTime(appointment.localStartTime)}
                    </span>
                    <strong>{appointment.customerDisplayName}</strong>
                    <small>
                      {appointment.serviceCount} {t('services')} ·{' '}
                      {appointment.employeeNames.join(', ') || t('Unassigned')}
                    </small>
                    <StatusBadge tone={appointmentTone(appointment.status)}>
                      {t(statusLabel(appointment.status))}
                    </StatusBadge>
                  </ActionButton>
                ))
              ) : (
                <div className="appointments-day__empty">{t('No appointments')}</div>
              )}
            </div>
          </article>
        );
      })}
    </section>
  );
}

export function AppointmentList({ appointments, locale, onOpen, t }: AppointmentCollectionProps) {
  return (
    <IndexTable
      ariaLabel={t('Appointments')}
      columns="minmax(155px, .8fr) minmax(220px, 1.15fr) 90px minmax(180px, 1fr) 110px 80px"
      empty={
        <div>
          <Icon name="calendar" size={34} />
          <strong>{t('No appointments found')}</strong>
          <p>{t('Change the filters or create a new appointment.')}</p>
        </div>
      }
      headers={[t('Time'), t('Customer'), t('Services'), t('Employees'), t('Status'), t('Action')]}
    >
      {appointments.map((appointment) => (
        <IndexRow key={appointment.id} onClick={() => onOpen(appointment.id)}>
          <IndexCell>
            <strong>{formatDate(appointment.localAppointmentDate, locale)}</strong>
            <small>
              {trimTime(appointment.localStartTime)}–{trimTime(appointment.localEndTime)}
            </small>
          </IndexCell>
          <IndexCell>
            <strong>{appointment.customerDisplayName}</strong>
            <small>{appointment.customerMobile || appointment.appointmentNumber}</small>
          </IndexCell>
          <IndexCell className="is-numeric">{appointment.serviceCount}</IndexCell>
          <IndexCell>{appointment.employeeNames.join(', ') || t('Unassigned')}</IndexCell>
          <IndexCell>
            <StatusBadge tone={appointmentTone(appointment.status)}>
              {t(statusLabel(appointment.status))}
            </StatusBadge>
          </IndexCell>
          <IndexCell className="resource-index__actions">
            <ActionButton
              onClick={(event) => {
                event.stopPropagation();
                onOpen(appointment.id);
              }}
              type="button"
            >
              {t('Open')}
            </ActionButton>
          </IndexCell>
        </IndexRow>
      ))}
    </IndexTable>
  );
}

interface AppointmentPaginationProps {
  onChange: (page: number) => void;
  page: number;
  t: Translate;
  totalPages: number;
}

export function AppointmentPagination({
  onChange,
  page,
  t,
  totalPages,
}: AppointmentPaginationProps) {
  return (
    <nav aria-label={t('Appointment pages')} className="resource-index__pagination">
      <ActionButton disabled={page <= 1} onClick={() => onChange(page - 1)} variant="secondary">
        {t('Previous')}
      </ActionButton>
      <span>
        {t('Page')} {page} / {totalPages}
      </span>
      <ActionButton
        disabled={page >= totalPages}
        onClick={() => onChange(page + 1)}
        variant="secondary"
      >
        {t('Next')}
      </ActionButton>
    </nav>
  );
}

function appointmentTone(status: string): StatusTone {
  if (status === 'COMPLETED') return 'success';
  if (status === 'CANCELLED' || status === 'NO_SHOW') return 'critical';
  if (status === 'CHECKED_IN' || status === 'IN_SERVICE') return 'warning';
  if (status === 'CONFIRMED') return 'info';
  return 'neutral';
}

function statusClass(status: string): string {
  return status.toLowerCase().replaceAll('_', '-');
}

function statusLabel(status: string): string {
  return status
    .replaceAll('_', ' ')
    .toLowerCase()
    .replace(/\b\w/g, (value) => value.toUpperCase());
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

function formatWeekday(value: string, locale: string): string {
  const date = new Date(`${value}T00:00:00`);
  return new Intl.DateTimeFormat(locale === 'ar' ? 'ar' : 'en', { weekday: 'short' }).format(date);
}
