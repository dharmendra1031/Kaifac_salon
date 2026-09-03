import { useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { adminLocaleTag } from '../../app/localeFormatting';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { AdminPage, FilterBar, PageTabs } from '../../shared/AdminSystem';
import { InlineAlert, Icon, InputControl, ActionButton, SelectInput } from '../../shared/ui';
import {
  exportReport,
  getBranchPerformance,
  getDiscountPerformance,
  getOperationalReport,
  getPaymentReconciliation,
  getRefundReconciliation,
  getReportCatalog,
  getSalesPerformance,
  getTabularReport,
  getTaxSummary,
} from './reportsApi';
import type {
  BranchPerformanceReport,
  DiscountPerformanceReport,
  OperationalReport,
  PaymentReconciliationReport,
  RefundReconciliationReport,
  ReportCategory,
  SalesPerformanceReport,
  TabularReport,
  TaxSummaryReport,
} from './reportTypes';

type SalesReportKey =
  | 'sales-summary'
  | 'branch-performance'
  | 'tax-summary'
  | 'discount-performance'
  | 'payment-reconciliation'
  | 'refund-reconciliation'
  | 'sales-performance';
const fallbackSalesReports: Array<{
  key: SalesReportKey;
  title: string;
  description: string;
}> = [
  {
    key: 'sales-summary',
    title: 'Sales Summary',
    description: 'Posted invoices and reconciled sales grouped by business date.',
  },
  {
    key: 'branch-performance',
    title: 'Branch Performance',
    description: 'Compare authorized branch revenue, invoices and refunds.',
  },
  {
    key: 'tax-summary',
    title: 'Tax Summary',
    description: 'Taxable sales and tax component reconciliation.',
  },
  {
    key: 'discount-performance',
    title: 'Discount Performance',
    description: 'Manual, membership, loyalty and package adjustment impact.',
  },
  {
    key: 'payment-reconciliation',
    title: 'Payment Reconciliation',
    description: 'Succeeded collections and refunds grouped by payment method.',
  },
  {
    key: 'refund-reconciliation',
    title: 'Refund Reconciliation',
    description: 'Refund activity and net sales impact by business date.',
  },
  {
    key: 'sales-performance',
    title: 'Sales Performance',
    description: 'Top services, products and primary employees.',
  },
];

function today(): string {
  return new Date(Date.now() - new Date().getTimezoneOffset() * 60000).toISOString().slice(0, 10);
}
function monthStart(): string {
  const value = new Date();
  value.setDate(1);
  return new Date(value.getTime() - value.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
}

export function ReportsPage() {
  const { session } = useAuth();
  const { locale, t } = useLocale();
  const [from, setFrom] = useState(monthStart);
  const [to, setTo] = useState(today);
  const [range, setRange] = useState({ from, to });
  const [reportKey, setReportKey] = useState<SalesReportKey>('sales-summary');
  const [categoryKey, setCategoryKey] = useState('sales');
  const [catalog, setCatalog] = useState<ReportCategory[]>([]);
  const [catalogError, setCatalogError] = useState<ApiError | null>(null);
  const [catalogRetryKey, setCatalogRetryKey] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [report, setReport] = useState<OperationalReport | null>(null);
  const [branchReport, setBranchReport] = useState<BranchPerformanceReport | null>(null);
  const [taxReport, setTaxReport] = useState<TaxSummaryReport | null>(null);
  const [discountReport, setDiscountReport] = useState<DiscountPerformanceReport | null>(null);
  const [paymentReport, setPaymentReport] = useState<PaymentReconciliationReport | null>(null);
  const [refundReport, setRefundReport] = useState<RefundReconciliationReport | null>(null);
  const [salesReport, setSalesReport] = useState<SalesPerformanceReport | null>(null);
  const [tabularReport, setTabularReport] = useState<TabularReport | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [loading, setLoading] = useState(true);
  const [isExporting, setIsExporting] = useState(false);
  const pendingRequests = useRef(0);
  const exportLock = useRef(false);
  const reportSnapshotUtc = useRef(new Date().toISOString());
  const token = session?.accessToken;
  const numberLocale = adminLocaleTag(locale);
  const beginLoading = useCallback(() => {
    pendingRequests.current += 1;
    setLoading(true);
    let finished = false;
    return () => {
      if (finished) return;
      finished = true;
      pendingRequests.current = Math.max(0, pendingRequests.current - 1);
      if (pendingRequests.current === 0) setLoading(false);
    };
  }, []);
  const category = catalog.find((item) => item.key === categoryKey);
  const catalogDefinition = category?.reports.find((item) => item.key === reportKey);
  const fallbackDefinition =
    fallbackSalesReports.find((item) => item.key === reportKey) ?? fallbackSalesReports[0]!;
  const definition = catalogDefinition ?? {
    ...fallbackDefinition,
    isAvailable: true,
    setupMessage: null,
  };

  useEffect(() => {
    if (!token) return;
    let mounted = true;
    setCatalogError(null);
    getReportCatalog(token)
      .then((result) => {
        if (!mounted) return;
        setCatalog(result);
        setCatalogError(null);
      })
      .catch((reason: unknown) => {
        if (!mounted) return;
        setCatalogError(
          reason instanceof ApiError ? reason : new ApiError(0, t('Unable to load report catalog')),
        );
      });
    return () => {
      mounted = false;
    };
  }, [catalogRetryKey, t, token]);

  useEffect(() => {
    reportSnapshotUtc.current = new Date().toISOString();
    setPage(1);
  }, [range, reportKey, pageSize]);
  useEffect(() => {
    if (!token) return;
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    getOperationalReport(token, range.from, range.to)
      .then((result) => {
        if (mounted) setReport(result);
      })
      .catch((reason) => {
        if (mounted)
          setError(
            reason instanceof ApiError ? reason : new ApiError(0, t('Unable to load reports')),
          );
      })
      .finally(() => {
        finishLoading();
      });
    return () => {
      mounted = false;
      finishLoading();
    };
  }, [beginLoading, range, t, token]);
  useEffect(() => {
    if (!token || reportKey !== 'branch-performance') return;
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    getBranchPerformance(token, range.from, range.to)
      .then((result) => {
        if (mounted) setBranchReport(result);
      })
      .catch((reason) => {
        if (mounted)
          setError(
            reason instanceof ApiError
              ? reason
              : new ApiError(0, t('Unable to load branch performance')),
          );
      })
      .finally(() => {
        finishLoading();
      });
    return () => {
      mounted = false;
      finishLoading();
    };
  }, [beginLoading, range, reportKey, t, token]);
  useEffect(() => {
    if (!token || reportKey !== 'tax-summary') return;
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    getTaxSummary(token, range.from, range.to)
      .then((result) => {
        if (mounted) setTaxReport(result);
      })
      .catch((reason) => {
        if (mounted)
          setError(
            reason instanceof ApiError ? reason : new ApiError(0, t('Unable to load tax summary')),
          );
      })
      .finally(() => {
        finishLoading();
      });
    return () => {
      mounted = false;
      finishLoading();
    };
  }, [beginLoading, range, reportKey, t, token]);
  useEffect(() => {
    if (!token || reportKey !== 'discount-performance') return;
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    getDiscountPerformance(token, range.from, range.to)
      .then((result) => {
        if (mounted) setDiscountReport(result);
      })
      .catch((reason) => {
        if (mounted)
          setError(
            reason instanceof ApiError
              ? reason
              : new ApiError(0, t('Unable to load discount performance')),
          );
      })
      .finally(() => {
        finishLoading();
      });
    return () => {
      mounted = false;
      finishLoading();
    };
  }, [beginLoading, range, reportKey, t, token]);
  useEffect(() => {
    if (!token || reportKey !== 'payment-reconciliation') return;
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    getPaymentReconciliation(token, range.from, range.to)
      .then((result) => {
        if (mounted) setPaymentReport(result);
      })
      .catch((reason) => {
        if (mounted)
          setError(
            reason instanceof ApiError
              ? reason
              : new ApiError(0, t('Unable to load payment reconciliation')),
          );
      })
      .finally(() => {
        finishLoading();
      });
    return () => {
      mounted = false;
      finishLoading();
    };
  }, [beginLoading, range, reportKey, t, token]);

  useEffect(() => {
    if (!token || (reportKey !== 'refund-reconciliation' && reportKey !== 'sales-performance'))
      return;
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    const request =
      reportKey === 'refund-reconciliation'
        ? getRefundReconciliation(token, range.from, range.to).then((result) => {
            if (mounted) setRefundReport(result);
          })
        : getSalesPerformance(token, range.from, range.to).then((result) => {
            if (mounted) setSalesReport(result);
          });
    request
      .catch((reason) => {
        if (mounted)
          setError(
            reason instanceof ApiError ? reason : new ApiError(0, t('Unable to load report')),
          );
      })
      .finally(finishLoading);
    return () => {
      mounted = false;
      finishLoading();
    };
  }, [beginLoading, range, reportKey, t, token]);

  useEffect(() => {
    if (!token) return;
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    getTabularReport(
      token,
      reportKey,
      range.from,
      range.to,
      reportSnapshotUtc.current,
      page,
      pageSize,
    )
      .then((result) => {
        if (mounted) setTabularReport(result);
      })
      .catch((reason) => {
        if (mounted)
          setError(
            reason instanceof ApiError ? reason : new ApiError(0, t('Unable to load report')),
          );
      })
      .finally(finishLoading);
    return () => {
      mounted = false;
      finishLoading();
    };
  }, [beginLoading, categoryKey, page, pageSize, range, reportKey, t, token]);

  // Current controls ke saath response metadata match na kare to purane rows/total render nahi karne hain.
  const activeTabularReport =
    tabularReport &&
    tabularReport.reportKey === reportKey &&
    tabularReport.from === range.from &&
    tabularReport.to === range.to &&
    tabularReport.page === page &&
    tabularReport.pageSize === pageSize
      ? tabularReport
      : null;
  const money = (value: number) =>
    new Intl.NumberFormat(numberLocale, {
      style: 'currency',
      currency: report?.currencyCode ?? 'KWD',
      minimumFractionDigits: report?.currencyDecimalDigits ?? 3,
      maximumFractionDigits: report?.currencyDecimalDigits ?? 3,
    }).format(value);
  const totalRows = activeTabularReport?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalRows / pageSize));
  const formatTabularValue = (item: TabularReport['rows'][number]): string => {
    if (reportKey === 'branch-performance') {
      const branchRow = branchReport?.rows.find((row) => String(row.branchId) === item.key);
      if (branchRow)
        return new Intl.NumberFormat(numberLocale, {
          style: 'currency',
          currency: branchRow.currencyCode,
          minimumFractionDigits: branchRow.currencyDecimalDigits,
          maximumFractionDigits: branchRow.currencyDecimalDigits,
        }).format(item.value);
    }
    const monetaryReports = new Set([
      'sales-summary',
      'tax-summary',
      'discount-performance',
      'payment-reconciliation',
      'refund-reconciliation',
      'sales-performance',
      'service-performance',
      'service-category-performance',
      'package-performance',
      'new-customers',
      'returning-customers',
      'customer-spending',
      'membership-performance',
      'employee-sales',
      'commission-performance',
      'payroll-summary',
      'product-performance',
      'stock-valuation',
      'purchase-performance',
    ]);
    return monetaryReports.has(reportKey)
      ? money(item.value)
      : new Intl.NumberFormat(numberLocale).format(item.value || item.count);
  };
  async function exportCsv() {
    if (!token || exportLock.current) return;
    exportLock.current = true;
    setIsExporting(true);
    setError(null);
    try {
      const blob = await exportReport(
        token,
        reportKey,
        range.from,
        range.to,
        reportSnapshotUtc.current,
      );
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `${reportKey}-${range.from}-${range.to}.csv`;
      link.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 0);
    } catch {
      setError(new ApiError(0, t('Unable to export report')));
    } finally {
      exportLock.current = false;
      setIsExporting(false);
    }
  }

  return (
    <AdminPage
      badge={report ? `${report.branchCode} · ${report.branchName}` : undefined}
      breadcrumbs={[t('Management'), t('Reports')]}
      className="reports-page"
      title={t(definition.title)}
      subtitle={t(definition.description)}
      primaryAction={
        definition.isAvailable && session?.user.permissions.includes('reports.export') ? (
          <ActionButton
            disabled={isExporting}
            isLoading={isExporting}
            onClick={() => void exportCsv()}
          >
            {t(isExporting ? 'Exporting…' : 'Export CSV')}
          </ActionButton>
        ) : undefined
      }
    >
      <PageTabs label={t('Report categories')}>
        {(catalog.length
          ? catalog
          : [
              {
                key: 'sales',
                title: 'Sales & Finance',
                reports: fallbackSalesReports.map((item) => ({
                  ...item,
                  isAvailable: true,
                  setupMessage: null,
                })),
              },
            ]
        ).map((item) => (
          <ActionButton
            aria-selected={item.key === categoryKey}
            className={item.key === categoryKey ? 'is-active' : ''}
            key={item.key}
            onClick={() => {
              setCategoryKey(item.key);
              setReportKey(item.reports[0]!.key as SalesReportKey);
            }}
            type="button"
          >
            {t(item.title)} <small>{item.reports.length}</small>
          </ActionButton>
        ))}
      </PageTabs>
      <section className="shopify-section">
        <label>
          {t('Report')}{' '}
          <SelectInput
            value={reportKey}
            onChange={(event) => setReportKey(event.target.value as SalesReportKey)}
          >
            {(category?.reports ?? fallbackSalesReports).map((item) => (
              <option key={item.key} value={item.key}>
                {t(item.title)}
                {'isAvailable' in item && !item.isAvailable ? ` · ${t('Setup required')}` : ''}
              </option>
            ))}
          </SelectInput>
        </label>
      </section>
      <FilterBar summary={loading ? t('Loading…') : `${totalRows} ${t('rows')}`}>
        <label>
          {t('From')}{' '}
          <InputControl
            type="date"
            value={from}
            onChange={(event) => setFrom(event.target.value)}
          />
        </label>
        <label>
          {t('To')}{' '}
          <InputControl type="date" value={to} onChange={(event) => setTo(event.target.value)} />
        </label>
        <label>
          {t('Rows')}{' '}
          <SelectInput
            value={pageSize}
            onChange={(event) => setPageSize(Number(event.target.value))}
          >
            <option>25</option>
            <option>50</option>
            <option>100</option>
          </SelectInput>
        </label>
        <ActionButton
          disabled={!from || !to || from > to || loading}
          onClick={() => setRange({ from, to })}
        >
          {t('Apply filters')}
        </ActionButton>
      </FilterBar>
      {catalogError && (
        <div className="customer-error-actions">
          <InlineAlert
            title={t('Report catalog unavailable')}
            message={t(
              'Report availability may be incomplete until the catalog loads successfully.',
            )}
            tone="info"
          />
          <ActionButton
            disabled={loading}
            onClick={() => setCatalogRetryKey((value) => value + 1)}
            variant="secondary"
          >
            {t('Retry report catalog')}
          </ActionButton>
        </div>
      )}
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {!definition.isAvailable && (
        <InlineAlert
          title={t('Setup required')}
          message={t(definition.setupMessage ?? 'This report is not available yet.')}
          tone="info"
        />
      )}
      {report && definition.isAvailable && (
        <>
          <section className="shopify-summary-grid">
            {(categoryKey !== 'sales'
              ? [
                  ['Total rows', String(activeTabularReport?.totalCount ?? 0)],
                  ['Page', String(activeTabularReport?.page ?? page)],
                ]
              : reportKey === 'discount-performance'
                ? [
                    ['Gross sales', money(discountReport?.grossSales ?? 0)],
                    ['Discounts', money(discountReport?.discountAmount ?? 0)],
                    ['Net before tax', money(discountReport?.netBeforeTax ?? 0)],
                    ['Sources', String(discountReport?.rows.length ?? 0)],
                  ]
                : reportKey === 'payment-reconciliation'
                  ? [
                      ['Collected', money(paymentReport?.collectedAmount ?? 0)],
                      ['Refunded', money(paymentReport?.refundedAmount ?? 0)],
                      ['Net collected', money(paymentReport?.netCollected ?? 0)],
                      ['Methods', String(paymentReport?.rows.length ?? 0)],
                    ]
                  : reportKey === 'refund-reconciliation'
                    ? [
                        ['Refunded', money(refundReport?.refundedAmount ?? 0)],
                        ['Refund transactions', String(refundReport?.refundCount ?? 0)],
                        ['Affected days', String(refundReport?.rows.length ?? 0)],
                      ]
                    : reportKey === 'sales-performance'
                      ? [
                          ['Net sales', money(salesReport?.netSales ?? 0)],
                          ['Items', String(salesReport?.rows.length ?? 0)],
                        ]
                      : reportKey === 'tax-summary'
                        ? [
                            ['Taxable amount', money(taxReport?.taxableAmount ?? 0)],
                            ['Tax amount', money(taxReport?.taxAmount ?? 0)],
                            ['Tax components', String(taxReport?.rows.length ?? 0)],
                          ]
                        : reportKey === 'branch-performance'
                          ? [
                              ['Authorized branches', String(branchReport?.rows.length ?? 0)],
                              [
                                'Invoices',
                                String(
                                  branchReport?.rows.reduce(
                                    (sum, item) => sum + item.invoiceCount,
                                    0,
                                  ) ?? 0,
                                ),
                              ],
                            ]
                          : metrics(report, reportKey, money)
            ).map(([label, value]) => (
              <article className="shopify-summary-card" key={label}>
                <small>{t(label ?? '')}</small>
                <h2>{value}</h2>
              </article>
            ))}
          </section>
          <section className="shopify-section">
            <header className="shopify-section__header">
              <div>
                <h2>{t(definition.title)}</h2>
                <p>{t('Results for the active filters')}</p>
              </div>
              <span>
                {totalRows} {t('rows')}
              </span>
            </header>
            {(activeTabularReport?.rows ?? []).map((item) => (
              <ReportRow
                key={item.key}
                label={item.label}
                detail={`${item.detail} · ${item.count}`}
                value={formatTabularValue(item)}
              />
            ))}
            {totalRows === 0 && !loading && (
              <div className="report-empty-state">
                <span className="report-empty-state__icon">
                  <Icon name="reports" size={22} />
                </span>
                <strong>{t('No report data found for the selected filters.')}</strong>
              </div>
            )}
          </section>
          <div className="admin-pagination">
            <ActionButton
              disabled={loading || page <= 1}
              onClick={() => setPage((value) => value - 1)}
              variant="secondary"
            >
              {t('Previous')}
            </ActionButton>
            <span>
              {t('Page')} {page} {t('of')} {totalPages}
            </span>
            <ActionButton
              disabled={loading || page >= totalPages}
              onClick={() => setPage((value) => value + 1)}
              variant="secondary"
            >
              {t('Next')}
            </ActionButton>
          </div>
        </>
      )}
    </AdminPage>
  );
}

function metrics(
  report: OperationalReport,
  key: SalesReportKey,
  money: (value: number) => string,
): Array<[string, string]> {
  if (key === 'payment-reconciliation')
    return [
      ['Net collected', money(report.paymentMethods.reduce((sum, item) => sum + item.value, 0))],
      ['Payment rows', String(report.paymentMethods.reduce((sum, item) => sum + item.count, 0))],
    ];
  if (key === 'refund-reconciliation')
    return [
      ['Refunds', money(report.refunds)],
      ['Net sales', money(report.netSales)],
      ['Invoices', String(report.invoiceCount)],
    ];
  if (key === 'sales-performance')
    return [
      ['Top services', String(report.topServices.length)],
      ['Top products', String(report.topProducts.length)],
      ['Top employees', String(report.topEmployees.length)],
      ['Low stock', String(report.lowStockProductCount)],
    ];
  return [
    ['Net sales', money(report.netSales)],
    ['Gross sales', money(report.grossSales)],
    ['Discounts', money(report.discounts)],
    ['Tax', money(report.tax)],
    ['Refunds', money(report.refunds)],
    ['Invoices', String(report.invoiceCount)],
  ];
}

function ReportRow({ label, detail, value }: { label: string; detail: string; value: string }) {
  return (
    <div className="shopify-operation-row">
      <div>
        <strong>{label}</strong>
        <p>{detail}</p>
      </div>
      <span>{value}</span>
    </div>
  );
}
