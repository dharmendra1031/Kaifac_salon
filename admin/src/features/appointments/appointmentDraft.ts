import type { AppointmentSource } from './appointmentTypes';

export interface AppointmentServiceDraft {
  key: string;
  serviceId: string;
  employeeId: string;
  notes: string;
}

export interface AppointmentDraft {
  id: number | null;
  branchId: string;
  customerMode: 'customer' | 'guest';
  customerId: string;
  customerSearch: string;
  guestName: string;
  guestMobile: string;
  source: AppointmentSource;
  date: string;
  startTime: string;
  notes: string;
  customerNotes: string;
  services: AppointmentServiceDraft[];
  idempotencyKey: string;
  versionNumber: number;
}

export function createAppointmentServiceDraft(): AppointmentServiceDraft {
  return {
    key: createAppointmentClientKey(),
    serviceId: '',
    employeeId: '',
    notes: '',
  };
}

export function createAppointmentDraft(
  branchId: string,
  date: string,
  walkIn = false,
): AppointmentDraft {
  return {
    id: null,
    branchId,
    customerMode: walkIn ? 'guest' : 'customer',
    customerId: '',
    customerSearch: '',
    guestName: '',
    guestMobile: '',
    source: walkIn ? 'WALK_IN' : 'ADMIN',
    date,
    startTime: '10:00',
    notes: '',
    customerNotes: '',
    services: [createAppointmentServiceDraft()],
    idempotencyKey: createAppointmentClientKey(),
    versionNumber: 0,
  };
}

export function validateAppointmentDraft(draft: AppointmentDraft): string | null {
  if (!draft.branchId || !draft.date || !draft.startTime) {
    return 'Branch, date and start time are required.';
  }
  if (draft.source !== 'WALK_IN' && draft.customerMode !== 'customer') {
    return 'Scheduled appointments require a saved customer.';
  }
  if (draft.customerMode === 'customer' && !draft.customerId) {
    return 'Select a saved customer.';
  }
  if (draft.customerMode === 'guest' && !draft.guestName.trim()) {
    return 'Guest name is required.';
  }
  if (
    draft.services.length === 0 ||
    draft.services.some((service) => !service.serviceId || !service.employeeId)
  ) {
    return 'Select every service and its primary employee.';
  }
  if (new Set(draft.services.map((service) => service.serviceId)).size !== draft.services.length) {
    return 'The same service cannot be added twice.';
  }
  return null;
}

export function createAppointmentClientKey(): string {
  return typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `${Date.now()}-${Math.random().toString(36).slice(2)}`;
}
