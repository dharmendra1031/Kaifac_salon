import { formatDate } from '../../../../shared/dateFormat';
import { useEffect, useState } from 'react';
import { adminLocaleTag } from '../../app/localeFormatting';
import { useLocale } from '../../app/LocaleProvider';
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
  const { locale, t } = useLocale();
  const [sessionId, setSessionId] = useState<number | null>(null);
  const [report, setReport] = useState<DayClosingReport | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [printing, setPrinting] = useState(false);

  async function openPdf() {
    if (!report || printing) return;
    const preview = window.open('', '_blank');
    if (!preview) {
      setError(t('Please allow pop-ups to open the report PDF.'));
      return;
    }
    setPrinting(true);
    setError(null);
    try {
      const pdf = await getDayClosingPdf(token, date, branchId, sessionId, locale === 'ar' ? 'ar' : 'en');
      const url = URL.createObjectURL(pdf);
      preview.location.href = url;
      window.setTimeout(() => URL.revokeObjectURL(url), 300000);
    } catch (reason: unknown) {
      preview.close();
      setError(reason instanceof ApiError ? reason.message : t('Unable to prepare the report PDF.'));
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
      .then((result) => {
        if (active) setReport(result);
      })
      .catch((reason: unknown) => {
        if (active)
          setError(
            reason instanceof ApiError ? reason.message : t('Unable to load day closing report.'),
          );
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [token, date, branchId, sessionId, t]);

  const amount = (value: number) =>
    new Intl.NumberFormat(adminLocaleTag(locale), {
      minimumFractionDigits: report?.currencyDecimalDigits ?? 3,
      maximumFractionDigits: report?.currencyDecimalDigits ?? 3,
    }).format(value);
  const quantity = (value: number) =>
    new Intl.NumberFormat(adminLocaleTag(locale), {
      maximumFractionDigits: 3,
    }).format(value);
  const cashValue = (row: DayClosingMoneyRow) =>
    report?.cashReconciliationComplete ||
    !['Expected Cash', 'Actual Cash Counted', 'Difference'].includes(row.label)
      ? amount(row.amount)
      : t('Pending register close');

  return (
    <div className="day-closing-report">
      <div className="day-closing-controls">
        <div className="day-closing-controls__scope">
          <label htmlFor="day-closing-session">{t('Report scope')}</label>
          <SelectInput
            id="day-closing-session"
            value={sessionId ?? ''}
            onChange={(event) =>
              setSessionId(event.target.value ? Number(event.target.value) : null)
            }
            disabled={loading && !report}
          >
            <option value="">{t('Whole branch / day')}</option>
            {(report?.sessions ?? []).map((session) => (
              <option key={session.id} value={session.id}>
                {session.cashier} ·{' '}
                {new Date(session.openedAtUtc).toLocaleTimeString(adminLocaleTag(locale), {
                  hour: '2-digit',
                  minute: '2-digit',
                })}{' '}
                · #
                {session.id}
              </option>
            ))}
          </SelectInput>
        </div>
        {canPrint && (
          <ActionButton
            disabled={!report || loading || printing}
            onClick={() => void openPdf()}
            variant="secondary"
          >
            {printing ? t('Preparing PDF…') : t('Print PDF')}
          </ActionButton>
        )}
      </div>
      {loading && <p role="status">{t('Loading day closing report…')}</p>}
      {error && <InlineAlert title={t('Day closing report unavailable')} message={error} />}
      {report && !loading && (
        <article className="day-closing-sheet">
          <header className="day-closing-heading">
            <h2>{t('Salon Day Closing Report')}</h2>
            <p>{t('Daily Sales, Collection & Cash Reconciliation')}</p>
            <dl>
              <div>
                <dt>{t('Date')}</dt>
                <dd><bdi>{formatDate(report.date)}</bdi></dd>
              </div>
              <div>
                <dt>{t('Branch')}</dt>
                <dd>{report.branchName}</dd>
              </div>
              <div>
                <dt>{t('Cashier')}</dt>
                <dd>{t(report.cashier)}</dd>
              </div>
              <div>
                <dt>{t('Opening Cash')}</dt>
                <dd>
                  <bdi>{amount(report.cashReconciliation[0]?.amount ?? 0)} {report.currencyCode}</bdi>
                </dd>
              </div>
            </dl>
            {report.registerSessionId && (
              <small>{t('Register session')} #{report.registerSessionId}</small>
            )}
          </header>
          <MoneySection
            title={`1. ${t('Sales Summary')}`}
            rows={report.salesSummary}
            amount={(row) => amount(row.amount)}
            quantity={quantity}
            showQuantity
            translate={t}
          />
          <MoneySection
            title={`2. ${t('Payment Mode Summary')}`}
            leftHeader="Payment Mode"
            rows={report.paymentModes}
            amount={(row) => amount(row.amount)}
            translate={t}
          />
          <MoneySection
            title={`3. ${t('Cash Reconciliation')}`}
            rows={report.cashReconciliation.filter((row) => row.label !== 'Other Cash Received')}
            amount={cashValue}
            translate={t}
          />
          {!report.cashReconciliationComplete && (
            <p className="day-closing-pending">
              {t('Cash count is pending until every selected register session is closed.')}
            </p>
          )}
          <section>
            <h3>4. {t('Employee-wise Service Summary')}</h3>
            <div className="day-closing-scroll">
              <table>
                <thead>
                  <tr>
                    <th>{t('Employee / Service By')}</th>
                    <th>{t('Service Name')}</th>
                    <th className="numeric">{t('No. of Services')}</th>
                    <th className="numeric">{t('Qty')}</th>
                    <th className="numeric">{t('Gross Amount')}</th>
                    <th className="numeric">{t('Discount')}</th>
                    <th className="numeric">{t('Net Amount')}</th>
                  </tr>
                </thead>
                <tbody>
                  {report.employeeServiceSummary.map((row, index) => (
                    <tr key={`${row.employee}:${row.serviceName}:${index}`}>
                      <td>{row.employee}</td>
                      <td>{row.serviceName}</td>
                      <td className="numeric">{quantity(row.numberOfServices)}</td>
                      <td className="numeric">{quantity(row.quantity)}</td>
                      <td className="numeric">{amount(row.grossAmount)}</td>
                      <td className="numeric">{amount(row.discount)}</td>
                      <td className="numeric">{amount(row.netAmount)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {report.employeeServiceSummary.length === 0 && (
              <p className="day-closing-empty">{t('No service sales for this scope.')}</p>
            )}
          </section>
          <section>
            <h3>5. {t('Service Category Summary')}</h3>
            <table>
              <thead>
                <tr>
                  <th>{t('Category')}</th>
                  <th className="numeric">{t('Qty')}</th>
                  <th className="numeric">{t('Amount')}</th>
                </tr>
              </thead>
              <tbody>
                {report.serviceCategorySummary.map((row) => (
                  <tr key={row.category}>
                    <td>{row.category}</td>
                    <td className="numeric">{quantity(row.quantity)}</td>
                    <td className="numeric">{amount(row.amount)}</td>
                  </tr>
                ))}
              </tbody>
              <tfoot>
                <tr>
                  <th>{t('Total')}</th>
                  <th className="numeric">
                    {quantity(
                      report.serviceCategorySummary.reduce((sum, row) => sum + row.quantity, 0),
                    )}
                  </th>
                  <th className="numeric">
                    {amount(
                      report.serviceCategorySummary.reduce((sum, row) => sum + row.amount, 0),
                    )}
                  </th>
                </tr>
              </tfoot>
            </table>
          </section>
          <section>
            <h3>6. {t('Invoice Summary')}</h3>
            <table>
              <tbody>
                <tr>
                  <th>{t('Total Invoices')}</th>
                  <td className="numeric">{quantity(report.invoiceSummary.totalInvoices)}</td>
                </tr>
                <tr>
                  <th>{t('Paid Invoices')}</th>
                  <td className="numeric">{quantity(report.invoiceSummary.paidInvoices)}</td>
                </tr>
                <tr>
                  <th>{t('Cancelled Invoices')}</th>
                  <td className="numeric">{quantity(report.invoiceSummary.cancelledInvoices)}</td>
                </tr>
                <tr>
                  <th>{t('Refund Invoices')}</th>
                  <td className="numeric">{quantity(report.invoiceSummary.refundInvoices)}</td>
                </tr>
              </tbody>
            </table>
          </section>
          <MoneySection
            title={`7. ${t('Final Closing')}`}
            rows={report.finalClosing}
            amount={(row) => amount(row.amount)}
            translate={t}
          />
          <footer className="day-closing-signatures">
            <span>{t('Prepared By')}<span className="day-closing-signature-line">______________________</span></span>
            <span>{t('Checked By')}<span className="day-closing-signature-line">______________________</span></span>
            <span>{t('Manager / Cashier Signature')}<span className="day-closing-signature-line">______________________</span></span>
          </footer>
        </article>
      )}
    </div>
  );
}

function MoneySection({
  title,
  rows,
  amount,
  translate,
  leftHeader = 'Particulars',
  quantity,
  showQuantity = false,
}: {
  title: string;
  rows: Array<DayClosingMoneyRow & { quantity?: number }>;
  amount: (row: DayClosingMoneyRow) => string;
  translate: (label: string) => string;
  leftHeader?: string;
  quantity?: (value: number) => string;
  showQuantity?: boolean;
}) {
  return (
    <section>
      <h3>{title}</h3>
      <table>
        <thead>
          <tr>
            <th>{translate(leftHeader)}</th>
            {showQuantity && <th className="numeric">{translate('Qty')}</th>}
            <th className="numeric">{translate('Amount')}</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.label}>
              <th>{translate(row.label)}</th>
              {showQuantity && (
                <td className="numeric">
                  {row.quantity && quantity ? quantity(row.quantity) : '—'}
                </td>
              )}
              <td className="numeric">{amount(row)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  );
}
