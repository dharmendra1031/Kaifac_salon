export type AppointmentStatus =
  | 'BOOKED'
  | 'CONFIRMED'
  | 'CHECKED_IN'
  | 'IN_SERVICE'
  | 'COMPLETED'
  | 'CANCELLED'
  | 'NO_SHOW';

export type AppointmentSource = 'ADMIN' | 'WALK_IN' | 'CUSTOMER_APP' | 'ONLINE_BOOKING';

export interface AppointmentBranchOption {
  id: string;
  code: string;
  name: string;
  canManage: boolean;
}

export interface AppointmentServiceOption {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  durationMinutes: number;
  effectivePrice: number;
}

export interface AppointmentEmployeeOption {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  serviceIds: string[];
}

export interface AppointmentOptions {
  todayLocalDate: string;
  timeZoneId: string;
  slotIntervalMinutes: number;
  allowWalkIn: boolean;
  maximumEmployeesPerService: number;
  defaultContributionMethod: string;
  branches: AppointmentBranchOption[];
  services: AppointmentServiceOption[];
  employees: AppointmentEmployeeOption[];
}

interface AppointmentIdentity {
  id: string;
  appointmentNumber: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  customerId: string | null;
  customerDisplayName: string;
  customerMobile: string | null;
  source: AppointmentSource;
  status: AppointmentStatus;
  localAppointmentDate: string;
  localStartTime: string;
  localEndTime: string;
  startAtUtc: string;
  endAtUtc: string;
  versionNumber: number;
}

export interface AppointmentSummary extends AppointmentIdentity {
  serviceCount: number;
  employeeNames: string[];
}

export interface AppointmentPageResponse {
  items: AppointmentSummary[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AppointmentServiceEmployee {
  id: string;
  employeeId: string;
  employeeCode: string;
  employeeNameEnglish: string;
  employeeNameArabic: string;
  isPrimary: boolean;
  roleCode: string | null;
  contributionMethod: string;
  contributionValue: number | null;
  assignedStartAtUtc: string;
  assignedEndAtUtc: string;
  versionNumber: number;
}

export interface AppointmentServiceLine {
  id: string;
  serviceId: string;
  serviceCode: string;
  serviceNameEnglish: string;
  serviceNameArabic: string;
  durationMinutes: number;
  unitPrice: number;
  quantity: number;
  lineStartAtUtc: string;
  lineEndAtUtc: string;
  status: string;
  displayOrder: number;
  notes: string | null;
  employees: AppointmentServiceEmployee[];
  versionNumber: number;
}

export interface AppointmentStatusHistory {
  id: string;
  fromStatus: AppointmentStatus | null;
  toStatus: AppointmentStatus;
  reason: string | null;
  changedAtUtc: string;
  changedByUserId: string | null;
  branchIdSnapshot: string;
  metadataJson: string | null;
}

export interface AppointmentDetails extends AppointmentIdentity {
  customerCode: string | null;
  guestName: string | null;
  guestMobileNormalized: string | null;
  timeZoneId: string;
  notes: string | null;
  customerNotes: string | null;
  cancellationReason: string | null;
  noShowReason: string | null;
  checkedInAtUtc: string | null;
  startedAtUtc: string | null;
  completedAtUtc: string | null;
  cancelledAtUtc: string | null;
  services: AppointmentServiceLine[];
  statusHistory: AppointmentStatusHistory[];
}

export interface AppointmentServiceEmployeePayload {
  employeeId: string;
  isPrimary: boolean;
  roleCode: string | null;
  contributionMethod: string;
  contributionValue: number | null;
}

export interface AppointmentServicePayload {
  serviceId: string;
  notes: string | null;
  employees: AppointmentServiceEmployeePayload[];
}

export interface SaveAppointmentPayload {
  branchId: string;
  customerId: string | null;
  guestName: string | null;
  guestMobile: string | null;
  source: AppointmentSource;
  localAppointmentDate: string;
  localStartTime: string;
  notes: string | null;
  customerNotes: string | null;
  services: AppointmentServicePayload[];
  idempotencyKey: string | null;
  versionNumber?: number;
}

export interface AppointmentSlotServicePayload {
  serviceId: string;
  preferredEmployeeId: string | null;
}

export interface AppointmentSlotAssignment {
  serviceId: string;
  serviceCode: string;
  serviceNameEnglish: string;
  serviceNameArabic: string;
  employeeId: string;
  employeeCode: string;
  employeeNameEnglish: string;
  employeeNameArabic: string;
  durationMinutes: number;
  localStartTime: string;
  localEndTime: string;
  startAtUtc: string;
  endAtUtc: string;
}

export interface AppointmentSlotCombination {
  totalDurationMinutes: number;
  localEndTime: string;
  endAtUtc: string;
  assignments: AppointmentSlotAssignment[];
}

export interface AppointmentAvailableSlot {
  date: string;
  localStartTime: string;
  combinations: AppointmentSlotCombination[];
}

export interface AppointmentSlotSearchResponse {
  branchId: string;
  branchCode: string;
  branchName: string;
  timeZoneId: string;
  slotIntervalMinutes: number;
  from: string;
  to: string;
  isTruncated: boolean;
  slots: AppointmentAvailableSlot[];
}

export interface AppointmentFilters {
  branchId: string;
  from: string;
  to: string;
  status: string;
  employeeId: string;
  source: string;
  search: string;
  page: number;
  pageSize: number;
}
