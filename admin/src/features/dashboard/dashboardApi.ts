import { ApiError } from '../../core/apiClient';
import { getAppointments } from '../appointments/appointmentsApi';
import type { AppointmentSummary } from '../appointments/appointmentTypes';
import { getInventoryBalances } from '../inventory/inventoryApi';
import type { InventoryBalance } from '../inventory/inventoryTypes';
import { getOperationalReport } from '../reports/reportsApi';
import type { OperationalReport } from '../reports/reportTypes';

export interface DashboardSnapshot {
  report: OperationalReport | null;
  appointments: AppointmentSummary[] | null;
  appointmentsEnabled: boolean;
  lowStock: InventoryBalance[] | null;
  errors: string[];
}

interface DashboardRequest {
  token: string;
  branchId: number;
  today: string;
  from: string;
  permissions: Set<string>;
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
}: DashboardRequest): Promise<DashboardSnapshot> {
  const reportRequest = permissions.has('reports.view')
    ? getOperationalReport(token, from, today, branchId)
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
        pageSize: 100,
      })
    : Promise.resolve(null);
  const inventoryRequest = permissions.has('inventory.view')
    ? getInventoryBalances(token, {
        branchId,
        lowStockOnly: true,
        activeOnly: true,
        page: 1,
        pageSize: 6,
      })
    : Promise.resolve(null);

  const [reportResult, appointmentResult, inventoryResult] = await Promise.allSettled([
    reportRequest,
    appointmentRequest,
    inventoryRequest,
  ]);
  const errors: string[] = [];

  if (reportResult.status === 'rejected') errors.push(errorMessage(reportResult.reason));
  const appointmentsDisabled =
    appointmentResult.status === 'rejected' &&
    appointmentResult.reason instanceof ApiError &&
    appointmentResult.reason.status === 409 &&
    appointmentResult.reason.message === 'Appointments are disabled for this branch.';
  if (appointmentResult.status === 'rejected' && !appointmentsDisabled)
    errors.push(errorMessage(appointmentResult.reason));
  if (inventoryResult.status === 'rejected') errors.push(errorMessage(inventoryResult.reason));

  return {
    report: reportResult.status === 'fulfilled' ? reportResult.value : null,
    appointments:
      appointmentResult.status === 'fulfilled' ? (appointmentResult.value?.items ?? null) : null,
    appointmentsEnabled: !appointmentsDisabled,
    lowStock:
      inventoryResult.status === 'fulfilled' ? (inventoryResult.value?.items ?? null) : null,
    errors: [...new Set(errors)],
  };
}
