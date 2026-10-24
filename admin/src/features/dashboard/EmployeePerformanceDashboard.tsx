import { useEffect, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { adminLocaleTag } from '../../app/localeFormatting';
import { useLocale } from '../../app/LocaleProvider';
import { AdminPage, FilterBar } from '../../shared/AdminSystem';
import { businessDateValue } from '../../shared/businessDate';
import { ActionButton, InlineAlert, SelectInput } from '../../shared/ui';
import { getTabularReport } from '../reports/reportsApi';
import type { TabularReport } from '../reports/reportTypes';
import {
  summarizeEmployeePerformance,
  summarizeEmployeePerformanceDetails,
  type BranchEmployeePerformanceRows,
} from './employeePerformanceSummary';

type ViewMode = 'summary' | 'details';

export function EmployeePerformanceDashboard() {
  const { session } = useAuth();
  const { locale, t } = useLocale();
  const user = session?.user;
  const [branchId, setBranchId] = useState(0);
  const timeZone = user?.branches.find((branch) => branch.branchId === user.currentBranchId)?.timeZoneId ?? 'UTC';
  const [from, setFrom] = useState(() => businessDateValue(timeZone));
  const [to, setTo] = useState(() => businessDateValue(timeZone));
  const [view, setView] = useState<ViewMode>('summary');
  const [refresh, setRefresh] = useState(0);
  const [report, setReport] = useState<TabularReport | null>(null);
  const [branchReports, setBranchReports] = useState<BranchEmployeePerformanceRows[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const validRange = /^\d{4}-\d{2}-\d{2}$/.test(from) && /^\d{4}-\d{2}-\d{2}$/.test(to) &&
    from <= to && Date.parse(to) - Date.parse(from) <= 366 * 86400000;

  useEffect(() => {
    setBranchReports([]);
    setReport(null);
    setError('');
    const selectedBranches = session?.user.branches.filter((branch) =>
      branchId === 0 || branch.branchId === branchId) ?? [];
    if (!session || !validRange || selectedBranches.length === 0) {
      setLoading(false);
      return;
    }

    let active = true;
    setLoading(true);
    const asOfUtc = new Date().toISOString();
    const loadBranch = async (branch: typeof selectedBranches[number]) => {
      const loadPage = (page: number) => getTabularReport(
        session.accessToken, 'top-performing-staff', from, to, asOfUtc,
        page, 100, view, branch.branchId,
      );
      const first = await loadPage(1);
      const pageCount = Math.ceil(first.totalCount / Math.max(1, first.pageSize));
      const others = await Promise.all(Array.from(
        { length: Math.max(0, pageCount - 1) }, (_, index) => loadPage(index + 2),
      ));
      return {
        report: first,
        branchId: branch.branchId,
        branchName: `${branch.code} - ${branch.name}`,
        rows: [...first.rows, ...others.flatMap((item) => item.rows)],
      };
    };

    void Promise.all(selectedBranches.map(loadBranch)).then((results) => {
      if (!active) return;
      setReport(results[0].report);
      setBranchReports(results.map(({ branchId: id, branchName, rows }) =>
        ({ branchId: id, branchName, rows })));
    }).catch((reason: unknown) => {
      if (active) setError(reason instanceof Error ? reason.message : t('Unable to load reports'));
    }).finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [session, branchId, from, to, view, refresh, validRange, t]);

  if (!session || !user) return null;
  const summary = view === 'summary' ? summarizeEmployeePerformance(branchReports) : null;
  const detailSummary = view === 'details' ? summarizeEmployeePerformanceDetails(branchReports) : null;
  const detailRows = detailSummary?.details ?? [];
  const totalServices = summary?.totalServices ??
    detailSummary?.totalServices ?? 0;
  const totalGross = summary?.totalGross ??
    detailSummary?.totalGross ?? 0;
  const totalAmount = summary?.totalAmount ??
    detailSummary?.totalAmount ?? 0;
  const hasRows = view === 'summary' ? Boolean(summary?.employees.length) : detailRows.length > 0;
  const number = (value: number) => new Intl.NumberFormat(adminLocaleTag(locale)).format(value);
  const money = (value: number) => new Intl.NumberFormat(adminLocaleTag(locale), {
    style: 'currency', currency: report?.currencyCode || 'KWD',
    minimumFractionDigits: report?.currencyDecimalDigits ?? 3,
    maximumFractionDigits: report?.currencyDecimalDigits ?? 3,
  }).format(value);
  const currentBranch = user.branches.find((branch) => branch.branchId === branchId);

  return (
    <AdminPage
      title={t('Employee Performance')}
      subtitle={`${currentBranch?.name ?? t('All Branches')} · ${from} – ${to}`}
      secondaryActions={<ActionButton variant="secondary" onClick={() => setRefresh((value) => value + 1)}>{t('Refresh')}</ActionButton>}
    >
      <FilterBar summary={t('Dashboard data by branch and date')}>
        <label>{t('Branch')}
          <SelectInput value={branchId} onChange={(event) => setBranchId(Number(event.target.value))}>
            <option value={0}>{t('All Branches')}</option>
            {user.branches.map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.name} · {branch.code}</option>)}
          </SelectInput>
        </label>
        <label>{t('From')} <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} /></label>
        <label>{t('To')} <input type="date" value={to} onChange={(event) => setTo(event.target.value)} /></label>
        <label>{t('View')}
          <SelectInput value={view} onChange={(event) => setView(event.target.value as ViewMode)}>
            <option value="summary">{t('Summary')}</option>
            <option value="details">{t('Details')}</option>
          </SelectInput>
        </label>
      </FilterBar>
      {!validRange && <InlineAlert title={t('Invalid date range')} message={t('Choose a start date on or before the end date, within 367 days.')} tone="error" />}
      {error && <InlineAlert title={t('Unable to load reports')} message={error} tone="error" />}
      <section className="dashboard-kpis" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))' }}>
        {([
          [t('Total Services'), number(totalServices)],
          [t('Gross Sales'), money(totalGross)],
          [t('Net Sales'), money(totalAmount)],
        ] as const).map(([label, value]) => (
          <article className="dashboard-kpi" key={label}><div><span>{label}</span><strong>{loading ? '…' : error || !validRange ? '—' : value}</strong></div></article>
        ))}
      </section>
      <section className="dashboard-panel">
        <header><h2>{t('Employee Performance')} – {t(view === 'summary' ? 'Summary' : 'Details')}</h2></header>
        {loading ? <p>{t('Loading…')}</p> : !error && validRange && !hasRows ? <p>{t('Data not found')}</p> : null}
        {!loading && !error && hasRows && (
          <div className="reports-page"><div className="reports-sales-table-wrap">
            {view === 'summary' ? (
              <table className="reports-sales-table" style={{ textAlign: 'center' }}>
                <thead><tr><th>{t('S.No.')}</th><th>{t('Branch')}</th><th>{t('Employee Name')}</th><th>{t('Total Services')}</th><th>{t('Gross Sales')}</th><th>{t('Net Sales')}</th></tr></thead>
                <tbody>{summary?.employees.map((employee, index) => (
                  <tr key={employee.key}><td>{number(index + 1)}</td><td>{employee.branchName}</td><td>{employee.name}</td><td>{number(employee.services)}</td><td>{money(employee.gross)}</td><td>{money(employee.amount)}</td></tr>
                ))}</tbody>
                <tfoot><tr><td colSpan={3}><strong>{t('Total')}</strong></td><td><strong>{number(totalServices)}</strong></td><td><strong>{money(totalGross)}</strong></td><td><strong>{money(totalAmount)}</strong></td></tr></tfoot>
              </table>
            ) : (
              <table className="reports-sales-table" style={{ textAlign: 'center' }}>
                <thead><tr><th>{t('S.No.')}</th><th>{t('Date')}</th><th>{t('Branch')}</th><th>{t('Employee Name')}</th><th>{t('Service')}</th><th>{t('Invoice No.')}</th><th>{t('Customer')}</th><th>{t('Quantity')}</th><th>{t('Unit Amount')}</th><th>{t('Gross Sales')}</th><th>{t('Net Sales')}</th></tr></thead>
                <tbody>{detailRows.map((row, index) => (
                  <tr key={row.key}><td>{number(index + 1)}</td><td>{row.cells[0]}</td><td>{row.branchName}</td><td>{row.cells[2]}</td><td>{row.cells[3]}</td><td>{row.cells[4]}</td><td>{row.cells[5]}</td><td>{row.cells[6]}</td><td>{row.cells[7]}</td><td>{row.cells[8]}</td><td>{row.cells[9]}</td></tr>
                ))}</tbody>
                <tfoot><tr><td colSpan={7}><strong>{t('Total')}</strong></td><td><strong>{number(totalServices)}</strong></td><td>—</td><td><strong>{money(totalGross)}</strong></td><td><strong>{money(totalAmount)}</strong></td></tr></tfoot>
              </table>
            )}
          </div></div>
        )}
      </section>
    </AdminPage>
  );
}
