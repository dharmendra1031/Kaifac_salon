import type { PosAppointmentDetails, PosAppointmentPage } from '../../core/types';
import { ApiError, apiRequest } from '../../shared/api/apiClient';

const appointmentPageSize = 100;

export async function loadAppointmentsForDate(
  accessToken: string,
  branchId: number,
  localDate: string,
  signal?: AbortSignal,
): Promise<PosAppointmentPage> {
  const encodedBranchId = encodeURIComponent(branchId);
  const encodedDate = encodeURIComponent(localDate);
  const items: PosAppointmentPage['items'] = [];
  let page = 1;
  let totalCount = 0;
  let totalPages = 1;

  do {
    const result = await apiRequest<PosAppointmentPage>(
      `/api/pos/appointment-pages?branchId=${encodedBranchId}&date=${encodedDate}&page=${page}&pageSize=${appointmentPageSize}`,
      { signal },
      accessToken,
    );

    if (!isAppointmentPage(result, page)) {
      throw new ApiError(
        0,
        'Invalid appointment response',
        'The server returned an invalid POS appointment page.',
      );
    }

    items.push(...result.items);
    totalCount = result.totalCount;
    totalPages = result.totalPages;
    page += 1;
  } while (page <= totalPages);

  return {
    items,
    page: 1,
    pageSize: items.length,
    totalCount,
    totalPages: items.length === 0 ? 0 : 1,
  };
}

export function loadAppointmentDetails(accessToken: string, appointmentId: number) {
  return apiRequest<PosAppointmentDetails>(
    `/api/pos/appointments/${encodeURIComponent(appointmentId)}`,
    {},
    accessToken,
  );
}

function isAppointmentPage(value: PosAppointmentPage, expectedPage: number): boolean {
  return Boolean(
    value &&
      Array.isArray(value.items) &&
      value.page === expectedPage &&
      Number.isSafeInteger(value.pageSize) &&
      value.pageSize > 0 &&
      Number.isSafeInteger(value.totalCount) &&
      value.totalCount >= 0 &&
      Number.isSafeInteger(value.totalPages) &&
      value.totalPages >= 0,
  );
}
