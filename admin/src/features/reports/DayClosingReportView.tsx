import { useEffect, useState } from 'react';
import { ApiError } from '../../core/apiClient';
import { ActionButton, InlineAlert, SelectInput } from '../../shared/ui';
import { getDayClosingPdf, getDayClosingReport } from './reportsApi';
import type { DayClosingMoneyRow, DayClosingReport } from './reportTypes';
import './day-closing-report.css';

interface Props {
  token: string;
  date: string;
  branchId: number;
  canPrint: boolean;
}

export function DayClosingReportView({ token, date, branchId, canPrint }: Props) {
  const [sessionId, setSessionId] = useState<number | null>(null);
  const [report, setReport] = useState<DayClosingReport | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [printing, setPrinting] = useState(false);

  async function openPdf() {
    if (!report || printing) return;
    const preview = window.open('', '_blank');
    if (!preview) {
      setError('Please allow pop-ups to open the RDLC report PDF.');
      return;
    }
    setPrinting(true);
    setError(null);
    try {
      const pdf = await getDayClosingPdf(token, date, branchId, sessionId);
      const url = URL.createObjectURL(pdf);
      preview.location.href = url;
      window.setTimeout(() => URL.revokeObjectURL(url), 300000);
    } catch (reason: unknown) {
      preview.close();
      setError(reason instanceof ApiError ? reason.message : 'Unable to prepare the RDLC report PDF.');
    } finally {
      setPrinting(false);
    }
  }

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError(null);
    setReport(null);
    getDayClosingReport(token, date, branchId, sessionId)
      .then((result) => { if (active) setReport(result); })
      .catch((reason: unknown) => {
        if (active) setError(reason instanceof ApiError ? reason.message : 'Unable to load day closing report.');
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [token, date, branchId, sessionId]);

  const amount = (value: number) => new Intl.NumberFormat('en-KW', {
    minimumFractionDigits: report?.currencyDecimalDigits ?? 3,
    maximumFractionDigits: report?.currencyDecimalDigits ?? 3,
  }).format(value);
  const quantity = (value: number) => new Intl.NumberFormat('en-KW', {
    maximumFractionDigits: 3,
  }).format(value);
  const cashValue = (row: DayClosingMoneyRow) =>
    report?.cashReconciliationComplete ||
    !['Expected Cash', 'Actual Cash Counted', 'Difference'].includes(row.label)
      ? amount(row.amount) : 'Pending register close';

  return (
    <div className="day-closing-report">
      <div className="day-closing-controls">
        <label htmlFor="day-closing-session">Report scope</label>
        <SelectInput
          id="day-closing-session"
          value={sessionId ?? ''}
          onChange={(event) => setSessionId(event.target.value ? Number(event.target.value) : null)}
          disabled={loading && !report}
        >
          <option value="">Whole branch / day</option>
          {(report?.sessions ?? []).map((session) => (
            <option key={session.id} value={session.id}>
              {session.cashier} · {new Date(session.openedAtUtc).toLocaleTimeString()} · #{session.id}
            </option>
          ))}
        </SelectInput>
        {canPrint && (
          <ActionButton disabled={!report || loading || printing} onClick={() => void openPdf()} variant="secondary">
            {printing ? 'Preparing PDF…' : 'Print PDF'}
          </ActionButton>
        )}
      </div>
      {loading && <p role="status">Loading day closing report…</p>}
      {error && <InlineAlert title="Day closing report unavailable" message={error} />}
      {report && !loading && (
        <article className="day-closing-sheet">
          <header className="day-closing-heading">
            <h2>SALON DAY CLOSING REPORT</h2>
            <p>Daily Sales, Collection &amp; Cash Reconciliation</p>
            <dl>
              <div><dt>Date</dt><dd>{report.date}</dd></div>
              <div><dt>Branch</dt><dd>{report.branchName}</dd></div>
              <div><dt>Cashier</dt><dd>{report.cashier}</dd></div>
              <div><dt>Opening Cash</dt><dd>{amount(report.cashReconciliation[0]?.amount ?? 0)} {report.currencyCode}</dd></div>
            </dl>
            {report.registerSessionId && <small>Register session #{report.registerSessionId}</small>}
          </header>
          <MoneySection title="1. Sales Summary" rows={report.salesSummary} amount={(row) => amount(row.amount)} quantity={quantity} showQuantity />
          <MoneySection title="2. Payment Mode Summary" rows={report.paymentModes} amount={(row) => amount(row.amount)} />
          <MoneySection title="3. Cash Reconciliation" rows={report.cashReconciliation} amount={cashValue} />
          {!report.cashReconciliationComplete && (
            <p className="day-closing-pending">Cash count is pending until every selected register session is closed.</p>
          )}
          <section>
            <h3>4. Employee-wise Service Summary</h3>
            <div className="day-closing-scroll">
              <table>
                <thead><tr><th>Employee / Service By</th><th>Service Name</th><th className="numeric">No. of Services</th><th className="numeric">Qty</th><th className="numeric">Gross Amount</th><th className="numeric">Discount</th><th className="numeric">Net Amount</th></tr></thead>
                <tbody>{report.employeeServiceSummary.map((row, index) => (
                  <tr key={`${row.employee}:${row.serviceName}:${index}`}><td>{row.employee}</td><td>{row.serviceName}</td><td className="numeric">{row.numberOfServices}</td><td className="numeric">{quantity(row.quantity)}</td><td className="numeric">{amount(row.grossAmount)}</td><td className="numeric">{amount(row.discount)}</td><td className="numeric">{amount(row.netAmount)}</td></tr>
                ))}</tbody>
              </table>
            </div>
            {report.employeeServiceSummary.length === 0 && <p className="day-closing-empty">No service sales for this scope.</p>}
          </section>
          <section>
            <h3>5. Service Category Summary</h3>
            <table><thead><tr><th>Category</th><th className="numeric">Qty</th><th className="numeric">Amount</th></tr></thead>
              <tbody>{report.serviceCategorySummary.map((row) => <tr key={row.category}><td>{row.category}</td><td className="numeric">{quantity(row.quantity)}</td><td className="numeric">{amount(row.amount)}</td></tr>)}</tbody>
              <tfoot><tr><th>Total</th><th className="numeric">{quantity(report.serviceCategorySummary.reduce((sum, row) => sum + row.quantity, 0))}</th><th className="numeric">{amount(report.serviceCategorySummary.reduce((sum, row) => sum + row.amount, 0))}</th></tr></tfoot>
            </table>
          </section>
          <section>
            <h3>6. Invoice Summary</h3>
            <table><tbody>
              <tr><th>Total Invoices</th><td className="numeric">{report.invoiceSummary.totalInvoices}</td></tr>
              <tr><th>Paid Invoices</th><td className="numeric">{report.invoiceSummary.paidInvoices}</td></tr>
              <tr><th>Credit / Due Invoices</th><td className="numeric">{report.invoiceSummary.creditDueInvoices}</td></tr>
              <tr><th>Cancelled Invoices</th><td className="numeric">{report.invoiceSummary.cancelledInvoices}</td></tr>
              <tr><th>Refund Invoices</th><td className="numeric">{report.invoiceSummary.refundInvoices}</td></tr>
            </tbody></table>
          </section>
          <MoneySection title="7. Final Closing" rows={report.finalClosing} amount={(row) => amount(row.amount)} />
          <footer className="day-closing-signatures"><span>Prepared By: __________________</span><span>Checked By: __________________</span><span>Manager / Cashier Signature: __________________</span></footer>
        </article>
      )}
    </div>
  );
}

function MoneySection({ title, rows, amount, quantity, showQuantity = false }: {
  title: string;
  rows: Array<DayClosingMoneyRow & { quantity?: number }>;
  amount: (row: DayClosingMoneyRow) => string;
  quantity?: (value: number) => string;
  showQuantity?: boolean;
}) {
  return <section><h3>{title}</h3><table><thead><tr><th>Particulars</th>{showQuantity && <th className="numeric">Qty</th>}<th className="numeric">Amount</th></tr></thead>
    <tbody>{rows.map((row) => <tr key={row.label}><th>{row.label}</th>{showQuantity && <td className="numeric">{row.quantity && quantity ? quantity(row.quantity) : '—'}</td>}<td className="numeric">{amount(row)}</td></tr>)}</tbody></table></section>;
}
