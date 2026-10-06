import { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { administrationConsolePermissions } from '../../core/permissions';
import { adminLocaleTag } from '../../app/localeFormatting';
import { useLocale } from '../../app/LocaleProvider';
import { AdminPage, FilterBar, StatusBadge, type StatusTone } from '../../shared/AdminSystem';
import { addBusinessDays, businessDateValue } from '../../shared/businessDate';
import { Icon, InlineAlert, SelectInput, type IconName, ActionButton } from '../../shared/ui';
import type { AppointmentStatus, AppointmentSummary } from '../appointments/appointmentTypes';
import type { OperationalReport } from '../reports/reportTypes';
import { getDashboardSnapshot, type DashboardSnapshot } from './dashboardApi';

const emptySnapshot: DashboardSnapshot = {
  report: null,
  appointments: null,
  appointmentsEnabled: true,
  lowStock: null,
  errors: [],
};

function statusTone(status: AppointmentStatus): StatusTone {
  if (status === 'COMPLETED') return 'success';
  if (status === 'CANCELLED' || status === 'NO_SHOW') return 'critical';
  if (status === 'CHECKED_IN' || status === 'IN_SERVICE') return 'info';
  if (status === 'CONFIRMED') return 'success';
  return 'warning';
}

export function DashboardPage() {
  const navigate = useNavigate();
  const { session } = useAuth();
  const { locale, t } = useLocale();
  const [snapshot, setSnapshot] = useState(emptySnapshot);
  const [isLoading, setIsLoading] = useState(true);
  const [refreshKey, setRefreshKey] = useState(0);
  const user = session?.user;
  const permissions = useMemo(() => new Set(user?.permissions ?? []), [user?.permissions]);
  const currentBranch = useMemo(
    () => user?.branches.find((branch) => branch.branchId === user.currentBranchId),
    [user],
  );
  const branchTimeZoneId = currentBranch?.timeZoneId ?? 'UTC';
  const localeTag = adminLocaleTag(locale);

  const [selectedBranchId, setSelectedBranchId] = useState(user?.currentBranchId ?? 0);
  const selectedBranch =
    user?.branches.find((branch) => branch.branchId === selectedBranchId) ?? currentBranch;
  const [to, setTo] = useState(() => businessDateValue(branchTimeZoneId));
  const [from, setFrom] = useState(() => addBusinessDays(businessDateValue(branchTimeZoneId), -6));
  const validRange =
    /^\d{4}-\d{2}-\d{2}$/.test(from) &&
    /^\d{4}-\d{2}-\d{2}$/.test(to) &&
    from <= to &&
    Date.parse(`${to}T12:00:00Z`) - Date.parse(`${from}T12:00:00Z`) <= 366 * 86400000;

  useEffect(() => {
    if (!session || !user || !selectedBranch) return;
    if (!validRange) {
      setSnapshot(emptySnapshot);
      setIsLoading(false);
      return;
    }
    let active = true;
    setIsLoading(true);
    void getDashboardSnapshot({
      token: session.accessToken,
      branchId: selectedBranch.branchId,
      today: to,
      from,
      permissions,
    })
      .then((result) => {
        if (active) setSnapshot(result);
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });
    return () => {
      active = false;
    };
  }, [from, permissions, refreshKey, selectedBranch?.branchId, session, to, user, validRange]);

  // UI language ke saath number/date format bhi same locale follow karega.
  const currency = useCallback(
    (value: number) =>
      new Intl.NumberFormat(localeTag, {
        style: 'currency',
        currency: snapshot.report?.currencyCode || 'INR',
        maximumFractionDigits: snapshot.report?.currencyDecimalDigits ?? 2,
      }).format(value),
    [localeTag, snapshot.report],
  );
  const number = useCallback(
    (value: number) => new Intl.NumberFormat(localeTag).format(value),
    [localeTag],
  );
  if (!session || !user) return null;

  const report = snapshot.report;
  const appointments = snapshot.appointments;
  const maxSales = Math.max(1, ...(report?.dailySales.map((item) => item.netSales) ?? [1]));
  return (
    <AdminPage
      badge={
        <>
          <span className="status-dot" /> {t('Live branch')}
        </>
      }
      className="live-dashboard"
      primaryAction={
        snapshot.appointmentsEnabled && permissions.has('appointments.manage') ? (
          <ActionButton leadingIcon="calendar" onClick={() => navigate('/appointments')}>
            {t('Add new')}
          </ActionButton>
        ) : undefined
      }
      secondaryActions={
        <ActionButton
          leadingIcon="arrow"
          onClick={() => setRefreshKey((value) => value + 1)}
          variant="secondary"
        >
          {isLoading ? t('Refreshing...') : t('Refresh')}
        </ActionButton>
      }
      subtitle={`${selectedBranch?.name || t('Current branch')} · ${from} – ${to}`}
      title={t('Dashboard')}
    >
      {permissions.has('reports.view') && (
        <FilterBar summary={t('Sales by branch and date')}>
          <label>
            {t('Branch')}
            <SelectInput
              value={selectedBranch?.branchId ?? ''}
              onChange={(event) => setSelectedBranchId(Number(event.target.value))}
            >
              {user.branches.map((branch) => (
                <option key={branch.branchId} value={branch.branchId}>
                  {branch.name} · {branch.code}
                </option>
              ))}
            </SelectInput>
          </label>
          <label>
            {t('From')}
            <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
          </label>
          <label>
            {t('To')}
            <input type="date" value={to} onChange={(event) => setTo(event.target.value)} />
          </label>
        </FilterBar>
      )}
      {!validRange && (
        <InlineAlert
          title={t('Invalid date range')}
          message={t('Choose a start date on or before the end date, within 367 days.')}
          tone="error"
        />
      )}
      {snapshot.errors.length > 0 && (
        <InlineAlert message={snapshot.errors.join(' ')} title={t('Partial data')} tone="error" />
      )}

      {user.userType === 'OWNER' && (
        <DashboardSection
          subtitle={t(
            'For the first POS sale, complete these core records in order, then sign in to the POS with an account that has branch POS access.',
          )}
          title={t('Initial operating setup')}
        >
          <div className="dashboard-command-bar" aria-label={t('Initial operating setup')}>
            {permissions.has('services.view') && (
              <button onClick={() => navigate('/services')} type="button">
                <Icon name="services" size={17} />
                <span>1 · {t('Services')}</span>
              </button>
            )}
            {permissions.has('employees.view') && (
              <button onClick={() => navigate('/employees')} type="button">
                <Icon name="user" size={17} />
                <span>2 · {t('Employees')}</span>
              </button>
            )}
            {administrationConsolePermissions.some((permission) => permissions.has(permission)) && (
              <button onClick={() => navigate('/administration')} type="button">
                <Icon name="shield" size={17} />
                <span>3 · {t('POS user access')}</span>
              </button>
            )}
            {permissions.has('customers.view') && (
              <button onClick={() => navigate('/customers')} type="button">
                <Icon name="customers" size={17} />
                <span>4 · {t('Customers')}</span>
              </button>
            )}
          </div>
        </DashboardSection>
      )}

      <section aria-label={t('Today at a glance')} className="dashboard-kpis">
        <DashboardKpi
          icon="reports"
          label={t('Total net sales')}
          loading={isLoading}
          value={report ? currency(report.netSales) : '—'}
        />
        {snapshot.appointmentsEnabled && (
          <DashboardKpi
            detail={t('Current branch schedule')}
            icon="customers"
            label={t('Appointments on selected date')}
            loading={isLoading}
            value={appointments ? number(appointments.length) : '—'}
          />
        )}
        {snapshot.appointmentsEnabled && (
          <DashboardKpi
            detail={t('Needs attention now')}
            icon="services"
            label={t('In service')}
            loading={isLoading}
            value={
              appointments
                ? number(appointments.filter((item) => item.status === 'IN_SERVICE').length)
                : '—'
            }
            tone="info"
          />
        )}
        <DashboardKpi
          detail={t('At or below reorder level')}
          icon="alert"
          label={t('Low stock')}
          loading={isLoading}
          value={
            snapshot.lowStock
              ? number(snapshot.lowStock.length)
              : report
                ? number(report.lowStockProductCount)
                : '—'
          }
          tone={
            (snapshot.lowStock?.length ?? report?.lowStockProductCount ?? 0) > 0
              ? 'warning'
              : 'success'
          }
        />
      </section>

      <div className="dashboard-primary-grid">
        <DashboardSection
          action={
            permissions.has('reports.view') ? (
              <ActionButton onClick={() => navigate('/reports')} variant="ghost">
                {t('Full report')}
              </ActionButton>
            ) : undefined
          }
          isEmpty={!isLoading && (!report || report.dailySales.length === 0)}
          subtitle={`${t('Net sales')} · ${from} – ${to}`}
          title={t('Sales trend')}
        >
          <SalesChart
            currency={currency}
            isLoading={isLoading}
            localeTag={localeTag}
            maxSales={maxSales}
            report={report}
            t={t}
          />
        </DashboardSection>

        {snapshot.appointmentsEnabled && (
          <DashboardSection
            action={
              permissions.has('appointments.view') ? (
                <ActionButton onClick={() => navigate('/appointments')} variant="ghost">
                  {t('View all')}
                </ActionButton>
              ) : undefined
            }
            isEmpty={!isLoading && (!appointments || appointments.length === 0)}
            subtitle={t('Current branch schedule')}
            title={t('Attention & appointments')}
          >
            <AppointmentList
              appointments={appointments}
              isLoading={isLoading}
              onOpen={() => navigate('/appointments')}
              t={t}
            />
          </DashboardSection>
        )}
      </div>
    </AdminPage>
  );
}

function DashboardKpi({
  label,
  value,
  detail,
  icon,
  loading,
  tone = 'neutral',
}: {
  label: string;
  value: string;
  detail?: string;
  icon: IconName;
  loading: boolean;
  tone?: StatusTone;
}) {
  return (
    <article className={`dashboard-kpi dashboard-kpi--${tone}`}>
      <span className="dashboard-kpi__icon">
        <Icon name={icon} size={18} />
      </span>
      <div>
        <span>{label}</span>
        <strong className={loading ? 'dashboard-skeleton' : ''}>{loading ? '000' : value}</strong>
        {detail && <small>{detail}</small>}
      </div>
    </article>
  );
}

function DashboardSection({
  title,
  subtitle,
  action,
  children,
  isEmpty = false,
}: {
  title: string;
  subtitle: string;
  action?: React.ReactNode;
  children: React.ReactNode;
  isEmpty?: boolean;
}) {
  return (
    <section className={`dashboard-panel${isEmpty ? ' is-empty' : ''}`}>
      <header>
        <div>
          <h2>{title}</h2>
          <p>{subtitle}</p>
        </div>
        {action}
      </header>
      {children}
    </section>
  );
}

function AppointmentList({
  appointments,
  isLoading,
  onOpen,
  t,
}: {
  appointments: AppointmentSummary[] | null;
  isLoading: boolean;
  onOpen: () => void;
  t: (key: string, values?: Record<string, string | number>) => string;
}) {
  if (isLoading)
    return (
      <div className="dashboard-list-loading">
        <span />
        <span />
        <span />
      </div>
    );
  if (appointments === null)
    return (
      <EmptyState icon="lock" text={t('Appointment access is not available for this role.')} />
    );
  if (appointments.length === 0)
    return <EmptyState icon="calendar" text={t('No appointments scheduled for today.')} />;
  return (
    <div className="dashboard-appointment-list">
      {appointments.slice(0, 7).map((item) => (
        <ActionButton
          className="dashboard-appointment-row"
          key={item.id}
          onClick={onOpen}
          type="button"
        >
          <time>{item.localStartTime.slice(0, 5)}</time>
          <span className="dashboard-customer">
            <strong>{item.customerDisplayName || t('Walk-in customer')}</strong>
            <small>
              {item.employeeNames.join(', ') || t('Unassigned')} ·{' '}
              {t('{count} services', { count: item.serviceCount })}
            </small>
          </span>
          <StatusBadge tone={statusTone(item.status)}>
            {t(item.status.replaceAll('_', ' '))}
          </StatusBadge>
        </ActionButton>
      ))}
    </div>
  );
}

function SalesChart({
  report,
  isLoading,
  currency,
  localeTag,
  maxSales,
  t,
}: {
  report: OperationalReport | null;
  isLoading: boolean;
  currency: (value: number) => string;
  localeTag: string;
  maxSales: number;
  t: (key: string, values?: Record<string, string | number>) => string;
}) {
  if (isLoading) return <div className="dashboard-chart dashboard-chart--loading" />;
  // Dashboard ke fallback aur summary labels bhi locale helper se jayenge, warna Arabic/Hindi mode me English leak hota hai.
  if (!report)
    return <EmptyState icon="lock" text={t('Reporting access is not available for this role.')} />;
  if (report.dailySales.length === 0)
    return <EmptyState icon="reports" text={t('No sales recorded in this period.')} />;
  return (
    <>
      <div className="dashboard-chart">
        {report.dailySales.map((item) => (
          <div className="dashboard-chart__day" key={item.date}>
            <span className="dashboard-chart__value">{currency(item.netSales)}</span>
            <div className="dashboard-chart__track">
              <span
                style={{
                  height: `${Math.max(item.netSales > 0 ? 8 : 2, (item.netSales / maxSales) * 100)}%`,
                }}
              />
            </div>
            <small>
              {new Intl.DateTimeFormat(localeTag, { weekday: 'short' }).format(
                new Date(`${item.date}T12:00:00`),
              )}
            </small>
          </div>
        ))}
      </div>
      <div className="dashboard-chart-total">
        <span>{t('Total sales')}</span>
        <strong>{currency(report.netSales)}</strong>
      </div>
    </>
  );
}

function EmptyState({ icon, text }: { icon: IconName; text: string }) {
  return (
    <div className="dashboard-empty">
      <Icon name={icon} size={20} />
      <span>{text}</span>
    </div>
  );
}
