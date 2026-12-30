import { DateInput } from '../../../../shared/DateInput';
import { useEffect, useRef, useState } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import { groupDayClosingDetails } from './dayClosingDetails';
import { formatDayClosingDate, openDayClosingPdf } from './dayClosingPrint';
import './day-closing-report.css';

const arabicLabels: Record<string, string> = {
  'Day Closing Report': 'تقرير إغلاق اليوم',
  'Current branch': 'الفرع الحالي',
  Summary: 'الملخص',
  Details: 'التفاصيل',
  'Business date': 'تاريخ العمل',
  'Register session': 'جلسة الصندوق',
  'Whole branch / day': 'الفرع بالكامل / اليوم',
  'Print format': 'تنسيق الطباعة',
  '80mm thermal': 'حراري 80 مم',
  'Loading report...': 'جارٍ تحميل التقرير...',
  'Sales Summary': 'ملخص المبيعات',
  'Payment Mode Summary': 'ملخص طرق الدفع',
  'Cash Reconciliation': 'تسوية النقد',
  'Register Cash Reconciliation': 'تسوية النقد في الصندوق',
  'Employee-wise Service Summary': 'ملخص الخدمات حسب الموظف',
  'Service Category Summary': 'ملخص فئات الخدمات',
  'Invoice Summary': 'ملخص الفواتير',
  'Final Closing': 'الإغلاق النهائي',
  'Register status': 'حالة الصندوق',
  Closed: 'مغلق',
  'Pending register close': 'بانتظار إغلاق الصندوق',
  Pending: 'معلق',
  'Total Invoices': 'إجمالي الفواتير',
  'Paid Invoices': 'الفواتير المدفوعة',
  'Cancelled Invoices': 'الفواتير الملغاة',
  'Refund Invoices': 'فواتير الاسترداد',
  'Invoice / Item Details': 'تفاصيل الفواتير والأصناف',
  Invoice: 'الفاتورة',
  'Service / Item': 'الخدمة / الصنف',
  Employee: 'الموظف',
  Qty: 'الكمية',
  Gross: 'الإجمالي',
  Net: 'الصافي',
  'Payment Mode': 'طريقة الدفع',
  Amount: 'المبلغ',
  'Payment Received': 'المدفوعات المستلمة',
  'Total Received': 'إجمالي المبالغ المستلمة',
  'Total Item Qty': 'إجمالي كمية الأصناف',
  'Previous invoice collection': 'تحصيل فاتورة سابقة',
  'No payment received': 'لم يتم استلام دفعة',
  'Not assigned': 'غير محدد',
  'Payment Details': 'تفاصيل المدفوعات',
  'Data not found': 'لا توجد بيانات',
  Disc: 'الخصم',
  Refund: 'الاسترداد',
  'Preparing PDF...': 'جارٍ إعداد ملف PDF...',
  'Print Day Closing Summary': 'طباعة ملخص إغلاق اليوم',
  'Print Day Closing Details': 'طباعة تفاصيل إغلاق اليوم',
  'Service Sales': 'مبيعات الخدمات',
  'Product Sales': 'مبيعات المنتجات',
  'Gross Sales': 'إجمالي المبيعات',
  Discount: 'الخصم',
  'Net Sales': 'صافي المبيعات',
  'Refund / Return': 'الاسترداد / المرتجعات',
  'Net Collection': 'صافي التحصيل',
  Cash: 'نقداً',
  'Total Collection': 'إجمالي التحصيل',
  'Opening Cash': 'الرصيد النقدي الافتتاحي',
  'Cash Sales': 'المبيعات النقدية',
  'Register Cash Sales': 'المبيعات النقدية المسجلة بالصندوق',
  'Cash Refund': 'الاسترداد النقدي',
  'Expected Cash': 'النقد المتوقع',
  'Actual Cash Counted': 'النقد الفعلي المعدود',
  Difference: 'الفرق',
  'Total Discount': 'إجمالي الخصم',
  'Day Closing report view': 'عرض تقرير إغلاق اليوم',
  'Ask your administrator for Day Closing print access.':
    'اطلب من المسؤول صلاحية طباعة تقرير إغلاق اليوم.',
  'First 20 rows shown here. Print Details for all records.':
    'تظهر أول 20 سجلاً هنا. اطبع التفاصيل لعرض جميع السجلات.',
  'First 20 invoices shown here. Print Details for all records.':
    'تظهر أول 20 فاتورة هنا. اطبع التفاصيل لعرض جميع السجلات.',
  'Summary shows sales, payments, cash and closing totals.':
    'يعرض الملخص المبيعات والمدفوعات والنقد وإجماليات الإغلاق.',
  'Details shows each invoice item and payment for the selected day.':
    'تعرض التفاصيل كل صنف في الفاتورة وكل دفعة لليوم المحدد.',
  'No invoices or payments found for the selected date and session.':
    'لا توجد فواتير أو مدفوعات للتاريخ والجلسة المحددين.',
};

interface SessionOption {
  id: number;
  cashier: string;
  openedAtUtc: string;
}

interface DayClosingSummary {
  branchName: string;
  sessions: SessionOption[];
  currencyCode: string;
  currencyDecimalDigits: number;
  cashReconciliationComplete: boolean;
  salesSummary: { label: string; amount: number }[];
  paymentModes: { label: string; amount: number }[];
  cashReconciliation: { label: string; amount: number }[];
  employeeServiceSummary: {
    employee: string;
    serviceName: string;
    quantity: number;
    netAmount: number;
  }[];
  serviceCategorySummary: {
    category: string;
    quantity: number;
    amount: number;
  }[];
  finalClosing: { label: string; amount: number }[];
  invoiceSummary: {
    totalInvoices: number;
    paidInvoices: number;
    cancelledInvoices: number;
    refundInvoices: number;
  };
  invoiceDetails: {
    invoiceNumber: string;
    itemEnglish: string;
    itemArabic: string;
    quantity: number;
    grossAmount: number;
    discount: number;
    netAmount: number;
    employeeName: string;
  }[];
  paymentDetails: {
    invoiceNumber: string;
    method: string;
    direction: string;
    amount: number;
  }[];
}

export function DayClosingReport({
  branchId,
  businessDate,
  session,
}: {
  branchId: number;
  businessDate: string;
  session: PosSession;
}) {
  const { locale } = usePosLocale();
  const label = (text: string) => (locale === 'ar' ? (arabicLabels[text] ?? text) : text);
  const [date, setDate] = useState(businessDate);
  const [registerSessionId, setRegisterSessionId] = useState('');
  const [view, setView] = useState<'summary' | 'details'>('summary');
  const [summary, setSummary] = useState<DayClosingSummary | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [printing, setPrinting] = useState(false);
  const printingRef = useRef(false);
  const previewRef = useRef<HTMLDivElement>(null);
  const canPrint = session.user.permissions.some((permission) =>
    ['reports.export', 'pos.day_closing_report'].includes(permission),
  );

  useEffect(() => {
    setDate(businessDate);
    setRegisterSessionId('');
    setSummary(null);
  }, [branchId, businessDate, session.accessToken]);

  useEffect(() => {
    const controller = new AbortController();
    const query = new URLSearchParams({ date, branchId: String(branchId) });
    if (registerSessionId) query.set('registerSessionId', registerSessionId);
    setLoading(true);
    setError(null);
    setSummary(null);
    void apiRequest<DayClosingSummary>(
      `/api/reports/day-closing?${query}`,
      { signal: controller.signal },
      session.accessToken,
    )
      .then((result) => {
        if (!controller.signal.aborted) setSummary(result);
      })
      .catch((caught: unknown) => {
        if (!controller.signal.aborted)
          setError(caught instanceof Error ? caught.message : 'Unable to load Day Closing Report.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [branchId, date, registerSessionId, session.accessToken]);

  useEffect(() => {
    if (previewRef.current) previewRef.current.scrollTop = 0;
  }, [view, date, registerSessionId, summary]);

  async function print() {
    if (!summary || !canPrint || printingRef.current) return;
    const preview = window.open('about:blank', '_blank');
    if (!preview) {
      setError('Allow pop-ups for this POS site, then click Print again.');
      return;
    }
    preview.opener = null;
    preview.document.title = 'Preparing Day Closing Report';
    preview.document.body.textContent = 'Preparing PDF...';
    printingRef.current = true;
    setPrinting(true);
    setError(null);
    try {
      await openDayClosingPdf(
        preview,
        {
          date,
          branchId,
          registerSessionId,
          format: '80mm',
          view,
          language: locale === 'ar' ? 'ar' : 'en',
        },
        session.accessToken,
      );
    } catch (caught: unknown) {
      if (!preview.closed) preview.close();
      setError(caught instanceof Error ? caught.message : 'Unable to prepare Day Closing Report.');
    } finally {
      printingRef.current = false;
      setPrinting(false);
    }
  }

  const dateText = formatDayClosingDate(date);
  const invoiceDetails = summary?.invoiceDetails ?? [];
  const paymentDetails = summary?.paymentDetails ?? [];
  const invoiceGroups = groupDayClosingDetails(invoiceDetails, paymentDetails);
  const numericAmount = (value: number) => value.toFixed(summary?.currencyDecimalDigits ?? 3);
  const amount = (value: number) =>
    `${value.toFixed(summary?.currencyDecimalDigits ?? 3)} ${summary?.currencyCode ?? 'KWD'}`;

  return (
    <section className="pos-day-closing" aria-label={label('Day Closing Report')}>
      <h3>{label('Day Closing Report')}</h3>
      <p>
        {summary?.branchName ?? label('Current branch')} · {dateText}
      </p>
      <div className="pos-day-closing__actions">
        <div className="pos-report-switch" aria-label={label('Day Closing report view')}>
          {(['summary', 'details'] as const).map((item) => (
            <button
              key={item}
              type="button"
              aria-pressed={view === item}
              onClick={() => setView(item)}
            >
              {label(item === 'summary' ? 'Summary' : 'Details')}
            </button>
          ))}
        </div>
        <button
          className="pos-day-closing__print"
          type="button"
          disabled={!summary || loading || printing || !canPrint || !date}
          onClick={() => void print()}
        >
          {label(
            printing
              ? 'Preparing PDF...'
              : `Print Day Closing ${view === 'summary' ? 'Summary' : 'Details'}`,
          )}
        </button>
      </div>
      <div className="pos-day-closing__controls">
        <label>
          {label('Business date')}
          <DateInput
            type="date"
            max={businessDate}
            value={date}
            onChange={(isoDate) => {
              setRegisterSessionId('');
              setDate(isoDate);
            }}
          />
        </label>
        <label>
          {label('Register session')}
          <select
            value={registerSessionId}
            disabled={loading || !summary}
            onChange={(event) => setRegisterSessionId(event.target.value)}
          >
            <option value="">{label('Whole branch / day')}</option>
            {summary?.sessions.map((item) => (
              <option key={item.id} value={item.id}>
                {item.cashier} ·{' '}
                {new Date(item.openedAtUtc).toLocaleTimeString(
                  locale === 'ar' ? 'ar-KW' : 'en-KW',
                  { hour: '2-digit', minute: '2-digit' },
                )}{' '}
                · #{item.id}
              </option>
            ))}
          </select>
        </label>
        <label>
          {label('Print format')}
          <span className="pos-day-closing__format">{label('80mm thermal')}</span>
        </label>
      </div>
      {loading && <p role="status">{label('Loading report...')}</p>}
      {error && <p role="alert">{error}</p>}
      {!canPrint && (
        <p role="status">{label('Ask your administrator for Day Closing print access.')}</p>
      )}
      <p className="pos-day-closing__help">
        {label(
          view === 'summary'
            ? 'Summary shows sales, payments, cash and closing totals.'
            : 'Details shows each invoice item and payment for the selected day.',
        )}
      </p>
      {summary && !loading && (
        <p className="pos-day-closing__status">
          {label('Register status')}:{' '}
          <strong>
            {summary.cashReconciliationComplete ? label('Closed') : label('Pending register close')}
          </strong>
        </p>
      )}
      {summary && !loading && (
        <div className="pos-day-closing__preview" ref={previewRef}>
          {summary.invoiceSummary.totalInvoices === 0 && paymentDetails.length === 0 && (
            <p className="pos-day-closing__empty" role="status">
              {label('No invoices or payments found for the selected date and session.')}
            </p>
          )}
          {view === 'summary' ? (
            <>
              <h4>{label('Sales Summary')}</h4>
              {summary.salesSummary.map((item) => (
                <p key={item.label}>
                  <span>{label(item.label)}</span>
                  <span>{amount(item.amount)}</span>
                </p>
              ))}
              <h4>{label('Payment Mode Summary')}</h4>
              {summary.paymentModes.map((item) => (
                <p key={item.label}>
                  <span>{label(item.label)}</span>
                  <span>{amount(item.amount)}</span>
                </p>
              ))}
              <h4>{label('Register Cash Reconciliation')}</h4>
              {summary.cashReconciliation
                .filter((item) => item.label !== 'Other Cash Received')
                .map((item) => (
                  <p key={item.label}>
                    <span>
                      {label(item.label === 'Cash Sales' ? 'Register Cash Sales' : item.label)}
                    </span>
                    <span>
                      {!summary.cashReconciliationComplete &&
                      ['Expected Cash', 'Actual Cash Counted', 'Difference'].includes(item.label)
                        ? label('Pending')
                        : amount(item.amount)}
                    </span>
                  </p>
                ))}
              <h4>{label('Employee-wise Service Summary')}</h4>
              {summary.employeeServiceSummary.slice(0, 20).map((item, index) => (
                <p key={`${item.employee}-${item.serviceName}-${index}`}>
                  <span>
                    {item.employee} · {item.serviceName} × {item.quantity}
                  </span>
                  <span>{amount(item.netAmount)}</span>
                </p>
              ))}
              <h4>{label('Service Category Summary')}</h4>
              {summary.serviceCategorySummary.map((item) => (
                <p key={item.category}>
                  <span>
                    {item.category} × {item.quantity}
                  </span>
                  <span>{amount(item.amount)}</span>
                </p>
              ))}
              <h4>{label('Invoice Summary')}</h4>
              <p>
                <span>{label('Total Invoices')}</span>
                <span>{summary.invoiceSummary.totalInvoices}</span>
              </p>
              <p>
                <span>{label('Paid Invoices')}</span>
                <span>{summary.invoiceSummary.paidInvoices}</span>
              </p>
              <p>
                <span>{label('Cancelled Invoices')}</span>
                <span>{summary.invoiceSummary.cancelledInvoices}</span>
              </p>
              <p>
                <span>{label('Refund Invoices')}</span>
                <span>{summary.invoiceSummary.refundInvoices}</span>
              </p>
              <h4>{label('Final Closing')}</h4>
              {summary.finalClosing.map((item) => (
                <p key={item.label}>
                  <span>{label(item.label)}</span>
                  <span>{amount(item.amount)}</span>
                </p>
              ))}
            </>
          ) : (
            <>
              <h4>
                {label('Invoice / Item Details')} ({invoiceDetails.length})
              </h4>
              {invoiceGroups.slice(0, 20).map((group) => (
                <section className="pos-day-closing__invoice" key={group.invoiceNumber}>
                  <h5>
                    {label('Invoice')}: {group.invoiceNumber}
                  </h5>
                  {group.items.length > 0 ? (
                    <div className="pos-day-closing__table-wrap">
                      <table>
                        <thead>
                          <tr>
                            <th>{label('Service / Item')}</th>
                            <th>{label('Employee')}</th>
                            <th>{label('Qty')}</th>
                            <th>{label('Gross')}</th>
                            <th>{label('Disc')}</th>
                            <th>{label('Net')}</th>
                          </tr>
                        </thead>
                        <tbody>
                          {group.items.map((item, index) => (
                            <tr key={index}>
                              <td>{locale === 'ar' ? item.itemArabic : item.itemEnglish}</td>
                              <td>{item.employeeName || label('Not assigned')}</td>
                              <td>{item.quantity}</td>
                              <td>{numericAmount(item.grossAmount)}</td>
                              <td>{numericAmount(item.discount)}</td>
                              <td>{numericAmount(item.netAmount)}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  ) : (
                    <small>{label('Previous invoice collection')}</small>
                  )}
                  {group.payments.length > 0 ? (
                    <div className="pos-day-closing__payments">
                      <h6>{label('Payment Received')}</h6>
                      <table>
                        <thead>
                          <tr>
                            <th>{label('Payment Mode')}</th>
                            <th>{label('Amount')}</th>
                          </tr>
                        </thead>
                        <tbody>
                          {group.payments.map((payment, index) => (
                            <tr key={index}>
                              <td>
                                {payment.method}{' '}
                                {payment.direction === 'REFUND' ? `(${label('Refund')})` : ''}
                              </td>
                              <td>{amount(payment.amount)}</td>
                            </tr>
                          ))}
                        </tbody>
                        <tfoot>
                          <tr>
                            <th>{label('Total Received')}</th>
                            <td>{amount(group.totalReceived)}</td>
                          </tr>
                        </tfoot>
                      </table>
                    </div>
                  ) : (
                    <small>{label('No payment received')}</small>
                  )}
                </section>
              ))}
              {invoiceGroups.length === 0 && <p>{label('Data not found')}</p>}
              {invoiceDetails.length > 0 && (
                <p>
                  <span>{label('Total Item Qty')}</span>
                  <strong>{invoiceDetails.reduce((sum, item) => sum + item.quantity, 0)}</strong>
                </p>
              )}
              {invoiceGroups.length > 20 && (
                <small>
                  {label('First 20 invoices shown here. Print Details for all records.')}
                </small>
              )}
            </>
          )}
        </div>
      )}
    </section>
  );
}
