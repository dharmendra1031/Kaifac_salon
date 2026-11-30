import { ApiError } from '../../core/apiClient';
import { getAppointments } from '../appointments/appointmentsApi';
import type { AppointmentSummary } from '../appointments/appointmentTypes';
import { getInventoryBalances } from '../inventory/inventoryApi';
import { getOperationalReport } from '../reports/reportsApi';
import type { OperationalReport } from '../reports/reportTypes';

export interface DashboardSnapshot {
  report: OperationalReport | null;
  appointments: AppointmentSummary[] | null;
  appointmentCount: number | null;
  inServiceCount: number | null;
  appointmentsEnabled: boolean;
  lowStockCount: number | null;
  errors: string[];
}

interface DashboardRequest {
  token: string;
  branchId: number;
  today: string;
  from: string;
  permissions: Set<string>;
  signal?: AbortSignal;
}

function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : 'Dashboard data could not be loaded.';
}

export async function getDashboardSnapshot({
  token,
  branchId,
  today,
  from,
  permissions,
  signal,
}: DashboardRequest): Promise<DashboardSnapshot> {
  const reportRequest = permissions.has('reports.view')
    ? getOperationalReport(token, from, today, branchId, signal)
    : Promise.resolve(null);
  const appointmentRequest = permissions.has('appointments.view')
    ? getAppointments(token, {
        branchId: String(branchId),
        from: today,
        to: today,
        status: '',
        employeeId: '',
        source: '',
        search: '',
        page: 1,
        pageSize: 7,
      }, signal)
    : Promise.resolve(null);
  const inServiceRequest = permissions.has('appointments.view')
    ? getAppointments(token, {
        branchId: String(branchId),
        from: today,
        to: today,
        status: 'IN_SERVICE',
        employeeId: '',
        source: '',
        search: '',
        page: 1,
        pageSize: 1,
      }, signal)
    : Promise.resolve(null);
  const inventoryRequest = permissions.has('inventory.view')
    ? getInventoryBalances(token, {
        branchId,
        lowStockOnly: true,
        activeOnly: true,
        page: 1,
        pageSize: 1,
      }, signal)
    : Promise.resolve(null);

  const [reportResult, appointmentResult, inServiceResult, inventoryResult] = await Promise.allSettled([
    reportRequest,
    appointmentRequest,
    inServiceRequest,
    inventoryRequest,
  ]);
  const errors: string[] = [];

  if (reportResult.status === 'rejected') errors.push(errorMessage(reportResult.reason));
  const appointmentsDisabled =
    [appointmentResult, inServiceResult].some((result) =>
      result.status === 'rejected' &&
      result.reason instanceof ApiError &&
      result.reason.status === 409 &&
      result.reason.message === 'Appointments are disabled for this branch.',
    );
  if (appointmentResult.status === 'rejected' && !appointmentsDisabled)
    errors.push(errorMessage(appointmentResult.reason));
  if (inServiceResult.status === 'rejected' && !appointmentsDisabled)
    errors.push(errorMessage(inServiceResult.reason));
  if (inventoryResult.status === 'rejected') errors.push(errorMessage(inventoryResult.reason));

  return {
    report: reportResult.status === 'fulfilled' ? reportResult.value : null,
    appointments:
      appointmentResult.status === 'fulfilled' ? (appointmentResult.value?.items ?? null) : null,
    appointmentCount:
      appointmentResult.status === 'fulfilled' ? (appointmentResult.value?.totalCount ?? null) : null,
    inServiceCount:
      inServiceResult.status === 'fulfilled' ? (inServiceResult.value?.totalCount ?? null) : null,
    appointmentsEnabled: !appointmentsDisabled,
    lowStockCount:
      inventoryResult.status === 'fulfilled' ? (inventoryResult.value?.lowStockCount ?? null) : null,
    errors: [...new Set(errors)],
  };
}
