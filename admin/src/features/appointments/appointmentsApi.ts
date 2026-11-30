import { apiRequest } from '../../core/apiClient';
import type {
  AppointmentDetails,
  AppointmentFilters,
  AppointmentOptions,
  AppointmentPageResponse,
  AppointmentSlotSearchResponse,
  AppointmentSlotServicePayload,
  SaveAppointmentPayload,
} from './appointmentTypes';

export type LifecycleAction = 'confirm' | 'check-in' | 'start' | 'complete' | 'cancel' | 'no-show';

function normalizeTimeOnly(value: string): string {
  const trimmed = value.trim();
  return /^\d{2}:\d{2}$/.test(trimmed) ? `${trimmed}:00` : trimmed;
}

function normalizePayload(payload: SaveAppointmentPayload): SaveAppointmentPayload {
  return {
    ...payload,
    localStartTime: normalizeTimeOnly(payload.localStartTime),
  };
}

export function getAppointmentOptions(
  token: string,
  branchId: string,
): Promise<AppointmentOptions> {
  const query = new URLSearchParams({ branchId });
  return apiRequest<AppointmentOptions>(`/api/appointments/options?${query}`, { token });
}

export function getAppointmentEditorOptions(
  token: string,
  branchId: string,
  date: string,
): Promise<AppointmentOptions> {
  const query = new URLSearchParams({ branchId, date });
  return apiRequest<AppointmentOptions>(`/api/appointments/editor-options?${query}`, { token });
}

export function getAppointments(
  token: string,
  filters: AppointmentFilters,
  signal?: AbortSignal,
): Promise<AppointmentPageResponse> {
  const query = new URLSearchParams({
    from: filters.from,
    to: filters.to,
    page: String(filters.page),
    pageSize: String(filters.pageSize),
  });
  if (filters.branchId) query.set('branchId', filters.branchId);
  if (filters.status) query.set('status', filters.status);
  if (filters.employeeId) query.set('employeeId', filters.employeeId);
  if (filters.source) query.set('source', filters.source);
  if (filters.search.trim()) query.set('search', filters.search.trim());
  return apiRequest<AppointmentPageResponse>(`/api/appointments?${query}`, { token, signal });
}

export function getAppointment(token: string, id: number): Promise<AppointmentDetails> {
  return apiRequest<AppointmentDetails>(`/api/appointments/${id}`, { token });
}

export function createAppointment(
  token: string,
  payload: SaveAppointmentPayload,
): Promise<AppointmentDetails> {
  return apiRequest<AppointmentDetails>('/api/appointments', {
    token,
    method: 'POST',
    body: JSON.stringify(normalizePayload(payload)),
  });
}

export function updateAppointment(
  token: string,
  id: number,
  payload: SaveAppointmentPayload,
): Promise<AppointmentDetails> {
  return apiRequest<AppointmentDetails>(`/api/appointments/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify(normalizePayload(payload)),
  });
}

export function searchAvailableSlots(
  token: string,
  payload: {
    branchId: string;
    from: string;
    to: string;
    services: AppointmentSlotServicePayload[];
  },
): Promise<AppointmentSlotSearchResponse> {
  return apiRequest<AppointmentSlotSearchResponse>('/api/appointments/available-slots', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function changeAppointmentLifecycle(
  token: string,
  id: number,
  action: LifecycleAction,
  versionNumber: number,
  reason: string | null,
): Promise<AppointmentDetails> {
  return apiRequest<AppointmentDetails>(`/api/appointments/${id}/${action}`, {
    token,
    method: 'POST',
    body: JSON.stringify({ versionNumber, reason }),
  });
}
