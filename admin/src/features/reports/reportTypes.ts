export interface ReportValue {
  code: string;
  value: number;
  count: number;
}
export interface DayClosingMoneyRow { label: string; amount: number }
export interface DayClosingSalesRow extends DayClosingMoneyRow { quantity: number }
export interface DayClosingEmployeeServiceRow {
  employee: string;
  serviceName: string;
  numberOfServices: number;
  quantity: number;
  grossAmount: number;
  discount: number;
  netAmount: number;
}
export interface DayClosingCategoryRow { category: string; quantity: number; amount: number }
export interface DayClosingSessionOption {
  id: number;
  cashier: string;
  openedAtUtc: string;
  closedAtUtc: string | null;
}
export interface DayClosingReport {
  date: string;
  branchId: number;
  branchName: string;
  registerSessionId: number | null;
  cashier: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  cashReconciliationComplete: boolean;
  sessions: DayClosingSessionOption[];
  salesSummary: DayClosingSalesRow[];
  paymentModes: DayClosingMoneyRow[];
  cashReconciliation: DayClosingMoneyRow[];
  employeeServiceSummary: DayClosingEmployeeServiceRow[];
  serviceCategorySummary: DayClosingCategoryRow[];
  invoiceSummary: {
    totalInvoices: number;
    paidInvoices: number;
    cancelledInvoices: number;
    refundInvoices: number;
  };
  finalClosing: DayClosingMoneyRow[];
}
export interface ReportFilterOption {
  value: string;
  label: string;
}

export interface ReportFilterOptions {
  invoices: ReportFilterOption[];
  services: ReportFilterOption[];
  employees: ReportFilterOption[];
  customers: ReportFilterOption[];
  products: ReportFilterOption[];
  paymentMethods: ReportFilterOption[];
}

export interface ReportFilterSelection {
  invoiceId?: number | null;
  serviceId?: number | null;
  employeeId?: number | null;
  customerId?: number | null;
  productId?: number | null;
  paymentMethodCode?: string | null;
}

export interface ReportDefinition {
  key: string;
  title: string;
  description: string;
  isAvailable: boolean;
  supportsDetails: boolean;
  setupMessage: string | null;
}
export interface ReportCategory {
  key: string;
  title: string;
  reports: ReportDefinition[];
}
export interface BranchPerformanceRow {
  branchId: number;
  branchCode: string;
  branchName: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  invoiceCount: number;
  grossSales: number;
  discounts: number;
  tax: number;
  refunds: number;
  netSales: number;
}
export interface BranchPerformanceReport {
  from: string;
  to: string;
  rows: BranchPerformanceRow[];
}
export interface TaxSummaryRow {
  componentCode: string;
  componentNameEnglish: string;
  componentNameArabic: string;
  ratePercentage: number;
  taxableAmount: number;
  taxAmount: number;
  lineCount: number;
}
export interface TaxSummaryReport {
  branchId: number;
  from: string;
  to: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  taxableAmount: number;
  taxAmount: number;
  rows: TaxSummaryRow[];
}
export interface DiscountPerformanceRow {
  adjustmentType: string;
  invoiceCount: number;
  adjustmentCount: number;
  discountAmount: number;
}
export interface DiscountPerformanceReport {
  branchId: number;
  from: string;
  to: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  grossSales: number;
  discountAmount: number;
  netBeforeTax: number;
  rows: DiscountPerformanceRow[];
}
export interface PaymentReconciliationRow {
  methodCode: string;
  methodName: string;
  collectionCount: number;
  collectedAmount: number;
  refundCount: number;
  refundedAmount: number;
  netCollected: number;
}
export interface PaymentReconciliationReport {
  branchId: number;
  from: string;
  to: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  collectedAmount: number;
  refundedAmount: number;
  netCollected: number;
  rows: PaymentReconciliationRow[];
}
export interface RefundReconciliationRow {
  date: string;
  refundCount: number;
  refundedAmount: number;
  invoiceCount: number;
}
export interface RefundReconciliationReport {
  branchId: number;
  from: string;
  to: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  refundedAmount: number;
  refundCount: number;
  rows: RefundReconciliationRow[];
}
export interface SalesPerformanceRow {
  type: string;
  code: string;
  name: string;
  quantity: number;
  grossSales: number;
  discounts: number;
  netSales: number;
}
export interface SalesPerformanceReport {
  branchId: number;
  from: string;
  to: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  netSales: number;
  rows: SalesPerformanceRow[];
}
export interface TabularReportRow {
  key: string;
  label: string;
  detail: string;
  count: number;
  value: number;
  secondaryValue: number;
  dashboard?: {
    headingsEnglish: string[];
    headingsArabic: string[];
    cells: string[];
    totals: Array<number | null>;
    weightedNumerator?: number | null;
    weightedDenominator?: number | null;
  } | null;
  sales?: {
    date: string;
    invoice: string;
    customer: string;
    mobile: string;
    item: string;
    staff: string;
    quantity: string;
    branch: string;
    reference: string;
    reason: string;
    category: string;
  } | null;
}
export interface TabularReport {
  reportKey: string;
  viewMode: 'summary' | 'details';
  branchId: number;
  from: string;
  to: string;
  asOfUtc: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  page: number;
  pageSize: number;
  totalCount: number;
  rows: TabularReportRow[];
}
export interface OperationalReport {
  branchId: number;
  branchCode: string;
  branchName: string;
  from: string;
  to: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  grossSales: number;
  discounts: number;
  tax: number;
  refunds: number;
  netSales: number;
  invoiceCount: number;
  appointmentCount: number;
  appointmentStatuses: ReportValue[];
  paymentMethods: ReportValue[];
  dailySales: Array<{
    date: string;
    invoiceCount: number;
    grossSales: number;
    discounts: number;
    tax: number;
    refunds: number;
    netSales: number;
  }>;
  topServices: ReportValue[];
  topProducts: ReportValue[];
  topEmployees: ReportValue[];
  lowStockProductCount: number;
}
