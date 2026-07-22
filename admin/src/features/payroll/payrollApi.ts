import { apiRequest } from "../../core/apiClient";
import type { PayrollEntry, PayrollPeriod } from "./payrollTypes";
export const getPeriods = (t: string) =>
  apiRequest<PayrollPeriod[]>("/api/payroll/periods", { token: t });
export const getPeriod = (t: string, id: string) =>
  apiRequest<PayrollPeriod>(`/api/payroll/periods/${id}`, { token: t });
export const createPeriod = (
  t: string,
  startDate: string,
  endDate: string,
  notes: string | null,
) =>
  apiRequest<PayrollPeriod>("/api/payroll/periods", {
    token: t,
    method: "POST",
    body: JSON.stringify({ startDate, endDate, notes }),
  });
export const recalculate = (t: string, id: string) =>
  apiRequest<PayrollPeriod>(`/api/payroll/periods/${id}/recalculate`, {
    token: t,
    method: "POST",
  });
export const updateEntry = (
  t: string,
  p: string,
  e: string,
  v: {
    baseSalaryAmount: number;
    attendanceDeductionAmount: number;
    adjustmentAmount: number;
    notes: string | null;
    versionNumber: number;
  },
) =>
  apiRequest<PayrollEntry>(`/api/payroll/periods/${p}/entries/${e}`, {
    token: t,
    method: "PUT",
    body: JSON.stringify(v),
  });
export const approve = (t: string, p: PayrollPeriod) =>
  apiRequest<PayrollPeriod>(`/api/payroll/periods/${p.id}/approve`, {
    token: t,
    method: "POST",
    body: JSON.stringify({ versionNumber: p.versionNumber }),
  });
export const pay = (t: string, p: PayrollPeriod, paymentReference: string) =>
  apiRequest<PayrollPeriod>(`/api/payroll/periods/${p.id}/pay`, {
    token: t,
    method: "POST",
    body: JSON.stringify({ paymentReference, versionNumber: p.versionNumber }),
  });
export const cancel = (t: string, p: PayrollPeriod) =>
  apiRequest<PayrollPeriod>(`/api/payroll/periods/${p.id}/cancel`, {
    token: t,
    method: "POST",
    body: JSON.stringify({ versionNumber: p.versionNumber }),
  });
