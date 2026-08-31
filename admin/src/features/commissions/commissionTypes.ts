export interface Option {
  id: string;
  code: string;
  name: string;
}
export interface BranchOption extends Option {
  canManage: boolean;
}
export interface EmployeeOption extends Option {
  branchIds: string[];
}
export interface CommissionOptions {
  branches: BranchOption[];
  employees: EmployeeOption[];
  services: Option[];
  products: Option[];
}
export interface CommissionRule {
  id: string;
  branchId?: string | null;
  employeeId?: string | null;
  serviceId?: string | null;
  productId?: string | null;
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
  id: string;
  branchId: string;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  invoiceId: string;
  invoiceLineId: string;
  commissionRuleId?: string | null;
  reversesCommissionId?: string | null;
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
  branchId: string | null;
  employeeId: string | null;
  serviceId: string | null;
  productId: string | null;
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
