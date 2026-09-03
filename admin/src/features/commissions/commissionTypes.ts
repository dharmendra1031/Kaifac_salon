export interface Option {
  id: number;
  code: string;
  name: string;
}
export interface BranchOption extends Option {
  canManage: boolean;
}
export interface EmployeeOption extends Option {
  branchIds: number[];
}
export interface CommissionOptions {
  branches: BranchOption[];
  employees: EmployeeOption[];
  services: Option[];
  products: Option[];
}
export interface CommissionRule {
  id: number;
  branchId?: number | null;
  employeeId?: number | null;
  serviceId?: number | null;
  productId?: number | null;
  code: string;
  name: string;
  appliesTo: string;
  calculationMethod: string;
  basis: string;
  value: number;
  effectiveFrom: string;
  effectiveTo?: string | null;
  priority: number;
  isActive: boolean;
  versionNumber: number;
}
export type CommissionEarningStatus = 'EARNED' | 'REVERSED';
export interface CommissionEarning {
  id: number;
  branchId: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  invoiceId: number;
  invoiceLineId: number;
  commissionRuleId?: number | null;
  reversesCommissionId?: number | null;
  businessDate: string;
  status: CommissionEarningStatus;
  calculationMethod: string;
  basis: string;
  basisAmount: number;
  ruleValue: number;
  contributionPercentage: number;
  commissionAmount: number;
  currencyCode: string;
  currencyDecimalDigits: number;
  earnedAtUtc: string;
  reason?: string | null;
}
export interface SaveRulePayload {
  branchId: number | null;
  employeeId: number | null;
  serviceId: number | null;
  productId: number | null;
  code: string;
  name: string;
  appliesTo: string;
  calculationMethod: string;
  basis: string;
  value: number;
  effectiveFrom: string;
  effectiveTo: string | null;
  priority: number;
  versionNumber?: number | null;
}
