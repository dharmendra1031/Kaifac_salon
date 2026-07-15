import { apiRequest } from '../../core/apiClient';
import type {
  EmployeeAvailabilityRule,
  EmployeeDetails,
  EmployeeOptions,
  EmployeeShift,
  EmployeeSummary,
  SaveAvailabilityPayload,
  SaveEmployeePayload,
  SaveShiftPayload,
} from './employeeTypes';

export function getEmployeeOptions(token: string): Promise<EmployeeOptions> {
  return apiRequest<EmployeeOptions>('/api/employees/options', { token });
}

export function getEmployees(
  token: string,
  filters: { branchId: string; includeInactive: boolean; search: string },
): Promise<EmployeeSummary[]> {
  const query = new URLSearchParams();
  query.set('includeInactive', String(filters.includeInactive));
  if (filters.branchId) query.set('branchId', filters.branchId);
  if (filters.search.trim()) query.set('search', filters.search.trim());
  return apiRequest<EmployeeSummary[]>(`/api/employees?${query}`, { token });
}

export function getEmployee(token: string, id: string): Promise<EmployeeDetails> {
  return apiRequest<EmployeeDetails>(`/api/employees/${id}`, { token });
}

export function createEmployee(token: string, payload: SaveEmployeePayload): Promise<EmployeeDetails> {
  return apiRequest<EmployeeDetails>('/api/employees', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateEmployee(
  token: string,
  id: string,
  payload: SaveEmployeePayload,
): Promise<EmployeeDetails> {
  return apiRequest<EmployeeDetails>(`/api/employees/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function changeEmployeeStatus(token: string, employee: EmployeeDetails): Promise<EmployeeDetails> {
  return apiRequest<EmployeeDetails>(`/api/employees/${employee.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !employee.isActive,
      versionNumber: employee.versionNumber,
    }),
  });
}

export function getEmployeeAvailability(
  token: string,
  employeeId: string,
  includeInactive = true,
): Promise<EmployeeAvailabilityRule[]> {
  return apiRequest<EmployeeAvailabilityRule[]>(
    `/api/employees/${employeeId}/availability?includeInactive=${includeInactive}`,
    { token },
  );
}

export function createAvailability(
  token: string,
  payload: SaveAvailabilityPayload,
): Promise<EmployeeAvailabilityRule> {
  return apiRequest<EmployeeAvailabilityRule>('/api/employee-availability', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateAvailability(
  token: string,
  id: string,
  payload: SaveAvailabilityPayload,
): Promise<EmployeeAvailabilityRule> {
  return apiRequest<EmployeeAvailabilityRule>(`/api/employee-availability/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function changeAvailabilityStatus(
  token: string,
  rule: EmployeeAvailabilityRule,
): Promise<EmployeeAvailabilityRule> {
  return apiRequest<EmployeeAvailabilityRule>(`/api/employee-availability/${rule.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !rule.isActive,
      versionNumber: rule.versionNumber,
    }),
  });
}

export function getEmployeeShifts(
  token: string,
  filters: { employeeId: string; branchId: string; from: string; to: string; includeInactive: boolean },
): Promise<EmployeeShift[]> {
  const query = new URLSearchParams({
    from: filters.from,
    to: filters.to,
    includeInactive: String(filters.includeInactive),
  });
  if (filters.employeeId) query.set('employeeId', filters.employeeId);
  if (filters.branchId) query.set('branchId', filters.branchId);
  return apiRequest<EmployeeShift[]>(`/api/employee-shifts?${query}`, { token });
}

export function createShift(token: string, payload: SaveShiftPayload): Promise<EmployeeShift> {
  return apiRequest<EmployeeShift>('/api/employee-shifts', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateShift(token: string, id: string, payload: SaveShiftPayload): Promise<EmployeeShift> {
  return apiRequest<EmployeeShift>(`/api/employee-shifts/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export function changeShiftStatus(token: string, shift: EmployeeShift): Promise<EmployeeShift> {
  return apiRequest<EmployeeShift>(`/api/employee-shifts/${shift.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !shift.isActive,
      versionNumber: shift.versionNumber,
    }),
  });
}
