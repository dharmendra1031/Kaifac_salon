import { formatDate } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import { useEffect, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { adminLocaleTag } from '../../app/localeFormatting';
import { useLocale } from '../../app/LocaleProvider';
import { AdminPage, FilterBar } from '../../shared/AdminSystem';
import { businessDateValue } from '../../shared/businessDate';
import { ActionButton, InlineAlert, SelectInput } from '../../shared/ui';
import { getReportFilterOptions, getTabularReport } from '../reports/reportsApi';
import type { ReportFilterOption, TabularReport, TabularReportRow } from '../reports/reportTypes';
import { summarizeEmployeePerformance } from './employeePerformanceSummary';

export function EmployeePerformanceDashboard() {
  const { session } = useAuth();
  const { locale, t } = useLocale();
  const user = session?.user;
  const [branchId, setBranchId] = useState(0);
  const [employeeId, setEmployeeId] = useState(0);
  const [employeeOptions, setEmployeeOptions] = useState<ReportFilterOption[]>([]);
  const [selectedEmployeeOption, setSelectedEmployeeOption] = useState<ReportFilterOption | null>(null);
  const [employeeFilterError, setEmployeeFilterError] = useState('');
  const timeZone = user?.branches.find((branch) => branch.branchId === (branchId || user.currentBranchId))?.timeZoneId ?? 'UTC';
  const [from, setFrom] = useState(() => businessDateValue(timeZone));
  const [to, setTo] = useState(() => businessDateValue(timeZone));
  const [refresh, setRefresh] = useState(0);
  const [report, setReport] = useState<TabularReport | null>(null);
  const [rows, setRows] = useState<TabularReportRow[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const validRange = /^\d{4}-\d{2}-\d{2}$/.test(from) && /^\d{4}-\d{2}-\d{2}$/.test(to) &&
    from <= to && Date.parse(to) - Date.parse(from) <= 366 * 86400000;

  useEffect(() => {
    setEmployeeFilterError('');
    if (!session || !validRange) { setEmployeeOptions([]); return; }
    let active = true;
    void getReportFilterOptions(
      session.accessToken, 'top-performing-staff', from, to,
      new Date().toISOString(), branchId || null,
    ).then((options) => {
      if (!active) return;
      const employees = [...new Map(options.employees.map((item) => [item.value, item])).values()];
      setEmployeeOptions(employees);
    }).catch((reason: unknown) => {
      if (active) setEmployeeFilterError(reason instanceof Error ? reason.message : t('Unable to load report filters'));
    });
    return () => { active = false; };
  }, [session, branchId, from, to, refresh, validRange, t]);

  useEffect(() => {
    setRows([]);
    setReport(null);
    setError('');
    if (!session || !validRange) { setLoading(false); return; }
    let active = true;
    setLoading(true);
    const asOfUtc = new Date().toISOString();
    const loadPage = (page: number) => getTabularReport(
      session.accessToken, 'top-performing-staff', from, to, asOfUtc, page, 100, 'summary',
      branchId || null, { employeeId: employeeId || null },
    );
    void loadPage(1).then(async (first) => {
      const pageCount = Math.ceil(first.totalCount / Math.max(1, first.pageSize));
      const others = await Promise.all(Array.from({ length: Math.max(0, pageCount - 1) }, (_, i) => loadPage(i + 2)));
      if (active) {
        setReport(first);
        setRows([...first.rows, ...others.flatMap((item) => item.rows)]);
      }
    }).catch((reason: unknown) => {
      if (active) setError(reason instanceof Error ? reason.message : t('Unable to load reports'));
    }).finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [session, branchId, employeeId, from, to, refresh, validRange, t]);

  if (!session || !user) return null;
  const { employees, totalServices, totalAmount } = summarizeEmployeePerformance(rows);
  const number = (value: number) => new Intl.NumberFormat(adminLocaleTag(locale)).format(value);
  const money = (value: number) => new Intl.NumberFormat(adminLocaleTag(locale), {
    style: 'currency', currency: report?.currencyCode || 'KWD',
    minimumFractionDigits: report?.currencyDecimalDigits ?? 3,
    maximumFractionDigits: report?.currencyDecimalDigits ?? 3,
  }).format(value);

  return (
    <AdminPage
      title={t('Employee Performance')}
      subtitle={`${branchId === 0 ? t('All branches') : (user.branches.find((branch) => branch.branchId === branchId)?.name ?? '')} · ${formatDate(from)} – ${formatDate(to)}`}
      secondaryActions={<ActionButton variant="secondary" onClick={() => setRefresh((value) => value + 1)}>{t('Refresh')}</ActionButton>}
    >
      <FilterBar summary={t('Dashboard data by branch and date')}>
        <label>{t('Branch')}
          <SelectInput value={branchId} onChange={(event) => { setBranchId(Number(event.target.value)); setEmployeeId(0); setSelectedEmployeeOption(null); }}>
            <option value={0}>{t('All branches')}</option>
            {user.branches.map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.name} · {branch.code}</option>)}
          </SelectInput>
        </label>
        <label>{t('Employee')}
          <SelectInput value={employeeId} onChange={(event) => {
            const id = Number(event.target.value);
            setEmployeeId(id);
            setSelectedEmployeeOption(employeeOptions.find((item) => Number(item.value) === id) ?? null);
          }}>
            <option value={0}>{t('All employees')}</option>
            {selectedEmployeeOption && employeeId !== 0 &&
              !employeeOptions.some((item) => Number(item.value) === employeeId) &&
              <option value={employeeId}>{selectedEmployeeOption.label}</option>}
            {employeeOptions.map((employee) => (
              <option key={employee.value} value={employee.value}>{employee.label}</option>
            ))}
          </SelectInput>
        </label>
        <label>{t('From')} <DateInput type="date" value={from} onChange={(isoDate) => setFrom(isoDate)} /></label>
        <label>{t('To')} <DateInput type="date" value={to} onChange={(isoDate) => setTo(isoDate)} /></label>
      </FilterBar>
      {!validRange && <InlineAlert title={t('Invalid date range')} message={t('Choose a start date on or before the end date, within 367 days.')} tone="error" />}
      {employeeFilterError && <InlineAlert title={t('Unable to load report filters')} message={employeeFilterError} tone="error" />}
      {error && <InlineAlert title={t('Unable to load reports')} message={error} tone="error" />}
      <section className="dashboard-kpis" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))' }}>
        <article className="dashboard-kpi"><div><span>{t('Total Services')}</span><strong>{loading ? '…' : error || !validRange ? '—' : number(totalServices)}</strong></div></article>
        <article className="dashboard-kpi"><div><span>{t('Service Amount')}</span><strong>{loading ? '…' : error || !validRange ? '—' : money(totalAmount)}</strong></div></article>
      </section>
      <section className="dashboard-panel">
        <header><h2>{t('Employee Performance')}</h2></header>
        {loading ? <p>{t('Loading…')}</p> : !error && validRange && employees.length === 0 ? <p>{t('Data not found')}</p> : null}
        {!loading && !error && employees.length > 0 && (
          <div className="reports-page"><div className="reports-sales-table-wrap">
            <table className="reports-sales-table">
              <thead><tr><th>{t('S.No.')}</th><th>{t('Employee Name')}</th><th>{t('Total Services')}</th><th>{t('Service Amount')} ({report?.currencyCode ?? 'KWD'})</th></tr></thead>
              <tbody>{employees.map((employee, index) => (
                <tr key={employee.key}><td>{number(index + 1)}</td><td>{employee.name}</td><td>{number(employee.services)}</td><td>{money(employee.amount)}</td></tr>
              ))}</tbody>
              <tfoot><tr><td colSpan={2}><strong>{t('Total')}</strong></td><td><strong>{number(totalServices)}</strong></td><td><strong>{money(totalAmount)}</strong></td></tr></tfoot>
            </table>
          </div></div>
        )}
      </section>
    </AdminPage>
  );
}
