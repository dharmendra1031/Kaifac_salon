import { useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { adminLocaleTag } from '../../app/localeFormatting';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { AdminPage, FilterBar, PageTabs } from '../../shared/AdminSystem';
import { SearchableSelect } from '../../shared/SearchableSelect';
import { DayClosingReportView } from './DayClosingReportView';
import {
  InlineAlert,
  Icon,
  InputControl,
  ActionButton,
  SelectInput,
  type IconName,
} from '../../shared/ui';
import {
  exportReport,
  printReport,
  getBranchPerformance,
  getDiscountPerformance,
  getOperationalReport,
  getPaymentReconciliation,
  getRefundReconciliation,
  getReportCatalog,
  getReportFilterOptions,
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
  ReportFilterOptions,
  ReportFilterSelection,
  SalesPerformanceReport,
  TabularReport,
  TaxSummaryReport,
} from './reportTypes';

type ReportViewMode = 'summary' | 'details';

const singleDateReportKeys = new Set([
  'daily-sales',
  'daily-sales-summary',
  'daily-collection-report',
  'daily-closing-report',
  'daily-appointment-report',
]);

const reportCategoryIcons: Record<string, IconName> = {
  'dashboard-management': 'dashboard',
  'sales-reports': 'reports',
  sales: 'reports',
  'branch-reports': 'branch',
  'staff-reports': 'customers',
  'customer-reports': 'customers',
  'appointment-reports': 'calendar',
  'service-reports': 'services',
  'product-retail-reports': 'sparkles',
  'inventory-reports': 'building',
  'purchase-reports': 'arrow',
  'payment-collection-reports': 'reports',
  'membership-reports': 'shield',
  'package-reports': 'sparkles',
  'voucher-coupon-reports': 'mail',
  'expense-reports': 'reports',
  'financial-reports': 'reports',
  'marketing-reports': 'sparkles',
  'audit-security-reports': 'shield',
};

const arabicTargetStatuses: Record<string, string> = {
  'Achieved': 'محقق',
  'Below target': 'أقل من الهدف',
  'Zero Target': 'الهدف صفر',
  'Scope mismatch': 'نطاق الفروع غير مكتمل',
  'Target below 1 unit': 'الهدف اليومي ضئيل',
};

function categoryIcon(key: string): IconName {
  return reportCategoryIcons[key] ?? 'reports';
}

function metricIcon(label: string): IconName {
  const normalized = label.toLowerCase();
  if (normalized.includes('invoice')) return 'reports';
  if (normalized.includes('branch')) return 'branch';
  if (normalized.includes('customer')) return 'customers';
  if (normalized.includes('tax')) return 'shield';
  if (normalized.includes('payment') || normalized.includes('collected')) return 'check';
  if (normalized.includes('service')) return 'services';
  return 'reports';
}

const fallbackSalesReports: Array<{
  key: string;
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

const fallbackSalesReportSuite: Array<{
  key: string;
  title: string;
  description: string;
}> = [
    {
      key: 'daily-sales',
      title: 'Daily Sales Report',
      description: 'Sales summary for a single business date.',
    },
    {
      key: 'sales-summary',
      title: 'Date-wise Sales Report',
      description: 'Sales grouped by business date for the selected period.',
    },
    {
      key: 'invoice-wise-sales',
      title: 'Invoice-wise Sales Report',
      description: 'Posted sales listed invoice by invoice.',
    },
    {
      key: 'branch-performance',
      title: 'Branch-wise Sales Report',
      description: 'Sales comparison across authorized branches.',
    },
    {
      key: 'service-performance',
      title: 'Service-wise Sales Report',
      description: 'Service quantity and sales performance.',
    },
    {
      key: 'customer-wise-sales',
      title: 'Customer-wise Sales Report',
      description: 'Customer invoice count and net sales.',
    },
  ];
// Sales columns follow the actual report values; other report categories stay unchanged.
type SalesDetailColumn = readonly [string, string];

// Use only columns that describe real fields for each Sales report.
const salesDetailColumns: Record<string, readonly SalesDetailColumn[]> = {
  'daily-sales': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Customer Name', 'customer'],
    ['Customer Mobile', 'mobile'], ['Service Name', 'item'], ['Staff Name', 'staff'],
    ['Service Qty', 'quantity'], ['Service Amount', 'value'], ['Unit Price', 'secondaryValue'],
  ],
  'sales-summary': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Customer Name', 'customer'],
    ['Customer Mobile', 'mobile'], ['Service Name', 'item'], ['Staff Name', 'staff'],
    ['Service Qty', 'quantity'], ['Service Amount', 'value'], ['Unit Price', 'secondaryValue'],
  ],
  'invoice-wise-sales': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Customer Name', 'customer'],
    ['Customer Mobile', 'mobile'], ['Invoice Items', 'item'], ['Staff Name', 'staff'],
    ['Total Qty', 'quantity'], ['Net Sales', 'value'], ['Refunds', 'secondaryValue'],
  ],
  'branch-performance': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Branch', 'branch'],
    ['Customer Name', 'customer'], ['Customer Mobile', 'mobile'], ['Staff Name', 'staff'],
    ['Net Sales', 'value'], ['Refunds', 'secondaryValue'],
  ],
  'service-performance': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Service Name', 'item'],
    ['Customer Name', 'customer'], ['Staff Name', 'staff'], ['Service Qty', 'quantity'],
    ['Net Sales', 'value'], ['Tax', 'secondaryValue'],
  ],
  'product-wise-sales': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Product', 'item'],
    ['Customer Name', 'customer'], ['Staff Name', 'staff'], ['Qty', 'quantity'],
    ['Net Sales', 'value'], ['Cost', 'secondaryValue'],
  ],
  'staff-wise-sales': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Staff Name', 'staff'],
    ['Service Name', 'item'], ['Customer Name', 'customer'], ['Service Qty', 'quantity'],
    ['Net Sales', 'value'], ['Discount', 'secondaryValue'],
  ],
  'customer-wise-sales': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Customer Name', 'customer'],
    ['Customer Mobile', 'mobile'], ['Staff Name', 'staff'],
    ['Net Sales', 'value'], ['Refunds', 'secondaryValue'],
  ],
  'discount-report': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Customer Name', 'customer'],
    ['Discount Type', 'item'], ['Scope', 'category'], ['Reason', 'reason'],
    ['Staff Name', 'staff'], ['Discount Amount', 'value'], ['Requested Value', 'secondaryValue'],
  ],
  'cancelled-invoice-report': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Customer Name', 'customer'],
    ['Invoice Items', 'item'], ['Staff Name', 'staff'], ['Reason', 'reason'],
    ['Invoice Amount', 'value'], ['Refunds', 'secondaryValue'],
  ],
  'refund-return-report': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Return No.', 'reference'],
    ['Customer Name', 'customer'], ['Returned Item', 'item'], ['Staff Name', 'staff'],
    ['Returned Qty', 'quantity'], ['Reason', 'reason'],
    ['Return Amount', 'value'], ['Tax', 'secondaryValue'],
  ],
  'void-invoice-report': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Customer Name', 'customer'],
    ['Staff Name', 'staff'], ['Reason', 'reason'],
    ['Invoice Amount', 'value'], ['Refunds', 'secondaryValue'],
  ],
  'tax-vat-sales-report': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Customer Name', 'customer'],
    ['Service / Item', 'item'], ['Staff Name', 'staff'], ['Tax Type', 'category'],
    ['Tax Rate', 'reference'], ['Tax Amount', 'value'], ['Taxable Amount', 'secondaryValue'],
  ],
  'net-sales-vs-gross-sales': [
    ['Date', 'date'], ['Invoice No.', 'invoice'], ['Branch', 'branch'],
    ['Customer Name', 'customer'],
    ['Customer Mobile', 'mobile'], ['Staff Name', 'staff'],
    ['Gross Sales', 'value'], ['Net Sales', 'secondaryValue'],
  ],
};

const customerInsightHeadings: Record<string, readonly [string, string, string, string, string]> = {
  'branch-wise-activity': ['Branch', 'Last Activity', 'Events', 'Active Users', 'Action Types'],
  'branch-new-vs-existing-customers': ['Branch', 'Customer Classification', 'Total Customers', 'New Customers', 'Existing Customers'],
  'customer-retention-report': ['Customer', 'Mobile / Period', 'Invoices', 'Net Sales', 'Average Invoice'],
  'customer-retention': ['Customer', 'Mobile / Period', 'Invoices', 'Net Sales', 'Average Invoice'],
  'customer-churn': ['Customer', 'Previous Period', 'Previous Invoices', 'Previous Net Sales', 'Average Invoice'],
  'customer-reactivation-report': ['Customer', 'Return / Inactive Period', 'Invoices', 'Net Sales', 'Average Invoice'],
};

const salesReportHeaders: Record<string, readonly [string, string, string, string, string]> = {
  'daily-sales': ['Date', 'Details', 'Invoices', 'Net Sales', 'Refunds'],
  'sales-summary': ['Date', 'Details', 'Invoices', 'Net Sales', 'Refunds'],
  'invoice-wise-sales': ['Invoice No.', 'Date / Customer / Staff', 'Invoices', 'Net Sales', 'Refunds'],
  'branch-performance': ['Branch', 'Branch Details', 'Invoice Count', 'Net Sales', 'Refunds'],
  'service-performance': ['Service', 'Staff / Details', 'Service Qty', 'Net Sales', 'Tax'],
  'product-wise-sales': ['Product', 'Product Details', 'Qty', 'Net Sales', 'Cost'],
  'staff-wise-sales': ['Staff', 'Service Details', 'Service Qty', 'Net Sales', 'Discount'],
  'customer-wise-sales': ['Customer', 'Customer Mobile', 'Invoices', 'Net Sales', 'Refunds'],
  'discount-report': ['Discount Type', 'Discount Source', 'Discounts', 'Discount Amount', 'Invoices'],
  'cancelled-invoice-report': ['Invoice No.', 'Customer / Staff / Reason', 'Invoices', 'Invoice Amount', 'Refunds'],
  'refund-return-report': ['Invoice No.', 'Date / Reason', 'Lines', 'Return Amount', 'Tax'],
  'void-invoice-report': ['Invoice No.', 'Customer / Staff / Reason', 'Invoices', 'Invoice Amount', 'Refunds'],
  'tax-vat-sales-report': ['Tax Type', 'Tax Code', 'Lines', 'Tax Amount', 'Taxable Amount'],
  'net-sales-vs-gross-sales': ['Date', 'Comparison', 'Invoices', 'Gross Sales', 'Net Sales'],
};

function today(): string {
  return new Date(Date.now() - new Date().getTimezoneOffset() * 60000).toISOString().slice(0, 10);
}
function monthStart(): string {
  const value = new Date();
  value.setDate(1);
  return new Date(value.getTime() - value.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
}

// Calendar-month default for Monthly Sales Summary; manual From/To edits stay available.
function calendarMonth(value: string): { from: string; to: string } {
  const month = value.slice(0, 7);
  const year = Number(month.slice(0, 4));
  const monthNumber = Number(month.slice(5, 7));
  const lastDay = new Date(year, monthNumber, 0).getDate();
  return { from: `${month}-01`, to: `${month}-${String(lastDay).padStart(2, '0')}` };
}

// Report filters accept a typed DD/MM/YYYY date as well as the native calendar.
// Keep the report API's YYYY-MM-DD format unchanged.
function reportDateDisplay(iso: string): string {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(iso)) return '';
  const [year, month, day] = iso.split('-');
  return `${day}/${month}/${year}`;
}

function reportDateIso(display: string): string | null {
  const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(display.trim());
  if (!match) return null;
  const [, day, month, year] = match;
  const parsed = new Date(Date.UTC(Number(year), Number(month) - 1, Number(day)));
  if (
    parsed.getUTCFullYear() !== Number(year) ||
    parsed.getUTCMonth() + 1 !== Number(month) ||
    parsed.getUTCDate() !== Number(day)
  ) return null;
  return `${year}-${month}-${day}`;
}

function ReportDateField({
  value,
  label,
  onChange,
}: {
  value: string;
  label: string;
  onChange: (iso: string) => void;
}) {
  const [typed, setTyped] = useState(() => reportDateDisplay(value));
  const calendarRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    setTyped(reportDateDisplay(value));
  }, [value]);

  return (
    <span style={{ display: 'flex', alignItems: 'center', gap: 6, minWidth: 0 }}>
      <InputControl
        type="text"
        className="date-input"
        aria-label={`${label} (DD/MM/YYYY)`}
        autoComplete="off"
        inputMode="numeric"
        maxLength={10}
        placeholder="DD/MM/YYYY"
        value={typed}
        onChange={(event) => {
          const next = event.target.value;
          setTyped(next);
          if (!next.trim()) onChange('');
          else {
            const iso = reportDateIso(next);
            if (iso) onChange(iso);
          }
        }}
        onBlur={() => {
          // Don't leave an invalid typed date visible as an applied filter.
          if (typed && !reportDateIso(typed)) setTyped(reportDateDisplay(value));
        }}
        style={{ flex: '1 1 0', minWidth: 0 }}
      />
      <span style={{ position: 'relative', flex: '0 0 auto' }}>
        <ActionButton
          type="button"
          className="icon-button"
          aria-label={`${label}: choose date from calendar`}
          title={`${label}: calendar`}
          onClick={() => {
            const picker = calendarRef.current;
            if (picker?.showPicker) picker.showPicker();
            else picker?.focus();
          }}
        >
          <Icon name="calendar" size={18} />
        </ActionButton>
        <input
          ref={calendarRef}
          type="date"
          aria-label={`${label} native calendar`}
          tabIndex={-1}
          value={value}
          onChange={(event) => onChange(event.target.value)}
          style={{
            position: 'absolute',
            right: 0,
            top: 0,
            width: 1,
            height: 1,
            opacity: 0,
            pointerEvents: 'none',
          }}
        />
      </span>
    </span>
  );
}

function emptyReportFilterOptions(): ReportFilterOptions {
  return {
    invoices: [],
    services: [],
    employees: [],
    customers: [],
    products: [],
    paymentMethods: [],
  };
}

export function ReportsPage() {
  const { session } = useAuth();
  const { locale, t } = useLocale();
  const [from, setFrom] = useState(monthStart);
  const [to, setTo] = useState(today);
  const [range, setRange] = useState({ from, to });
  const [reportKey, setReportKey] = useState('sales-summary');
  const [categoryKey, setCategoryKey] = useState('sales-reports');
  const [catalog, setCatalog] = useState<ReportCategory[]>([]);
  const [catalogError, setCatalogError] = useState<ApiError | null>(null);
  const [catalogRetryKey, setCatalogRetryKey] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [viewMode, setViewMode] = useState<ReportViewMode>('summary');
  const [branchFilterId, setBranchFilterId] = useState<number | null>(null);
  const [reportFilters, setReportFilters] = useState<ReportFilterSelection>({});
  const [reportFilterOptions, setReportFilterOptions] =
    useState<ReportFilterOptions>(emptyReportFilterOptions);
  const [report, setReport] = useState<OperationalReport | null>(null);
  const [branchReport, setBranchReport] = useState<BranchPerformanceReport | null>(null);
  const [taxReport, setTaxReport] = useState<TaxSummaryReport | null>(null);
  const [discountReport, setDiscountReport] = useState<DiscountPerformanceReport | null>(null);
  const [paymentReport, setPaymentReport] = useState<PaymentReconciliationReport | null>(null);
  const [refundReport, setRefundReport] = useState<RefundReconciliationReport | null>(null);
  const [salesReport, setSalesReport] = useState<SalesPerformanceReport | null>(null);
  const [tabularReport, setTabularReport] = useState<TabularReport | null>(null);
  const [loadedTabularScope, setLoadedTabularScope] = useState('');
  const [error, setError] = useState<ApiError | null>(null);
  const [printNotice, setPrintNotice] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [isExporting, setIsExporting] = useState(false);
  const [isPrinting, setIsPrinting] = useState(false);
  const printLock = useRef(false);
  const pendingRequests = useRef(0);
  const exportLock = useRef(false);
  const selectedReportKeyRef = useRef(reportKey);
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
  const clearVisibleReportData = useCallback(() => {
    setTabularReport(null);
    setReport(null);
    setBranchReport(null);
    setTaxReport(null);
    setDiscountReport(null);
    setPaymentReport(null);
    setRefundReport(null);
    setSalesReport(null);
    setError(null);
    setPrintNotice(null);
  }, []);
  const category = catalog.find((item) => item.key === categoryKey);
  const catalogDefinition = category?.reports.find((item) => item.key === reportKey);
  const fallbackReports =
    categoryKey === 'sales-reports' ? fallbackSalesReportSuite : fallbackSalesReports;
  const fallbackDefinition =
    fallbackReports.find((item) => item.key === reportKey) ?? fallbackReports[0]!;
  const definition = catalogDefinition ?? {
    ...fallbackDefinition,
    isAvailable: true,
    supportsDetails: fallbackDefinition.key !== 'sales-performance',
    setupMessage: null,
  };

  const isSingleDateReport = singleDateReportKeys.has(reportKey);
  const supportsDetails = definition.supportsDetails;
  // Every report defaults to all branches authorized for the current user.
  // A concrete selection narrows that report to one branch.
  const usesBranchFilter = true;
  const selectedBranchId = branchFilterId;

  // Sales-only filters; unrelated report screens retain their existing behavior.
  const salesFilterFields: Record<string, readonly (keyof ReportFilterSelection)[]> = {
    "daily-sales": [
        "invoiceId",
        "serviceId",
        "employeeId",
        "paymentMethodCode"
    ],
    "sales-summary": [
        "invoiceId",
        "serviceId",
        "productId",
        "employeeId",
        "paymentMethodCode"
    ],
    "invoice-wise-sales": [
        "invoiceId",
        "serviceId",
        "employeeId",
        "customerId",
        "productId",
        "paymentMethodCode"
    ],
    "branch-performance": [],
    "service-performance": [
        "serviceId",
        "employeeId",
        "invoiceId"
    ],
    "product-wise-sales": [
        "productId",
        "invoiceId"
    ],
    "staff-wise-sales": [
        "employeeId",
        "serviceId",
        "invoiceId"
    ],
    "customer-wise-sales": [
        "customerId",
        "invoiceId",
        "paymentMethodCode"
    ],
    "discount-report": ["invoiceId"],
    "cancelled-invoice-report": [
        "invoiceId"
    ],
    "refund-return-report": [
        "invoiceId"
    ],
    "void-invoice-report": [
        "invoiceId"
    ],
    "tax-vat-sales-report": [
        "invoiceId",
        "serviceId",
        "productId"
    ],
    "net-sales-vs-gross-sales": [
        "invoiceId",
        "paymentMethodCode"
    ]
};
  const hasStaffSalesLayout = categoryKey === 'staff-reports' &&
    ['staff-sales-report', 'staff-wise-service-sales', 'staff-performance-ranking',
      'staff-target-vs-achievement', 'staff-average-bill-value',
      'staff-discount-given', 'staff-wise-daily-collection', 'staff-customer-count'].includes(reportKey);
  const hasStaffEmployeeFilter = categoryKey === 'staff-reports' &&
    definition.isAvailable;
  const activeSalesFilterFields: readonly (keyof ReportFilterSelection)[] =
    categoryKey === 'sales-reports'
      ? (salesFilterFields[reportKey] ?? [])
      : hasStaffEmployeeFilter ? ['employeeId'] : [];
  const usesSalesSpecificFilters = activeSalesFilterFields.length > 0;
  const isDateSelectionPending =
    from !== range.from || (isSingleDateReport ? from !== range.to : to !== range.to);
  const hasSelectedSalesFilters =
    categoryKey === 'sales-reports' &&
    Object.values(reportFilters).some((value) => value !== null && value !== undefined && value !== '');
  // Each response is scoped to the complete filter set and view.
  const currentTabularScope = JSON.stringify({
    categoryKey, reportKey, from: range.from, to: range.to, selectedBranchId,
    viewMode, page, pageSize, reportFilters,
  });
  const salesFilterControls = [
    { field: 'invoiceId', title: 'Invoice', placeholder: 'All Invoices', search: 'Search invoice', options: reportFilterOptions.invoices },
    { field: 'serviceId', title: 'Service', placeholder: 'All Services', search: 'Search service', options: reportFilterOptions.services },
    { field: 'employeeId', title: 'Staff', placeholder: 'All Staff', search: 'Search staff', options: reportFilterOptions.employees },
    { field: 'customerId', title: 'Customer', placeholder: 'All Customers', search: 'Search customer', options: reportFilterOptions.customers },
    { field: 'productId', title: 'Product', placeholder: 'All Products', search: 'Search product', options: reportFilterOptions.products },
    { field: 'paymentMethodCode', title: 'Payment Method', placeholder: 'All Payment Methods', search: 'Search payment method', options: reportFilterOptions.paymentMethods },
  ] as const;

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
    selectedReportKeyRef.current = reportKey;
    reportSnapshotUtc.current = new Date().toISOString();
    setPage(1);
    clearVisibleReportData();
  }, [clearVisibleReportData, range, reportKey]);

  useEffect(() => {
    setPage(1);
    setTabularReport(null);
    setError(null);
    setPrintNotice(null);
  }, [viewMode]);

  useEffect(() => {
    setPage(1);
    setTabularReport(null);
  }, [pageSize]);
  useEffect(() => {
    if (!token || reportKey === 'daily-closing-report') {
      setLoading(false);
      return;
    }
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    getOperationalReport(token, range.from, range.to, selectedBranchId)
      .then((result) => {
        if (mounted && selectedReportKeyRef.current === reportKey) {
          setReport(result);
        }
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
  }, [beginLoading, range, reportKey, selectedBranchId, t, token]);
  useEffect(() => {
    if (!token || reportKey !== 'branch-performance') return;
    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    getBranchPerformance(token, range.from, range.to)
      .then((result) => {
        if (mounted && selectedReportKeyRef.current === reportKey) setBranchReport(result);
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
        if (mounted && selectedReportKeyRef.current === reportKey) setTaxReport(result);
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
        if (mounted && selectedReportKeyRef.current === reportKey) setDiscountReport(result);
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
        if (mounted && selectedReportKeyRef.current === reportKey) setPaymentReport(result);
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
          if (mounted && selectedReportKeyRef.current === reportKey) setRefundReport(result);
        })
        : getSalesPerformance(token, range.from, range.to).then((result) => {
          if (mounted && selectedReportKeyRef.current === reportKey) setSalesReport(result);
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
    if (!token || !definition.isAvailable || !usesSalesSpecificFilters) {
      setReportFilterOptions(emptyReportFilterOptions());
      return;
    }

    let mounted = true;
    getReportFilterOptions(
      token,
      reportKey,
      range.from,
      range.to,
      reportSnapshotUtc.current,
      selectedBranchId,
    )
      .then((result) => {
        if (mounted && selectedReportKeyRef.current === reportKey) {
          setReportFilterOptions(result);
        }
      })
      .catch((reason: unknown) => {
        if (mounted) {
          setError(
            reason instanceof ApiError
              ? reason
              : new ApiError(0, t('Unable to load report filters')),
          );
        }
      });

    return () => {
      mounted = false;
    };
  }, [
    definition.isAvailable,
    range,
    reportKey,
    selectedBranchId,
    t,
    token,
    usesSalesSpecificFilters,
  ]);

  useEffect(() => {
    if (!token || !definition.isAvailable ||
        (reportKey === 'daily-closing-report' && selectedBranchId !== null)) {
      setTabularReport(null);
      setError(null);
      return;
    }

    let mounted = true;
    const finishLoading = beginLoading();
    setError(null);
    const requestScope = currentTabularScope;
    getTabularReport(
      token,
      reportKey,
      range.from,
      range.to,
      reportSnapshotUtc.current,
      page,
      pageSize,
      viewMode,
      selectedBranchId,
      reportFilters,
    )
      .then((result) => {
        if (
          mounted &&
          selectedReportKeyRef.current === reportKey &&
          result.reportKey === reportKey
        ) {
          setTabularReport(result);
          setLoadedTabularScope(requestScope);
        }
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
  }, [
    beginLoading,
    categoryKey,
    currentTabularScope,
    definition.isAvailable,
    page,
    pageSize,
    range,
    reportKey,
    reportFilters,
    selectedBranchId,
    t,
    token,
    viewMode,
  ]);

  // Current controls ke saath response metadata match na kare to purane rows/total render nahi karne hain.
  const activeTabularReport =
    !isDateSelectionPending &&
      loadedTabularScope === currentTabularScope &&
      tabularReport &&
      tabularReport.reportKey === reportKey &&
      tabularReport.viewMode === viewMode &&
      tabularReport.from === range.from &&
      tabularReport.to === range.to &&
      tabularReport.page === page &&
      tabularReport.pageSize === pageSize &&
      (!usesBranchFilter || tabularReport.branchId === (selectedBranchId ?? 0))
      ? tabularReport
      : null;

  const scopedBranchRows =
    branchReport?.rows.filter(
      (row) => selectedBranchId === null || row.branchId === selectedBranchId,
    ) ?? [];

  const money = (value: number) =>
    new Intl.NumberFormat(numberLocale, {
      style: 'currency',
      currency: activeTabularReport?.currencyCode ?? report?.currencyCode ?? 'KWD',
      minimumFractionDigits:
        activeTabularReport?.currencyDecimalDigits ?? report?.currencyDecimalDigits ?? 3,
      maximumFractionDigits:
        activeTabularReport?.currencyDecimalDigits ?? report?.currencyDecimalDigits ?? 3,
    }).format(value);
  const totalRows = activeTabularReport?.totalCount ?? 0;
  const dashboardFirstNumericIndex = activeTabularReport?.rows[0]?.dashboard?.totals
    .findIndex((total) => total !== null) ?? -1;
  const formatCount = (value: number) => new Intl.NumberFormat(numberLocale).format(value);
  const hasActiveReportData = activeTabularReport !== null && totalRows > 0;
  const totalPages = Math.max(1, Math.ceil(totalRows / pageSize));
  const formatTabularValue = (item: TabularReport['rows'][number]): string => {
    if (reportKey === 'branch-performance') {
      const branchId = item.key.split(':', 1)[0];
      const branchRow = branchReport?.rows.find((row) => String(row.branchId) === branchId);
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
      'daily-sales',
      'invoice-wise-sales',
      'product-wise-sales',
      'customer-wise-sales',
      'discount-report',
      'cancelled-invoice-report',
      'refund-return-report',
      'void-invoice-report',
      'tax-vat-sales-report',
      'net-sales-vs-gross-sales',
      'branch-sales-comparison',
      'branch-collection-report',
      'branch-wise-payment-method',
      'tax-summary',
      'discount-performance',
      'payment-reconciliation',
      'refund-reconciliation',
      'sales-performance',
      'service-performance',
      'service-wise-revenue',
      'service-wise-discount',
      'service-wise-tax',
      'branch-service-performance',
      'branch-wise-service-performance',
      'top-selling-products-report',
      'slow-moving-products',
      'payment-collection-report',
      'cash-collection',
      'knet-collection',
      'card-collection',
      'online-payment-collection',
      'wamd-payment-collection',
      'payment-method-summary',
      'cashier-wise-collection',
      'branch-wise-collection',
      'staff-wise-collection',
      'staff-incentive-report',
      'staff-target-vs-achievement',
      'service-category-performance',
      'package-performance',
      'new-customers',
      'returning-customers',
      'customer-spending',
      'customer-retention-report',
      'customer-retention',
      'customer-churn',
      'customer-reactivation-report',
      'membership-performance',
      'employee-sales',
      'staff-wise-sales',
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
  const salesHeadings = salesReportHeaders[reportKey];
  const configuredSalesDetailColumns = salesDetailColumns[reportKey] ?? [];
  const activeSalesDetailColumns = selectedBranchId === null &&
      configuredSalesDetailColumns.length > 0 &&
      !configuredSalesDetailColumns.some(([, field]) => field === 'branch')
    ? [...configuredSalesDetailColumns, ['Branch', 'branch'] as const]
    : configuredSalesDetailColumns;
  const compactSalesColumns =
    viewMode === 'summary' &&
    (reportKey === 'daily-sales' ||
      reportKey === 'sales-summary' ||
      reportKey === 'branch-performance' ||
      reportKey === 'net-sales-vs-gross-sales');
  const salesDisplayText = (value: string) =>
    formatReportDisplayText(value).replace(
      /\b(\d{2})-(\d{2})-(\d{4})\b/g,
      '$1/$2/$3',
    );
  const salesSecondary = (value: number) =>
    reportKey === 'discount-report' ? formatCount(value) : money(value);

  async function exportCsv() {
    if (!token || exportLock.current || !activeTabularReport || loading) return;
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
        viewMode,
        selectedBranchId,
        reportFilters,
      );
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `${reportKey}-${viewMode}-${range.from}-${range.to}.csv`;
      link.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 0);
    } catch {
      setError(new ApiError(0, t('Unable to export report')));
    } finally {
      exportLock.current = false;
      setIsExporting(false);
    }
  }
  async function printPdf() {
    if (!token || printLock.current || !activeTabularReport || loading) return;
    if (activeTabularReport.totalCount === 0) {
      setError(null);
      setPrintNotice(t('No report data found for the selected filters.'));
      return;
    }
    setPrintNotice(null);

    printLock.current = true;
    setIsPrinting(true);
    setError(null);

    const previewWindow = window.open('', '_blank');

    if (!previewWindow) {
      printLock.current = false;
      setIsPrinting(false);

      setError(
        new ApiError(0, t('Unable to print report'), t('Please allow pop-ups for this site.')),
      );

      return;
    }

    try {
      const language: 'en' | 'ar' = locale === 'ar' ? 'ar' : 'en';

      const blob = await printReport(
        token,
        reportKey,
        range.from,
        reportKey === 'daily-sales' ? range.from : range.to,
        reportSnapshotUtc.current,
        viewMode,
        language,
        selectedBranchId,
        reportFilters,
      );

      const url = URL.createObjectURL(blob);

      previewWindow.location.href = url;

      window.setTimeout(() => URL.revokeObjectURL(url), 300000);
    } catch (reason: unknown) {
      previewWindow.close();

      const printError =
        reason instanceof ApiError ? reason : new ApiError(0, t('Unable to print report'));

      setError(
        new ApiError(
          printError.status,
          t('Unable to print report'),
          printError.message,
          printError.fieldErrors,
        ),
      );
    } finally {
      printLock.current = false;
      setIsPrinting(false);
    }
  }
  return (
    <AdminPage
      badge={selectedBranchId === null
        ? t('All Branches')
        : report ? `${report.branchCode} · ${report.branchName}` : undefined}
      breadcrumbs={[t('Management'), t('Reports')]}
      className="reports-page"
      title={t(definition.title)}
      subtitle={translateReportDescription(definition.title, definition.description, t)}
      secondaryActions={
        (reportKey !== 'daily-closing-report' || selectedBranchId === null) && definition.isAvailable &&
          session?.user.permissions.includes('reports.export') ? (
          <ActionButton
            disabled={isPrinting || loading || !activeTabularReport}
            isLoading={isPrinting}
            onClick={() => void printPdf()}
            variant="secondary"
          >
            <Icon name="reports" size={16} />
            {t(isPrinting ? 'Preparing PDF…' : 'Print PDF')}
          </ActionButton>
        ) : undefined
      }
      primaryAction={
        (reportKey !== 'daily-closing-report' || selectedBranchId === null) && definition.isAvailable && session?.user.permissions.includes('reports.export') ? (
          <ActionButton
            disabled={isExporting || loading || !activeTabularReport}
            isLoading={isExporting}
            onClick={() => void exportCsv()}
          >
            <Icon name="arrow" size={16} />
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
              key: 'sales-reports',
              title: 'Sales Reports',
              reports: fallbackSalesReportSuite.map((item) => ({
                ...item,
                isAvailable: true,
                supportsDetails: item.key !== 'sales-performance',
                setupMessage: null,
              })),
            },
            {
              key: 'sales',
              title: 'Sales & Finance',
              reports: fallbackSalesReports.map((item) => ({
                ...item,
                isAvailable: true,
                supportsDetails: true,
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
              const nextReportKey = item.reports[0]!.key as string;
              selectedReportKeyRef.current = nextReportKey;
              clearVisibleReportData();
              setLoading(true);
              setPage(1);
              setViewMode('summary');
              setBranchFilterId(null);
              setReportFilters({});
              setReportFilterOptions(emptyReportFilterOptions());
              reportSnapshotUtc.current = new Date().toISOString();
              if (nextReportKey === 'daily-sales-summary') {
                const date = from || today();
                setFrom(date);
                setTo(date);
                setRange({ from: date, to: date });
              }
              setCategoryKey(item.key);
              setReportKey(nextReportKey);
            }}
            type="button"
          >
            <span className="reports-category-icon" aria-hidden="true">
              <Icon name={categoryIcon(item.key)} size={18} />
            </span>
            <span className="reports-category-label">{t(item.title)}</span>
            <small className="reports-category-count">{item.reports.length}</small>
          </ActionButton>
        ))}
      </PageTabs>
      <FilterBar summary={isDateSelectionPending ? t('Apply valid date filters') : loading ? t('Loading…') : `${formatCount(totalRows)} ${t('rows')}`}>
        <label className="reports-filter-control reports-filter-control--report">
          {t('Report')}{' '}
          <SelectInput
            value={reportKey}
            onChange={(event) => {
              const nextReportKey = event.target.value as string;
              selectedReportKeyRef.current = nextReportKey;
              clearVisibleReportData();
              setLoading(true);
              setPage(1);
              setViewMode('summary');
              setReportFilters({});
              setReportFilterOptions(emptyReportFilterOptions());
              reportSnapshotUtc.current = new Date().toISOString();
              if (nextReportKey === 'monthly-sales-summary') {
                const dates = calendarMonth(from || today());
                setFrom(dates.from);
                setTo(dates.to);
                setRange(dates);
                setPageSize(50);
              } else if (nextReportKey === 'daily-sales-summary') {
                const date = from || today();
                setFrom(date);
                setTo(date);
                setRange({ from: date, to: date });
              }
              setReportKey(nextReportKey);
            }}
          >
            {(category?.reports ?? fallbackReports).map((item) => (
              <option key={item.key} value={item.key}>
                {t(item.title)}
                {'isAvailable' in item && !item.isAvailable ? ` · ${t('Setup required')}` : ''}
              </option>
            ))}
          </SelectInput>
        </label>
        {usesBranchFilter && (
          <label className="reports-filter-control">
            {t('Viewing branch')}{' '}
            <SelectInput
              value={branchFilterId ?? ''}
              onChange={(event) => {
                clearVisibleReportData();
                setPage(1);
                reportSnapshotUtc.current = new Date().toISOString();
                setBranchFilterId(
                  event.target.value === '' ? null : Number(event.target.value),
                );
                setReportFilters({});
                setReportFilterOptions(emptyReportFilterOptions());
              }}
            >
              <option value="">{t('All Branches')}</option>
              {(session?.user.branches ?? []).map((branch) => (
                <option key={branch.branchId} value={branch.branchId}>
                  {branch.code} · {branch.name}
                </option>
              ))}
            </SelectInput>
          </label>
        )}
        {salesFilterControls
          .filter(({ field }) => activeSalesFilterFields.includes(field))
          .map(({ field, title, placeholder, search, options }) => (
            <label className={`reports-filter-control reports-filter-control--searchable${hasStaffEmployeeFilter && field === 'employeeId' ? ' reports-filter-control--staff-employee' : ''}`} key={field}>
              {t(hasStaffEmployeeFilter && field === 'employeeId' ? 'Employee' : title)}{' '}
              <SearchableSelect
                id={`reports-${field}-filter`}
                value={reportFilters[field] ? String(reportFilters[field]) : ''}
                options={options}
                onChange={(value) => {
                  setTabularReport(null);
                  setError(null);
                  setPrintNotice(null);
                  setPage(1);
                  reportSnapshotUtc.current = new Date().toISOString();
                  setReportFilters((current) => ({
                    ...current,
                    [field]: field === 'paymentMethodCode' ? value || null : value ? Number(value) : null,
                  }));
                }}
                placeholder={t(hasStaffEmployeeFilter && field === 'employeeId' ? 'All Employees' : placeholder)}
                searchPlaceholder={t(search)}
              />
            </label>
          ))}
        {reportKey === 'monthly-sales-summary' && (
          <label className="reports-filter-control reports-filter-control--date">
            {t('Month')}{' '}
            <InputControl
              type="month"
              value={from.slice(0, 7)}
              onChange={(event) => {
                if (!event.target.value) return;
                const dates = calendarMonth(event.target.value);
                setFrom(dates.from);
                setTo(dates.to);
                setTabularReport(null);
                setPage(1);
                setReportFilters({});
                setReportFilterOptions(emptyReportFilterOptions());
                reportSnapshotUtc.current = new Date().toISOString();
                setRange(dates);
              }}
            />
          </label>
        )}
        <label className="reports-filter-control reports-filter-control--date">
          {/*//{t('From')}{' '}*/}
          {t(isSingleDateReport ? 'Date' : 'From')}{' '}
          <ReportDateField
            label={t(isSingleDateReport ? 'Date' : 'From')}
            value={from}
            onChange={(nextFrom) => {
              setFrom(nextFrom);
              setTabularReport(null);
              setPage(1);
              setReportFilters({});
              setReportFilterOptions(emptyReportFilterOptions());
              if (nextFrom && (isSingleDateReport || (to && nextFrom <= to))) {
                reportSnapshotUtc.current = new Date().toISOString();
                setRange({ from: nextFrom, to: isSingleDateReport ? nextFrom : to });
              }
            }}
          />
        </label>
        {!isSingleDateReport && (
          <label className="reports-filter-control reports-filter-control--date">
            {t('To')}{' '}
            <ReportDateField label={t('To')} value={to} onChange={(nextTo) => {
              setTo(nextTo);
              setTabularReport(null);
              setPage(1);
              setReportFilters({});
              setReportFilterOptions(emptyReportFilterOptions());
              if (from && nextTo && from <= nextTo) {
                reportSnapshotUtc.current = new Date().toISOString();
                setRange({ from, to: nextTo });
              }
            }} />
          </label>
        )}
        {supportsDetails && (
          <label className="reports-filter-control">
            {t('View')}{' '}
            <SelectInput
              value={viewMode}
              onChange={(event) => {
                setTabularReport(null);
                setPage(1);
                setViewMode(event.target.value as ReportViewMode);
              }}
            >
              <option value="summary">{t('Summary')}</option>
              <option value="details">{t('Details')}</option>
            </SelectInput>
          </label>
        )}
        {reportKey !== 'daily-closing-report' && <label className="reports-filter-control reports-filter-control--rows">
          {t('Rows')}{' '}
          <SelectInput
            value={pageSize}
            onChange={(event) => setPageSize(Number(event.target.value))}
          >
            <option>25</option>
            <option>50</option>
            <option>100</option>
          </SelectInput>
        </label>}
        {/*<ActionButton*/}
        {/*  disabled={!from || !to || from > to || loading}*/}
        {/*  onClick={() => setRange({ from, to })}*/}
        {/*>*/}
        {/*  {t('Apply filters')}*/}
        {/*</ActionButton>*/}

        <ActionButton
          className="reports-apply-button"
          disabled={!from || (!isSingleDateReport && (!to || from > to)) || loading}
          onClick={() => {
            setPrintNotice(null);
            setTabularReport(null);
            setPage(1);
            reportSnapshotUtc.current = new Date().toISOString();
            setRange({
              from,
              to: isSingleDateReport ? from : to,
            });
          }}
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
      {printNotice && (
        <InlineAlert title={t('Nothing to print')} message={printNotice} tone="info" />
      )}
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {!definition.isAvailable && (
        <InlineAlert
          title={t('Setup required')}
          message={t(definition.setupMessage ?? 'This report is not available yet.')}
          tone="info"
        />
      )}
      {definition.isAvailable && reportKey === 'daily-closing-report' && token && selectedBranchId && (
        <DayClosingReportView
          key={`${selectedBranchId}:${range.from}`}
          token={token}
          date={range.from}
          branchId={selectedBranchId}
          canPrint={session?.user.permissions.includes('reports.export') ?? false}
        />
      )}
      {definition.isAvailable && (reportKey !== 'daily-closing-report' || selectedBranchId === null) && (
        <>
          {viewMode === 'summary' && hasActiveReportData && !hasSelectedSalesFilters &&
            !((categoryKey === 'sales-reports' || categoryKey === 'sales') &&
              selectedBranchId === null && reportKey !== 'branch-performance') && (
            <section className="shopify-summary-grid">
              {(categoryKey !== 'sales' && categoryKey !== 'sales-reports'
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
                              //['Authorized branches', String(branchReport?.rows.length ?? 0)],
                              ['Branches with sales', String(scopedBranchRows.length)],
                              [
                                'Invoices',
                                String(
                                  scopedBranchRows.reduce(
                                    (sum, item) => sum + item.invoiceCount,
                                    0,
                                  ),
                                ),
                              ],
                            ]
                            : reportKey === 'staff-wise-sales'
                              ? [
                                [
                                  'Net sales',
                                  money(
                                    activeTabularReport?.rows.reduce(
                                      (sum, item) => sum + item.value,
                                      0,
                                    ) ?? 0,
                                  ),
                                ],
                                [
                                  'Transactions',
                                  String(
                                    activeTabularReport?.rows.reduce(
                                      (sum, item) => sum + item.count,
                                      0,
                                    ) ?? 0,
                                  ),
                                ],
                                ['Staff', String(activeTabularReport?.totalCount ?? 0)],
                              ]
                              : report
                                ? metrics(report, reportKey, money)
                                : []
              ).map(([label, value], index) => (
                <article
                  className={`shopify-summary-card reports-kpi reports-kpi--${index % 4}`}
                  key={label}
                >
                  <span className="reports-kpi__icon" aria-hidden="true">
                    <Icon name={metricIcon(label ?? '')} size={21} />
                  </span>
                  <div className="reports-kpi__copy">
                    <small>{t(label ?? '')}</small>
                    <h2>{value && /^\d+$/.test(value) ? formatCount(Number(value)) : value}</h2>
                  </div>
                </article>
              ))}
            </section>
          )}
          <section
            key={`${reportKey}:${viewMode}:${range.from}:${range.to}`}
            className="shopify-section reports-results-card"
          >
            <header className="shopify-section__header reports-results-header">
              <div>
                <h2>{t(definition.title)}</h2>
                <p>
                  {t(
                    viewMode === 'summary'
                      ? 'Summary for the active filters'
                      : 'Detailed transactions for the active filters',
                  )}
                </p>
                {reportKey === 'branch-wise-profitability' && (
                  <p>
                    {locale === 'ar'
                      ? 'الربح المحسوب = صافي المبيعات − تكلفة المنتجات − العمولات − المصاريف الأخرى. المصاريف الأخرى حالياً صفر حتى يتم ربط سجلاتها، وأي تكلفة منتج مفقودة تظهر كغير متاح.'
                      : 'Calculated Profit = Net Sales - Product Cost - Commission - Other Expenses. Other Expenses are currently 0 until expense records are connected; missing product cost shows N/A.'}
                  </p>
                )}
                {['sales-target-vs-achievement', 'sales-target-vs-achievement-staff-wise'].includes(reportKey) && (
                  <p>
                    {locale === 'ar'
                      ? reportKey === 'sales-target-vs-achievement'
                        ? 'الإنجاز هو صافي مبيعات الفرع المسجلة. لا يوجد هدف مخزن للفرع في قاعدة البيانات، لذلك يظهر الهدف صفراً دون أي تعديل على قاعدة البيانات.'
                        : 'هدف الموظف الشهري بالدينار الكويتي يُحسب مرة واحدة لكل موظف، والإنجاز هو مبيعات الخدمات المسندة إليه كموظف أساسي. الفترات الجزئية تُحسب بحسب أيام الشهر.'
                      : reportKey === 'sales-target-vs-achievement'
                        ? 'Actual posted branch net sales are shown. No saved branch target exists in the pre-migration database schema, so Target is zero; staff targets stay independent.'
                        : 'Saved monthly staff KWD target versus posted primary-assigned service sales. Each employee target is counted once across branches; partial dates are prorated.'}
                  </p>
                )}
              </div>
              <span>
                {formatCount(totalRows)} {t('rows')}
              </span>
            </header>
            {(categoryKey === 'dashboard-management' || hasStaffSalesLayout) &&
              (activeTabularReport?.rows ?? []).some((row) => row.dashboard) && hasActiveReportData ? (
              <div className="reports-sales-table-wrap">
                <table className="reports-sales-table">
                  <thead>
                    <tr>
                      <th>{hasStaffSalesLayout ? (
                        <><div>S.No.</div><div>م</div></>
                      ) : t('S.No.')}</th>
                      {(activeTabularReport?.rows[0]?.dashboard?.headingsEnglish ?? []).map((heading, index) => {
                        const arabic = activeTabularReport?.rows[0]?.dashboard?.headingsArabic[index] ?? '';
                        return (
                          <th key={index}>
                            <div>{hasStaffSalesLayout ? heading
                              : locale === 'ar' ? arabic : heading}</div>
                            <div>{hasStaffSalesLayout ? arabic
                              : locale === 'ar' ? heading : arabic}</div>
                          </th>
                        );
                      })}
                    </tr>
                  </thead>
                  <tbody>
                    {(activeTabularReport?.rows ?? []).map((row, index) => (
                      <tr key={row.key + ':' + index}>
                        <td>{formatCount((page - 1) * pageSize + index + 1)}</td>
                        {(row.dashboard?.cells ?? []).map((cell, cellIndex) => {
                          const heading = row.dashboard?.headingsEnglish[cellIndex];
                          const isTargetStatus = ['sales-target-vs-achievement',
                            'sales-target-vs-achievement-staff-wise'].includes(reportKey) &&
                            (heading === 'Status' || heading === 'Target Status');
                          const nameParts = hasStaffSalesLayout &&
                            (heading === 'Employee Name' || heading === 'Service Name')
                            ? cell.split(/\r?\n/).filter(Boolean) : [];
                          const displayCell = nameParts.length === 2
                            ? (locale === 'ar' ? nameParts[1] : nameParts[0]) : cell;
                          return <td key={cellIndex}>{locale === 'ar' && isTargetStatus
                            ? (arabicTargetStatuses[cell] ?? cell) : displayCell}</td>;
                        })}
                      </tr>
                    ))}
                  </tbody>
                  {dashboardFirstNumericIndex >= 0 && (
                    <tfoot><tr>
                      <td colSpan={dashboardFirstNumericIndex + 1} className="number">
                        <strong>{t('Page Total')}</strong>
                      </td>
                      {(activeTabularReport?.rows[0]?.dashboard?.totals ?? [])
                        .slice(dashboardFirstNumericIndex)
                        .map((total, offset) => {
                          const cellIndex = dashboardFirstNumericIndex + offset;
                          const values = (activeTabularReport?.rows ?? [])
                            .map((row) => row.dashboard?.totals?.[cellIndex] ?? null)
                            .filter((value): value is number => value !== null);
                          const heading = activeTabularReport?.rows[0]?.dashboard?.headingsEnglish[cellIndex] ?? '';
                          const profitHeadings = activeTabularReport?.rows[0]?.dashboard?.headingsEnglish ?? [];
                          const costIndex = profitHeadings.indexOf('Product Cost');
                          const hasMissingProductCost = costIndex >= 0 && (activeTabularReport?.rows ?? [])
                            .some((row) => row.dashboard?.cells[costIndex] === 'N/A');
                          const unavailableProfitTotal = reportKey === 'branch-wise-profitability' &&
                            hasMissingProductCost && ['Product Cost', 'Net Profit', 'Profit %'].includes(heading);
                          let profitMarginTotal: string | null = null;
                          if (reportKey === 'branch-wise-profitability' && heading === 'Profit %' && !unavailableProfitTotal) {
                            const salesIndex = profitHeadings.indexOf('Net Sales');
                            const profitIndex = profitHeadings.indexOf('Net Profit');
                            const reportRows = activeTabularReport?.rows ?? [];
                            const totalSales = reportRows.reduce((sum, row) =>
                              sum + (row.dashboard?.totals[salesIndex] ?? 0), 0);
                            const totalProfit = reportRows.reduce((sum, row) =>
                              sum + (row.dashboard?.totals[profitIndex] ?? 0), 0);
                            profitMarginTotal = totalSales === 0 || salesIndex < 0 || profitIndex < 0
                              ? 'N/A'
                              : new Intl.NumberFormat(numberLocale, { maximumFractionDigits: 2 })
                                .format(100 * totalProfit / totalSales) + '%';
                          }
                          const targetReport = ['sales-target-vs-achievement', 'sales-target-vs-achievement-staff-wise'].includes(reportKey);
                          const incompleteStaffScope = reportKey === 'sales-target-vs-achievement-staff-wise' &&
                            (activeTabularReport?.rows ?? []).some((row) =>
                              (row.dashboard?.cells ?? []).includes('Scope mismatch'));
                          const targetIndex = profitHeadings.indexOf('Target');
                          const achievedIndex = profitHeadings.indexOf('Achieved');
                          let targetPercentTotal: string | null = null;
                          if (targetReport && heading === 'Achievement %') {
                            const reportRows = activeTabularReport?.rows ?? [];
                            const targetSum = reportRows.reduce((sum, row) =>
                              sum + (row.dashboard?.totals[targetIndex] ?? 0), 0);
                            const actualSum = reportRows.reduce((sum, row) =>
                              sum + (row.dashboard?.totals[achievedIndex] ?? 0), 0);
                            targetPercentTotal = incompleteStaffScope ? '—' : targetSum <= 0 || achievedIndex < 0
                              ? '0%'
                              : new Intl.NumberFormat(numberLocale, { maximumFractionDigits: 2 })
                                .format(100 * actualSum / targetSum) + '%';
                          }
                          const wholeCount = ['Invoice Count', 'Unique Customers', 'Registered Customers', 'Walk-in Invoices', 'Transactions', 'Txn Count', 'Records', 'Service Lines', 'Staff Count'].includes(heading) ||
                            (targetReport && heading === 'Invoices');
                          const quantity = heading.toLowerCase().includes('quantity');
                          const decimals = wholeCount ? 0 : quantity ? 0 :
                            (activeTabularReport?.currencyDecimalDigits ?? 3);
                          const sumValue = values.reduce((a, b) => a + b, 0);
                          const numericTotal = new Intl.NumberFormat(numberLocale, {
                            minimumFractionDigits: quantity ? 0 : decimals,
                            maximumFractionDigits: quantity ? 3 : decimals,
                          }).format(sumValue);
                          let staffWeightedTotal: string | null = null;
                          if (reportKey === 'staff-average-bill-value' && heading === 'Avg. Net Sale / Invoice') {
                            const allRows = activeTabularReport?.rows ?? [];
                            const invoices = allRows.reduce((sum, row) => sum + (row.dashboard?.totals[2] ?? 0), 0);
                            const sales = allRows.reduce((sum, row) => sum + (row.dashboard?.totals[3] ?? 0), 0);
                            const shownAverage = invoices > 0
                              ? Math.trunc(Math.round(sales * 1000) / invoices) / 1000 : 0;
                            staffWeightedTotal = new Intl.NumberFormat(numberLocale, {
                              minimumFractionDigits: 3, maximumFractionDigits: 3,
                            }).format(shownAverage);
                          }
                          if (reportKey === 'staff-target-vs-achievement' && heading === 'Avg. Unit Price') {
                            const allRows = activeTabularReport?.rows ?? [];
                            const gross = allRows.reduce((sum, row) => sum + (row.dashboard?.weightedNumerator ?? 0), 0);
                            const quantityTotal = allRows.reduce((sum, row) => sum + (row.dashboard?.weightedDenominator ?? 0), 0);
                            staffWeightedTotal = new Intl.NumberFormat(numberLocale, {
                              minimumFractionDigits: decimals, maximumFractionDigits: decimals,
                            }).format(quantityTotal > 0 ? gross / quantityTotal : 0);
                          }
                          const signedTotal = targetReport && heading === 'Difference' && sumValue > 0
                            ? '+' + numericTotal : numericTotal;
                          return (
                            <td key={cellIndex} className="number">
                              <strong>{unavailableProfitTotal ? 'N/A' : incompleteStaffScope && ['Target', 'Difference'].includes(heading)
                                ? '—' : targetPercentTotal !== null ? targetPercentTotal : profitMarginTotal !== null ? profitMarginTotal : staffWeightedTotal !== null ? staffWeightedTotal : total === null || values.length === 0 ? '—'
                                : signedTotal}</strong>
                            </td>
                          );
                        })}
                    </tr></tfoot>
                  )}
                </table>
              </div>
            ) : categoryKey === 'dashboard-management' &&
              ['branch-wise-profitability', 'sales-target-vs-achievement', 'sales-target-vs-achievement-staff-wise', 'expense-summary', 'management-kpi-report'].includes(reportKey) &&
              hasActiveReportData ? (
              <div className="reports-sales-table-wrap">
                <table className="reports-sales-table">
                  <thead>
                    <tr>
                      <th>{t('S.No.')}</th>
                      <th>{t(reportKey === 'sales-target-vs-achievement' ? 'Staff / Branch' : 'Branch / Date')}</th>
                      <th>{t('Details')}</th>
                      <th className="number">{t(reportKey === 'expense-summary' ? 'Records' : reportKey === 'sales-target-vs-achievement' ? 'Service Lines' : 'Invoices')}</th>
                      <th className="number">{t(reportKey === 'expense-summary' ? 'Direct Cost' : reportKey === 'sales-target-vs-achievement' ? 'Service Sales' : 'Net Sales')}</th>
                      <th className="number">{t(reportKey === 'branch-wise-profitability' ? 'Provisional Contribution' : reportKey === 'sales-target-vs-achievement' ? 'Staff Target' : reportKey === 'expense-summary' ? 'Other' : 'Refunds')}</th>
                      <th>{t('Currency')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(activeTabularReport?.rows ?? []).map((item, index) => (
                      <tr key={item.key + ':' + index}>
                        <td>{formatCount((page - 1) * pageSize + index + 1)}</td>
                        <td>{item.label}</td>
                        <td className="details">{item.detail}</td>
                        <td className="number">{formatCount(item.count)}</td>
                        <td className="number">{money(item.value)}</td>
                        <td className="number">{reportKey === 'expense-summary' ? '—' : money(item.secondaryValue)}</td>
                        <td>{activeTabularReport?.currencyCode ?? 'KWD'}</td>
                      </tr>
                    ))}
                  </tbody>
                  {viewMode === 'summary' && (
                    <tfoot>
                      <tr>
                        <td colSpan={3}>{t('Page Total')}</td>
                        <td className="number">{formatCount((activeTabularReport?.rows ?? []).reduce((sum, item) => sum + item.count, 0))}</td>
                        <td className="number">{money((activeTabularReport?.rows ?? []).reduce((sum, item) => sum + item.value, 0))}</td>
                        <td className="number">{reportKey === 'expense-summary' ? '—' : money((activeTabularReport?.rows ?? []).reduce((sum, item) => sum + item.secondaryValue, 0))}</td>
                        <td>{activeTabularReport?.currencyCode ?? 'KWD'}</td>
                      </tr>
                    </tfoot>
                  )}
                </table>
              </div>
            ) : customerInsightHeadings[reportKey] && hasActiveReportData ? (
              <div className="reports-sales-table-wrap">
                <table className="reports-sales-table">
                  <thead>
                    <tr>
                      <th>{t('S.No.')}</th>
                      {customerInsightHeadings[reportKey].map((heading, index) => (
                        <th key={heading} className={index >= 2 ? 'number' : undefined}>
                          {t(heading)}
                        </th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {(activeTabularReport?.rows ?? []).map((item, index) => {
                      const isBranchCustomerReport = reportKey === 'branch-new-vs-existing-customers' || reportKey === 'branch-wise-activity';
                      return (
                        <tr key={item.key}>
                          <td>{formatCount((page - 1) * pageSize + index + 1)}</td>
                          <td>{formatReportDisplayText(item.label)}</td>
                          <td className="details">{formatReportDisplayText(item.detail)}</td>
                          <td className="number">{formatCount(item.count)}</td>
                          <td className="number">
                            {isBranchCustomerReport ? formatCount(item.value) : money(item.value)}
                          </td>
                          <td className="number">
                            {isBranchCustomerReport ? formatCount(item.secondaryValue) : money(item.secondaryValue)}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            ) : categoryKey === 'sales-reports' && viewMode === 'details' &&
              salesDetailColumns[reportKey] && hasActiveReportData ? (
              <div className="reports-sales-table-wrap">
                <table className="reports-sales-table reports-sales-table--detailed">
                  <thead>
                    <tr>
                      <th>{t('S.No.')}</th>
                      {activeSalesDetailColumns.map(([heading, field]) => (
                        <th key={field} style={field === 'date' ? { minWidth: 110, whiteSpace: 'nowrap' } : undefined}>
                          {t(heading)}
                        </th>
                      ))}
                      <th>{t('Currency')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(activeTabularReport?.rows ?? []).map((item, index) => (
                      <tr key={item.key}>
                        <td>{formatCount((page - 1) * pageSize + index + 1)}</td>
                        {activeSalesDetailColumns.map(([, field]) => (
                          <td
                            key={field}
                            className={field === 'value' || field === 'secondaryValue' || field === 'quantity'
                              ? 'number' : undefined}
                            style={field === 'date' ? { minWidth: 110, whiteSpace: 'nowrap', overflowWrap: 'normal' } : undefined}
                          >
                            {field === 'value'
                              ? money(item.value)
                              : field === 'secondaryValue'
                                ? reportKey === 'discount-report'
                                  ? formatCount(item.secondaryValue)
                                  : money(item.secondaryValue)
                                : item.sales?.[field as keyof NonNullable<typeof item.sales>] ?? ''}
                          </td>
                        ))}
                        <td>{activeTabularReport?.currencyCode ?? 'KWD'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            ) : categoryKey === 'sales-reports' && salesHeadings && hasActiveReportData ? (
              <div className="reports-sales-table-wrap">
                <table className="reports-sales-table">
                  <thead>
                    <tr>
                      <th>{t('S.No.')}</th>
                      <th>{t(salesHeadings[0])}</th>
                      {!compactSalesColumns && <th>{t(salesHeadings[1])}</th>}
                      <th className="number">{t(salesHeadings[2])}</th>
                      <th className="number">{t(salesHeadings[3])}</th>
                      <th className="number">{t(salesHeadings[4])}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(activeTabularReport?.rows ?? []).map((item, index) => (
                      <tr key={item.key}>
                        <td>{formatCount((page - 1) * pageSize + index + 1)}</td>
                        <td>{salesDisplayText(item.label)}</td>
                        {!compactSalesColumns && (
                          <td className="details">{salesDisplayText(item.detail)}</td>
                        )}
                        <td className="number">{formatCount(item.count)}</td>
                        <td className="number">{formatTabularValue(item)}</td>
                        <td className="number">{salesSecondary(item.secondaryValue)}</td>
                      </tr>
                    ))}
                  </tbody>
                  {viewMode === 'summary' && (
                    <tfoot>
                      <tr>
                        <td colSpan={compactSalesColumns ? 2 : 3}>{t('Page Total')}</td>
                        <td className="number">
                          {formatCount(
                            (activeTabularReport?.rows ?? []).reduce((sum, item) => sum + item.count, 0),
                          )}
                        </td>
                        <td className="number">
                          {money(
                            (activeTabularReport?.rows ?? []).reduce((sum, item) => sum + item.value, 0),
                          )}
                        </td>
                        <td className="number">
                          {salesSecondary(
                            (activeTabularReport?.rows ?? []).reduce(
                              (sum, item) => sum + item.secondaryValue,
                              0,
                            ),
                          )}
                        </td>
                      </tr>
                    </tfoot>
                  )}
                </table>
              </div>
            ) : (
              <>
                {hasActiveReportData && (
                  <div className="reports-table-head" aria-hidden="true">
                    <span>#</span>
                    <span>{t('Report')}</span>
                    <span>{t('Details')}</span>
                    <span>{t('Value')}</span>
                  </div>
                )}
                {(activeTabularReport?.rows ?? []).map((item, index) => (
                  <ReportRow
                    key={item.key}
                    serial={formatCount((page - 1) * pageSize + index + 1)}
                    label={formatReportDisplayText(item.label)}
                    detail={
                      viewMode === 'details'
                        ? t(formatReportDisplayText(item.detail))
                        : `${t(formatReportDisplayText(item.detail))} · ${formatCount(item.count)}`
                    }
                    value={formatTabularValue(item)}
                  />
                ))}
              </>
            )}
            {totalRows === 0 && !loading && !isDateSelectionPending && (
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
              {t('Page')} {formatCount(page)} {t('of')} {formatCount(totalPages)}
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


function translateReportDescription(
  title: string,
  description: string,
  t: (source: string, values?: Record<string, string | number>) => string,
): string {
  const localizedTitle = t(title);
  const readyDescription = `${title} with screen, export and PDF support.`;
  if (description === readyDescription)
    return t('{report} with screen, export and PDF support.', { report: localizedTitle });

  const plannedDescription = `${title} is part of the planned reporting scope.`;
  if (description === plannedDescription)
    return t('{report} is part of the planned reporting scope.', { report: localizedTitle });

  return t(description);
}

function formatReportDisplayText(value: string): string {
  return value.replace(/\b(\d{4})-(\d{2})-(\d{2})\b/g, '$3-$2-$1');
}

function metrics(
  report: OperationalReport,
  key: string,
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

function ReportRow({
  serial,
  label,
  detail,
  value,
}: {
  serial: string;
  label: string;
  detail: string;
  value: string;
}) {
  return (
    <div className="shopify-operation-row">
      <div className="report-row-content">
        <span className="report-row-serial">{serial}</span>

        <div>
          <strong>{label}</strong>
          <small>{detail}</small>
        </div>

        <span className="report-row-value">{value}</span>
      </div>
    </div>
  );
}
