import type { PosAppointmentDetails, PosAppointmentPage } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';

export function loadAppointmentsForDate(
  accessToken: string,
  branchId: number,
  localDate: string,
  signal?: AbortSignal,
) {
  const encodedBranchId = encodeURIComponent(branchId);
  const encodedDate = encodeURIComponent(localDate);
  return apiRequest<PosAppointmentPage>(
    `/api/appointments/?branchId=${encodedBranchId}&from=${encodedDate}&to=${encodedDate}&page=1&pageSize=100`,
    { signal },
    accessToken,
  );
}

export function loadAppointmentDetails(accessToken: string, appointmentId: number) {
  return apiRequest<PosAppointmentDetails>(
    `/api/appointments/${encodeURIComponent(appointmentId)}`,
    {},
    accessToken,
  );
}
