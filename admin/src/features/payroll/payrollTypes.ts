export interface PayrollEntry {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  baseSalaryAmount: number;
  attendanceDeductionAmount: number;
  commissionAmount: number;
  adjustmentAmount: number;
  grossAmount: number;
  netAmount: number;
  scheduledMinutes: number;
  workedMinutes: number;
  absentDays: number;
  status: string;
  notes?: string | null;
  versionNumber: number;
}
export interface PayrollPeriod {
  id: number;
  periodNumber: string;
  startDate: string;
  endDate: string;
  status: string;
  currencyCode: string;
  currencyDecimalDigits: number;
  grossAmount: number;
  deductionAmount: number;
  commissionAmount: number;
  netAmount: number;
  approvedAtUtc?: string | null;
  paidAtUtc?: string | null;
  paymentReference?: string | null;
  notes?: string | null;
  versionNumber: number;
  entries: PayrollEntry[];
}
