export interface ReportValue { code: string; value: number; count: number }
export interface OperationalReport {
  branchId: string; branchCode: string; branchName: string; from: string; to: string;
  currencyCode: string; currencyDecimalDigits: number; grossSales: number; discounts: number;
  tax: number; refunds: number; netSales: number; invoiceCount: number; appointmentCount: number;
  appointmentStatuses: ReportValue[]; paymentMethods: ReportValue[];
  dailySales: Array<{ date: string; invoiceCount: number; grossSales: number; discounts: number; tax: number; refunds: number; netSales: number }>;
  topServices: ReportValue[]; topProducts: ReportValue[]; topEmployees: ReportValue[]; lowStockProductCount: number;
}
