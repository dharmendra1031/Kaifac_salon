import { apiRequest } from "../../core/apiClient";
import type {
  CommissionEarning,
  CommissionOptions,
  CommissionRule,
  SaveRulePayload,
} from "./commissionTypes";
export const getCommissionOptions = (token: string) =>
  apiRequest<CommissionOptions>("/api/commissions/options", { token });
export const getRules = (token: string, includeInactive = true) =>
  apiRequest<CommissionRule[]>(
    `/api/commissions/rules?includeInactive=${includeInactive}`,
    { token },
  );
export const saveRule = (
  token: string,
  id: string | null,
  payload: SaveRulePayload,
) =>
  apiRequest<CommissionRule>(
    id ? `/api/commissions/rules/${id}` : "/api/commissions/rules",
    { token, method: id ? "PUT" : "POST", body: JSON.stringify(payload) },
  );
export const changeRuleStatus = (token: string, row: CommissionRule) =>
  apiRequest<CommissionRule>(`/api/commissions/rules/${row.id}/status`, {
    token,
    method: "PATCH",
    body: JSON.stringify({
      isActive: !row.isActive,
      versionNumber: row.versionNumber,
    }),
  });
export const getEarnings = (
  token: string,
  f: { branchId: string; employeeId: string; from: string; to: string },
) => {
  const q = new URLSearchParams({ from: f.from, to: f.to });
  if (f.branchId) q.set("branchId", f.branchId);
  if (f.employeeId) q.set("employeeId", f.employeeId);
  return apiRequest<CommissionEarning[]>(`/api/commissions/earnings?${q}`, {
    token,
  });
};
export const generateEarnings = (
  token: string,
  branchId: string,
  from: string,
  to: string,
) =>
  apiRequest<{
    eligibleAssignments: number;
    createdEarnings: number;
    createdAmount: number;
    currencyCode: string;
    currencyDecimalDigits: number;
  }>("/api/commissions/generate", {
    token,
    method: "POST",
    body: JSON.stringify({ branchId, from, to }),
  });
export const reverseEarning = (token: string, id: string, reason: string) =>
  apiRequest<CommissionEarning>(`/api/commissions/earnings/${id}/reverse`, {
    token,
    method: "POST",
    body: JSON.stringify({ reason }),
  });
