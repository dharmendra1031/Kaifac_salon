import { useEffect, useMemo, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import { AdminPage, FilterBar, PageTabs } from '../../shared/AdminSystem';
import { Button, InlineAlert } from '../../shared/ui';
import { exportOperationalReport, getOperationalReport } from './reportsApi';
import type { OperationalReport, ReportValue } from './reportTypes';

type SalesReportKey = 'sales-summary' | 'payment-reconciliation' | 'refund-reconciliation' | 'sales-performance';
const reports: Array<{ key: SalesReportKey; title: string; description: string }> = [
  { key: 'sales-summary', title: 'Sales Summary', description: 'Posted invoices and reconciled sales grouped by business date.' },
  { key: 'payment-reconciliation', title: 'Payment Reconciliation', description: 'Succeeded collections and refunds grouped by payment method.' },
  { key: 'refund-reconciliation', title: 'Refund Reconciliation', description: 'Refund activity and net sales impact by business date.' },
  { key: 'sales-performance', title: 'Sales Performance', description: 'Top services, products and primary employees.' },
];

function today(): string { return new Date(Date.now() - new Date().getTimezoneOffset() * 60000).toISOString().slice(0, 10); }
function monthStart(): string { const value = new Date(); value.setDate(1); return new Date(value.getTime() - value.getTimezoneOffset() * 60000).toISOString().slice(0, 10); }

export function ReportsPage() {
  const { session } = useAuth();
  const [from, setFrom] = useState(monthStart); const [to, setTo] = useState(today);
  const [range, setRange] = useState({ from, to }); const [reportKey, setReportKey] = useState<SalesReportKey>('sales-summary');
  const [page, setPage] = useState(1); const [pageSize, setPageSize] = useState(25);
  const [report, setReport] = useState<OperationalReport | null>(null);
  const [error, setError] = useState<ApiError | null>(null); const [loading, setLoading] = useState(true);
  const token = session?.accessToken; const definition = reports.find((item) => item.key === reportKey) ?? reports[0]!;

  useEffect(() => { setPage(1); }, [range, reportKey, pageSize]);
  useEffect(() => {
    if (!token) return; let mounted = true; setLoading(true); setError(null);
    getOperationalReport(token, range.from, range.to).then((result) => { if (mounted) setReport(result); })
      .catch((reason) => { if (mounted) setError(reason instanceof ApiError ? reason : new ApiError(0, 'Unable to load reports')); })
      .finally(() => { if (mounted) setLoading(false); });
    return () => { mounted = false; };
  }, [range, token]);

  const money = (value: number) => new Intl.NumberFormat('en', { style: 'currency', currency: report?.currencyCode ?? 'KWD', minimumFractionDigits: report?.currencyDecimalDigits ?? 3 }).format(value);
  const totalRows = reportKey === 'sales-summary' ? report?.dailySales.length ?? 0
    : reportKey === 'payment-reconciliation' ? report?.paymentMethods.length ?? 0
      : reportKey === 'refund-reconciliation' ? report?.dailySales.filter((item) => item.refunds > 0).length ?? 0
        : (report?.topServices.length ?? 0) + (report?.topProducts.length ?? 0) + (report?.topEmployees.length ?? 0);
  const totalPages = Math.max(1, Math.ceil(totalRows / pageSize));
  const slice = <T,>(items: T[]) => items.slice((page - 1) * pageSize, page * pageSize);
  const performanceRows = useMemo(() => report ? [
    ...report.topServices.map((item) => ({ ...item, type: 'Service' })),
    ...report.topProducts.map((item) => ({ ...item, type: 'Product' })),
    ...report.topEmployees.map((item) => ({ ...item, type: 'Employee' })),
  ] : [], [report]);

  async function exportCsv() {
    if (!token) return;
    try { const blob = await exportOperationalReport(token, range.from, range.to); const url = URL.createObjectURL(blob); const link = document.createElement('a'); link.href = url; link.download = `${reportKey}-${range.from}-${range.to}.csv`; link.click(); URL.revokeObjectURL(url); }
    catch { setError(new ApiError(0, 'Unable to export report')); }
  }

  return <AdminPage badge={report ? `${report.branchCode} · ${report.branchName}` : undefined} breadcrumbs={['Management', 'Reports']} title={definition.title} subtitle={definition.description} primaryAction={session?.user.permissions.includes('reports.export') ? <Button onClick={() => void exportCsv()}>Export CSV</Button> : undefined}>
    <PageTabs label="Report categories"><button aria-selected className="is-active" type="button">Sales & Finance <small>{reports.length}</small></button></PageTabs>
    <section className="shopify-section"><label>Report <select value={reportKey} onChange={(event) => setReportKey(event.target.value as SalesReportKey)}>{reports.map((item) => <option key={item.key} value={item.key}>{item.title}</option>)}</select></label></section>
    <FilterBar summary={loading ? 'Loading…' : `${totalRows} rows`}>
      <label>From <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} /></label>
      <label>To <input type="date" value={to} onChange={(event) => setTo(event.target.value)} /></label>
      <label>Rows <select value={pageSize} onChange={(event) => setPageSize(Number(event.target.value))}><option>25</option><option>50</option><option>100</option></select></label>
      <Button disabled={!from || !to || from > to || loading} onClick={() => setRange({ from, to })}>Apply filters</Button>
    </FilterBar>
    {error && <InlineAlert title={error.title} message={error.message} />}
    {report && <>
      <section className="shopify-summary-grid">{metrics(report, reportKey, money).map(([label, value]) => <article className="shopify-summary-card" key={label}><small>{label}</small><h2>{value}</h2></article>)}</section>
      <section className="shopify-section"><header className="shopify-section__header"><div><h2>{definition.title}</h2><p>Results for the active filters</p></div><span>{totalRows} rows</span></header>
        {reportKey === 'sales-summary' && slice(report.dailySales).map((item) => <ReportRow key={item.date} label={item.date} detail={`${item.invoiceCount} invoices`} value={money(item.netSales)} />)}
        {reportKey === 'payment-reconciliation' && slice(report.paymentMethods).map((item) => <ValueRow key={item.code} item={item} money={money} />)}
        {reportKey === 'refund-reconciliation' && slice(report.dailySales.filter((item) => item.refunds > 0)).map((item) => <ReportRow key={item.date} label={item.date} detail={`${item.invoiceCount} invoices`} value={`${money(item.refunds)} refunded`} />)}
        {reportKey === 'sales-performance' && slice(performanceRows).map((item) => <ReportRow key={`${item.type}-${item.code}`} label={item.code} detail={`${item.type} · ${item.count} rows`} value={money(item.value)} />)}
        {totalRows === 0 && <p>No report data found for the selected filters.</p>}
      </section>
      <div className="admin-pagination"><Button disabled={page <= 1} onClick={() => setPage((value) => value - 1)} variant="secondary">Previous</Button><span>Page {page} of {totalPages}</span><Button disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)} variant="secondary">Next</Button></div>
    </>}
  </AdminPage>;
}

function metrics(report: OperationalReport, key: SalesReportKey, money: (value: number) => string): Array<[string, string]> {
  if (key === 'payment-reconciliation') return [['Net collected', money(report.paymentMethods.reduce((sum, item) => sum + item.value, 0))], ['Payment rows', String(report.paymentMethods.reduce((sum, item) => sum + item.count, 0))]];
  if (key === 'refund-reconciliation') return [['Refunds', money(report.refunds)], ['Net sales', money(report.netSales)], ['Invoices', String(report.invoiceCount)]];
  if (key === 'sales-performance') return [['Top services', String(report.topServices.length)], ['Top products', String(report.topProducts.length)], ['Top employees', String(report.topEmployees.length)], ['Low stock', String(report.lowStockProductCount)]];
  return [['Net sales', money(report.netSales)], ['Gross sales', money(report.grossSales)], ['Discounts', money(report.discounts)], ['Tax', money(report.tax)], ['Refunds', money(report.refunds)], ['Invoices', String(report.invoiceCount)]];
}

function ReportRow({ label, detail, value }: { label: string; detail: string; value: string }) { return <div className="shopify-operation-row"><div><strong>{label}</strong><p>{detail}</p></div><span>{value}</span></div>; }
function ValueRow({ item, money }: { item: ReportValue; money: (value: number) => string }) { return <ReportRow label={item.code} detail={`${item.count} payment rows`} value={money(item.value)} />; }
