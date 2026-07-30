import { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { AdminPage, StatusBadge, type StatusTone } from '../../shared/AdminSystem';
import { Icon, InlineAlert, type IconName,
  ActionButton
} from '../../shared/ui';
import type { AppointmentStatus, AppointmentSummary } from '../appointments/appointmentTypes';
import type { OperationalReport, ReportValue } from '../reports/reportTypes';
import { getDashboardSnapshot, type DashboardSnapshot } from './dashboardApi';

const emptySnapshot: DashboardSnapshot = { report: null, appointments: null, lowStock: null, errors: [] };

function isoDate(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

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
  const today = useMemo(() => isoDate(new Date()), []);
  const from = useMemo(() => {
    const date = new Date();
    date.setDate(date.getDate() - 6);
    return isoDate(date);
  }, []);

  useEffect(() => {
    if (!session || !user) return;
    let active = true;
    setIsLoading(true);
    void getDashboardSnapshot({
      token: session.accessToken,
      branchId: user.currentBranchId,
      today,
      from,
      permissions,
    }).then((result) => {
      if (active) setSnapshot(result);
    }).finally(() => {
      if (active) setIsLoading(false);
    });
    return () => { active = false; };
  }, [from, permissions, refreshKey, session, today, user]);

  const currency = useCallback((value: number) => new Intl.NumberFormat(
    locale === 'ar' ? 'ar-KW' : 'en',
    {
      style: 'currency',
      currency: snapshot.report?.currencyCode || 'INR',
      maximumFractionDigits: snapshot.report?.currencyDecimalDigits ?? 2,
    },
  ).format(value), [locale, snapshot.report]);
  const number = useCallback((value: number) => new Intl.NumberFormat(locale === 'ar' ? 'ar-KW' : 'en').format(value), [locale]);
  const todayLabel = useMemo(() => new Intl.DateTimeFormat(locale === 'ar' ? 'ar-KW' : 'en', {
    weekday: 'long', day: 'numeric', month: 'long',
  }).format(new Date()), [locale]);

  if (!session || !user) return null;

  const report = snapshot.report;
  const appointments = snapshot.appointments;
  const todaySales = report?.dailySales.find((item) => item.date === today);
  const currentBranch = user.branches.find((branch) => branch.branchId === user.currentBranchId);
  const firstName = user.fullName.split(/\s+/).filter(Boolean)[0] || t('Owner');
  const maxSales = Math.max(1, ...(report?.dailySales.map((item) => item.netSales) ?? [1]));
  return (
    <AdminPage
      badge={<><span className="status-dot" /> {currentBranch?.name || t('Current branch')}</>}
      className="live-dashboard"
      primaryAction={permissions.has('appointments.manage') ? (
        <ActionButton leadingIcon="calendar" onClick={() => navigate('/appointments')}>{t('Open schedule')}</ActionButton>
      ) : undefined}
      secondaryActions={(
        <ActionButton leadingIcon="arrow" onClick={() => setRefreshKey((value) => value + 1)} variant="secondary">
          {isLoading ? t('Refreshing...') : t('Refresh')}
        </ActionButton>
      )}
      subtitle={`${todayLabel} · ${t('Live branch overview')}`}
      title={t('Good day, {name}', { name: firstName })}
    >
      {snapshot.errors.length > 0 && (
        <InlineAlert
          message={t('Some dashboard sections could not be refreshed. Available data is still shown.')}
          title={t('Partial data')}
          tone="error"
        />
      )}

      <section aria-label={t('Today at a glance')} className="dashboard-kpis">
        <DashboardKpi icon="reports" label={t('Today net sales')} loading={isLoading} value={report ? currency(todaySales?.netSales ?? 0) : '—'} />
        <DashboardKpi detail={t('{count} invoices', { count: number(todaySales?.invoiceCount ?? 0) })} icon="customers" label={t('Today appointments')} loading={isLoading} value={appointments ? number(appointments.length) : '—'} />
        <DashboardKpi detail={t('Needs attention now')} icon="services" label={t('In service')} loading={isLoading} value={appointments ? number(appointments.filter((item) => item.status === 'IN_SERVICE').length) : '—'} tone="info" />
        <DashboardKpi detail={t('At or below reorder level')} icon="alert" label={t('Low stock')} loading={isLoading} value={snapshot.lowStock ? number(snapshot.lowStock.length) : report ? number(report.lowStockProductCount) : '—'} tone={(snapshot.lowStock?.length ?? report?.lowStockProductCount ?? 0) > 0 ? 'warning' : 'success'} />
      </section>

      <div className="dashboard-primary-grid">
        <DashboardSection action={permissions.has('appointments.view') ? <ActionButton onClick={() => navigate('/appointments')} variant="ghost">{t('View schedule')}</ActionButton> : undefined} subtitle={t('Current branch schedule')} title={t("Today's appointments")}>
          <AppointmentList appointments={appointments} isLoading={isLoading} onOpen={() => navigate('/appointments')} t={t} />
        </DashboardSection>

        <DashboardSection action={permissions.has('reports.view') ? <ActionButton onClick={() => navigate('/reports')} variant="ghost">{t('Full report')}</ActionButton> : undefined} subtitle={t('Net sales for the last 7 days')} title={t('Sales trend')}>
          <SalesChart currency={currency} isLoading={isLoading} locale={locale} maxSales={maxSales} report={report} />
        </DashboardSection>

        <DashboardSection subtitle={t('Revenue by payment method')} title={t('Payment mix')}>
          <PaymentMix currency={currency} items={report?.paymentMethods ?? null} loading={isLoading} />
        </DashboardSection>
      </div>

      <section aria-label={t('Operational signals')} className="dashboard-signal-strip">
        <Signal label={t('Checked in')} value={appointments?.filter((item) => item.status === 'CHECKED_IN').length ?? null} />
        <Signal label={t('Confirmed')} value={appointments?.filter((item) => item.status === 'CONFIRMED').length ?? null} />
        <Signal critical label={t('Cancelled / no-show')} value={appointments ? appointments.filter((item) => item.status === 'CANCELLED' || item.status === 'NO_SHOW').length : null} />
        <Signal critical={(report?.refunds ?? 0) > 0} label={t('7-day refunds')} textValue={report ? currency(report.refunds) : '—'} />
      </section>

      <div className="dashboard-secondary-grid">
        <DashboardSection subtitle={t('Highest revenue services')} title={t('Top services')}>
          <RankedList currency={currency} emptyLabel={t('No service sales yet')} items={report?.topServices ?? null} loading={isLoading} />
        </DashboardSection>
        <DashboardSection action={permissions.has('inventory.view') ? <ActionButton onClick={() => navigate('/inventory')} variant="ghost">{t('Open inventory')}</ActionButton> : undefined} subtitle={t('Items requiring replenishment')} title={t('Stock alerts')}>
          <StockList items={snapshot.lowStock} loading={isLoading} t={t} />
        </DashboardSection>
      </div>
    </AdminPage>
  );
}

function DashboardKpi({ label, value, detail, icon, loading, tone = 'neutral' }: { label: string; value: string; detail?: string; icon: IconName; loading: boolean; tone?: StatusTone }) {
  return <article className={`dashboard-kpi dashboard-kpi--${tone}`}><span className="dashboard-kpi__icon"><Icon name={icon} size={18} /></span><div><span>{label}</span><strong className={loading ? 'dashboard-skeleton' : ''}>{loading ? '000' : value}</strong>{detail && <small>{detail}</small>}</div></article>;
}

function DashboardSection({ title, subtitle, action, children }: { title: string; subtitle: string; action?: React.ReactNode; children: React.ReactNode }) {
  return <section className="dashboard-panel"><header><div><h2>{title}</h2><p>{subtitle}</p></div>{action}</header>{children}</section>;
}

function AppointmentList({ appointments, isLoading, onOpen, t }: { appointments: AppointmentSummary[] | null; isLoading: boolean; onOpen: () => void; t: (key: string, values?: Record<string, string | number>) => string }) {
  if (isLoading) return <div className="dashboard-list-loading"><span /><span /><span /></div>;
  if (appointments === null) return <EmptyState icon="lock" text={t('Appointment access is not available for this role.')} />;
  if (appointments.length === 0) return <EmptyState icon="calendar" text={t('No appointments scheduled for today.')} />;
  return <div className="dashboard-appointment-list">{appointments.slice(0, 7).map((item) => <ActionButton className="dashboard-appointment-row" key={item.id} onClick={onOpen} type="button"><time>{item.localStartTime.slice(0, 5)}</time><span className="dashboard-customer"><strong>{item.customerDisplayName || t('Walk-in customer')}</strong><small>{item.employeeNames.join(', ') || t('Unassigned')} · {t('{count} services', { count: item.serviceCount })}</small></span><StatusBadge tone={statusTone(item.status)}>{t(item.status.replaceAll('_', ' '))}</StatusBadge></ActionButton>)}</div>;
}

function SalesChart({ report, isLoading, currency, locale, maxSales }: { report: OperationalReport | null; isLoading: boolean; currency: (value: number) => string; locale: string; maxSales: number }) {
  if (isLoading) return <div className="dashboard-chart dashboard-chart--loading" />;
  if (!report) return <EmptyState icon="lock" text="Reporting access is not available for this role." />;
  if (report.dailySales.length === 0) return <EmptyState icon="reports" text="No sales recorded in this period." />;
  return <><div className="dashboard-chart">{report.dailySales.map((item) => <div className="dashboard-chart__day" key={item.date}><span className="dashboard-chart__value">{currency(item.netSales)}</span><div className="dashboard-chart__track"><span style={{ height: `${Math.max(item.netSales > 0 ? 8 : 2, (item.netSales / maxSales) * 100)}%` }} /></div><small>{new Intl.DateTimeFormat(locale === 'ar' ? 'ar-KW' : 'en', { weekday: 'short' }).format(new Date(`${item.date}T12:00:00`))}</small></div>)}</div><div className="dashboard-chart-total"><span>Total sales (7 days)</span><strong>{currency(report.netSales)}</strong></div></>;
}

const paymentColors = ['#16865f', '#64c8ac', '#a6d98e', '#d9dfdc', '#e5ad48'];

function PaymentMix({ items, loading, currency }: { items: ReportValue[] | null; loading: boolean; currency: (value: number) => string }) {
  if (loading) return <div className="dashboard-list-loading"><span /><span /><span /></div>;
  if (items === null) return <EmptyState icon="lock" text="Reporting access is not available for this role." />;
  if (items.length === 0) return <EmptyState icon="reports" text="No payment data yet" />;
  const total = items.reduce((sum, item) => sum + item.value, 0);
  let cursor = 0;
  const stops = items.slice(0, 5).map((item, index) => {
    const start = cursor;
    cursor += total > 0 ? (item.value / total) * 100 : 0;
    return `${paymentColors[index]} ${start}% ${cursor}%`;
  }).join(', ');
  return <div className="dashboard-payment"><div className="dashboard-payment__donut" style={{ background: `conic-gradient(${stops})` }}><div><strong>{currency(total)}</strong><small>Total</small></div></div><ol>{items.slice(0, 5).map((item, index) => <li key={item.code}><i style={{ background: paymentColors[index] }} /><span><strong>{item.code.replaceAll('_', ' ')}</strong><small>{total > 0 ? Math.round((item.value / total) * 100) : 0}%</small></span><b>{currency(item.value)}</b></li>)}</ol></div>;
}

function Signal({ label, value, textValue, critical = false }: { label: string; value?: number | null; textValue?: string; critical?: boolean }) {
  return <div className={critical ? 'is-critical' : ''}><span>{label}</span><strong>{textValue ?? (value === null || value === undefined ? '—' : value)}</strong></div>;
}

function RankedList({ items, loading, currency, emptyLabel }: { items: ReportValue[] | null; loading: boolean; currency: (value: number) => string; emptyLabel: string }) {
  if (loading) return <div className="dashboard-list-loading"><span /><span /><span /></div>;
  if (items === null) return <EmptyState icon="lock" text="Reporting access is not available for this role." />;
  if (items.length === 0) return <EmptyState icon="reports" text={emptyLabel} />;
  const max = Math.max(1, ...items.map((item) => item.value));
  return <ol className="dashboard-ranked-list">{items.slice(0, 5).map((item, index) => <li key={item.code}><b>{index + 1}</b><div><span><strong>{item.code.replaceAll('_', ' ')}</strong><small>{currency(item.value)}</small></span><i><span style={{ width: `${(item.value / max) * 100}%` }} /></i></div></li>)}</ol>;
}

function StockList({ items, loading, t }: { items: DashboardSnapshot['lowStock']; loading: boolean; t: (key: string, values?: Record<string, string | number>) => string }) {
  if (loading) return <div className="dashboard-list-loading"><span /><span /><span /></div>;
  if (items === null) return <EmptyState icon="lock" text={t('Inventory access is not available for this role.')} />;
  if (items.length === 0) return <EmptyState icon="check" text={t('All tracked products are above reorder level.')} />;
  return <div className="dashboard-stock-list">{items.map((item) => <div key={item.productId}><span><strong>{item.productNameEnglish}</strong><small>{item.productCode} · {t('Reorder at {count}', { count: item.reorderLevel })}</small></span><StatusBadge tone="warning">{item.availableQuantity} {item.unitOfMeasure}</StatusBadge></div>)}</div>;
}

function EmptyState({ icon, text }: { icon: IconName; text: string }) {
  return <div className="dashboard-empty"><Icon name={icon} size={20} /><span>{text}</span></div>;
}
