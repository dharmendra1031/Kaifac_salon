import { formatDate } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import { useEffect, useState } from 'react';
import type { PosSession } from '../../core/types';
import { ApiError, apiRequest } from '../../shared/api/apiClient';
import { useInvoiceReport } from '../invoices/useInvoiceReport';
import { openInvoicePreview } from '../invoices/useInvoiceReport';
import './employee-work-report.css';

interface Option {
  value: string;
  label: string;
}
interface WorkRow {
  employeeId: number;
  employee: string;
  serviceId: number | null;
  service: string;
  numberOfServices: number;
  quantity: number;
  grossAmount: number;
  discount: number;
  netAmount: number;
}
interface WorkDetail extends Omit<WorkRow, 'numberOfServices'> {
  date: string;
  invoiceId: number;
  invoiceLineId: number;
  invoiceNumber: string;
}
interface WorkReport {
  currencyCode: string;
  currencyDecimalDigits: number;
  canViewBranch: boolean;
  canExportBranch: boolean;
  totalDetails: number;
  employees: Option[];
  services: Option[];
  summary: WorkRow[];
  details: WorkDetail[];
}

export function EmployeeWorkReport({
  businessDate,
  session,
}: {
  businessDate: string;
  session: PosSession;
}) {
  const [from, setFrom] = useState(businessDate);
  const [to, setTo] = useState(businessDate);
  const [employeeId, setEmployeeId] = useState('');
  const [serviceId, setServiceId] = useState('');
  const [view, setView] = useState<'summary' | 'detail'>('summary');
  const [page, setPage] = useState(1);
  const [report, setReport] = useState<WorkReport | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [retryKey, setRetryKey] = useState(0);
  const [printing, setPrinting] = useState(false);
  const invoiceReport = useInvoiceReport(session.accessToken);
  const validRange = Boolean(
    from && to && from <= to && (Date.parse(to) - Date.parse(from)) / 86400000 <= 30,
  );

  useEffect(() => {
    if (!validRange) return;
    const controller = new AbortController();
    const query = new URLSearchParams({ from, to, page: String(page) });
    if (employeeId) query.set('employeeId', employeeId);
    if (serviceId) query.set('serviceId', serviceId);
    setLoading(true);
    setError(null);
    void apiRequest<WorkReport>(
      `/api/reports/pos-employee-work?${query}`,
      { signal: controller.signal },
      session.accessToken,
    )
      .then((result) => {
        if (!controller.signal.aborted) setReport(result);
      })
      .catch((reason: unknown) => {
        if (!controller.signal.aborted)
          setError(
            reason instanceof ApiError && reason.status === 404
              ? 'Employee work report is unavailable on this server. Restart the updated backend and retry.'
              : reason instanceof Error
                ? reason.message
                : 'Unable to load employee work.',
          );
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [from, to, employeeId, serviceId, page, retryKey, validRange, session.accessToken]);

  const money = (value: number) =>
    new Intl.NumberFormat('en-KW', {
      minimumFractionDigits: report?.currencyDecimalDigits ?? 3,
      maximumFractionDigits: report?.currencyDecimalDigits ?? 3,
    }).format(value);

  function exportSummary() {
    if (!report?.canExportBranch) return;
    const escape = (value: string | number) => {
      const text = String(value);
      const safe = /^[=+\-@]/.test(text) && typeof value === 'string' ? `'${text}` : text;
      return `"${safe.replaceAll('"', '""')}"`;
    };
    const rows = [
      ['Employee', 'Service', 'No. of Services', 'Qty', 'Gross Amount', 'Discount', 'Net Amount'],
      ...report.summary.map((row) => [
        row.employee,
        row.service,
        row.numberOfServices,
        row.quantity,
        row.grossAmount,
        row.discount,
        row.netAmount,
      ]),
    ];
    const csv = rows.map((row) => row.map(escape).join(',')).join('\r\n');
    const url = URL.createObjectURL(new Blob(['\uFEFF', csv], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = `employee-work-${from}-${to}.csv`;
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  async function printPdf() {
    const preview = openInvoicePreview();
    if (!preview) {
      setError('Allow pop-ups for this POS site, then retry the PDF.');
      return;
    }
    setPrinting(true);
    setError(null);
    try {
      const query = new URLSearchParams({ from, to, view });
      if (employeeId) query.set('employeeId', employeeId);
      if (serviceId) query.set('serviceId', serviceId);
      const result = await apiRequest<{ contentType: string; base64: string }>(
        `/api/reports/pos-employee-work/pdf?${query}`,
        {},
        session.accessToken,
      );
      if (result.contentType !== 'application/pdf' || !result.base64)
        throw new Error('The server did not return a valid employee work PDF.');
      const bytes = Uint8Array.from(atob(result.base64), (character) => character.charCodeAt(0));
      const url = URL.createObjectURL(new Blob([bytes], { type: 'application/pdf' }));
      if (preview.closed) URL.revokeObjectURL(url);
      else {
        preview.location.replace(url);
        const timer = window.setInterval(() => {
          if (preview.closed) {
            URL.revokeObjectURL(url);
            window.clearInterval(timer);
          }
        }, 1000);
      }
    } catch (reason) {
      if (!preview.closed) preview.close();
      setError(reason instanceof Error ? reason.message : 'Unable to prepare employee work PDF.');
    } finally {
      setPrinting(false);
    }
  }

  return (
    <section className="employee-work-report" aria-label="Employee work report">
      <header>
        <div>
          <h3>Employee work</h3>
          <p>
            {report?.canViewBranch ? 'Current branch' : 'Sales created by you'} ·{' '}
            {report?.currencyCode ?? ''}
          </p>
        </div>
        <div className="employee-work-report__views" aria-label="Report view">
          <button
            disabled={
              loading ||
              printing ||
              !validRange ||
              !report ||
              (view === 'summary' ? report.summary.length === 0 : report.totalDetails === 0)
            }
            onClick={() => void printPdf()}
            type="button"
          >
            {printing ? 'Preparing PDF…' : 'Print PDF'}
          </button>
          {report?.canExportBranch && (
            <button disabled={loading} onClick={exportSummary} type="button">
              Export summary CSV
            </button>
          )}
          <button
            aria-pressed={view === 'summary'}
            onClick={() => setView('summary')}
            type="button"
          >
            Summary
          </button>
          <button aria-pressed={view === 'detail'} onClick={() => setView('detail')} type="button">
            Detail
          </button>
        </div>
      </header>
      <div className="employee-work-report__filters">
        <label>
          From
          <DateInput
            type="date"
            max={businessDate}
            value={from}
            onChange={(isoDate) => {
              setFrom(isoDate);
              setPage(1);
            }}
          />
        </label>
        <label>
          To
          <DateInput
            type="date"
            max={businessDate}
            value={to}
            onChange={(isoDate) => {
              setTo(isoDate);
              setPage(1);
            }}
          />
        </label>
        <label>
          Employee
          <select
            value={employeeId}
            onChange={(event) => {
              setEmployeeId(event.target.value);
              setPage(1);
            }}
          >
            <option value="">All employees</option>
            {report?.employees.map((item) => (
              <option key={item.value} value={item.value}>
                {item.label}
              </option>
            ))}
          </select>
        </label>
        <label>
          Service
          <select
            value={serviceId}
            onChange={(event) => {
              setServiceId(event.target.value);
              setPage(1);
            }}
          >
            <option value="">All services</option>
            {report?.services.map((item) => (
              <option key={item.value} value={item.value}>
                {item.label}
              </option>
            ))}
          </select>
        </label>
      </div>
      {!validRange && <p role="alert">Select a date range of up to 31 days.</p>}
      {loading && <p role="status">Loading employee work…</p>}
      {error && (
        <div className="employee-work-report__error" role="alert">
          <span>{error}</span>
          <button onClick={() => setRetryKey((value) => value + 1)} type="button">
            Retry
          </button>
        </div>
      )}
      {invoiceReport.reportError && <p role="alert">{invoiceReport.reportError}</p>}
      {report && validRange && !loading && !error && (
        <>
          <div className="employee-work-report__table">
            <table>
              <thead>
                <tr>
                  {view === 'detail' && (
                    <>
                      <th>Date</th>
                      <th>Invoice</th>
                    </>
                  )}
                  <th>Employee / Service By</th>
                  <th>Service Name</th>
                  {view === 'summary' && <th className="numeric">No. of Services</th>}
                  <th className="numeric">Qty</th>
                  <th className="numeric">Gross Amount</th>
                  <th className="numeric">Discount</th>
                  <th className="numeric">Net Amount</th>
                </tr>
              </thead>
              <tbody>
                {view === 'summary'
                  ? report.summary.map((row) => (
                      <tr key={`${row.employeeId}:${row.serviceId}:${row.service}`}>
                        <td>{row.employee}</td>
                        <td>{row.service}</td>
                        <td className="numeric">{row.numberOfServices}</td>
                        <td className="numeric">{row.quantity}</td>
                        <td className="numeric">{money(row.grossAmount)}</td>
                        <td className="numeric">{money(row.discount)}</td>
                        <td className="numeric">{money(row.netAmount)}</td>
                      </tr>
                    ))
                  : report.details.map((row) => (
                      <tr key={`${row.invoiceLineId}:${row.employeeId}`}>
                        <td>{formatDate(row.date)}</td>
                        <td>
                          <button
                            disabled={invoiceReport.isOpeningReport}
                            onClick={() => void invoiceReport.openInvoiceReport(row.invoiceId)}
                            type="button"
                          >
                            {row.invoiceNumber}
                          </button>
                        </td>
                        <td>{row.employee}</td>
                        <td>{row.service}</td>
                        <td className="numeric">{row.quantity}</td>
                        <td className="numeric">{money(row.grossAmount)}</td>
                        <td className="numeric">{money(row.discount)}</td>
                        <td className="numeric">{money(row.netAmount)}</td>
                      </tr>
                    ))}
              </tbody>
            </table>
          </div>
          {(view === 'summary' ? report.summary.length : report.details.length) === 0 && (
            <p>No service work found for these filters.</p>
          )}
          {view === 'detail' && report.totalDetails > 50 && (
            <footer>
              <span>
                Page {page} of {Math.ceil(report.totalDetails / 50)}
              </span>
              <button disabled={page === 1} onClick={() => setPage(page - 1)} type="button">
                Previous
              </button>
              <button
                disabled={page * 50 >= report.totalDetails}
                onClick={() => setPage(page + 1)}
                type="button"
              >
                Next
              </button>
            </footer>
          )}
        </>
      )}
    </section>
  );
}
