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

function normalizeTimeOnly(value: string): string {
  const trimmed = value.trim();
  return /^\d{2}:\d{2}$/.test(trimmed) ? `${trimmed}:00` : trimmed;
}

function toEntityId(value: string | number, fieldName: string): number {
  const id = Number(value);
  if (!Number.isSafeInteger(id) || id <= 0) {
    throw new Error(`${fieldName} must be a valid numeric ID.`);
  }
  return id;
}

function normalizeEmployeePayload(payload: SaveEmployeePayload) {
  return {
    ...payload,
    branches: payload.branches.map((branch) => ({
      ...branch,
      branchId: toEntityId(branch.branchId, 'branchId'),
    })),
    skills: payload.skills.map((skill) => ({
      ...skill,
      // Object.entries() always returns string keys. Convert the service key
      // back to the BIGINT/long API contract before sending it to the backend.
      serviceId: toEntityId(skill.serviceId, 'serviceId'),
    })),
  };
}

function normalizeAvailabilityPayload(payload: SaveAvailabilityPayload) {
  return {
    ...payload,
    employeeId: toEntityId(payload.employeeId, 'employeeId'),
    branchId: payload.branchId ? toEntityId(payload.branchId, 'branchId') : null,
    startTime: normalizeTimeOnly(payload.startTime),
    endTime: normalizeTimeOnly(payload.endTime),
  };
}

function normalizeShiftPayload(payload: SaveShiftPayload) {
  return {
    ...payload,
    employeeId: toEntityId(payload.employeeId, 'employeeId'),
    branchId: toEntityId(payload.branchId, 'branchId'),
    startTime: normalizeTimeOnly(payload.startTime),
    endTime: normalizeTimeOnly(payload.endTime),
  };
}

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

export function getEmployee(token: string, id: number): Promise<EmployeeDetails> {
  return apiRequest<EmployeeDetails>(`/api/employees/${id}`, { token });
}

export function createEmployee(
  token: string,
  payload: SaveEmployeePayload,
): Promise<EmployeeDetails> {
  return apiRequest<EmployeeDetails>('/api/employees', {
    token,
    method: 'POST',
    body: JSON.stringify(normalizeEmployeePayload(payload)),
  });
}

export function updateEmployee(
  token: string,
  id: number,
  payload: SaveEmployeePayload,
): Promise<EmployeeDetails> {
  return apiRequest<EmployeeDetails>(`/api/employees/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(normalizeEmployeePayload(payload)),
  });
}

export function changeEmployeeStatus(
  token: string,
  employee: EmployeeDetails,
): Promise<EmployeeDetails> {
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
  employeeId: number,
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
    body: JSON.stringify(normalizeAvailabilityPayload(payload)),
  });
}

export function updateAvailability(
  token: string,
  id: number,
  payload: SaveAvailabilityPayload,
): Promise<EmployeeAvailabilityRule> {
  return apiRequest<EmployeeAvailabilityRule>(`/api/employee-availability/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(normalizeAvailabilityPayload(payload)),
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
  filters: {
    employeeId: string;
    branchId: string;
    from: string;
    to: string;
    includeInactive: boolean;
  },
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
    body: JSON.stringify(normalizeShiftPayload(payload)),
  });
}

export function updateShift(
  token: string,
  id: number,
  payload: SaveShiftPayload,
): Promise<EmployeeShift> {
  return apiRequest<EmployeeShift>(`/api/employee-shifts/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(normalizeShiftPayload(payload)),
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
