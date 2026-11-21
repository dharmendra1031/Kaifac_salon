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
  id: number;
  code: string;
  name: string;
  canManage: boolean;
}

export interface AppointmentServiceOption {
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  durationMinutes: number;
  effectivePrice: number;
  categoryId: number;
  categoryNameEnglish: string;
  categoryNameArabic: string;
}

export interface AppointmentEmployeeOption {
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  serviceIds: number[];
}

export interface AppointmentOptions {
  todayLocalDate: string;
  timeZoneId: string;
  slotIntervalMinutes: number;
  allowWalkIn: boolean;
  maximumEmployeesPerService: number;
  defaultContributionMethod: string;
  phoneCountryCode: string;
  phoneMinLength: number | null;
  phoneMaxLength: number | null;
  branches: AppointmentBranchOption[];
  services: AppointmentServiceOption[];
  employees: AppointmentEmployeeOption[];
}

interface AppointmentIdentity {
  id: number;
  appointmentNumber: string;
  branchId: number;
  branchCode: string;
  branchName: string;
  customerId: number | null;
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
  id: number;
  employeeId: number;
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
  id: number;
  serviceId: number;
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
  id: number;
  fromStatus: AppointmentStatus | null;
  toStatus: AppointmentStatus;
  reason: string | null;
  changedAtUtc: string;
  changedByUserId: number | null;
  branchIdSnapshot: number;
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
  employeeId: number;
  isPrimary: boolean;
  roleCode: string | null;
  contributionMethod: string;
  contributionValue: number | null;
}

export interface AppointmentServicePayload {
  serviceId: number;
  notes: string | null;
  employees: AppointmentServiceEmployeePayload[];
}

export interface SaveAppointmentPayload {
  branchId: number;
  customerId: number | null;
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
  serviceId: number;
  preferredEmployeeId: number | null;
}

export interface AppointmentSlotAssignment {
  serviceId: number;
  serviceCode: string;
  serviceNameEnglish: string;
  serviceNameArabic: string;
  employeeId: number;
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
  branchId: number;
  branchCode: string;
  branchName: string;
  timeZoneId: string;
  slotIntervalMinutes: number;
  from: string;
  to: string;
  isTruncated: boolean;
  slots: AppointmentAvailableSlot[];
}

/**
 * Filter values are intentionally strings because they are controlled by HTML
 * selects/query-string inputs. Convert numeric IDs at the HTTP boundary.
 */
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
