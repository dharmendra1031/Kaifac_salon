export interface AttendanceBranchOption {
  id: string;
  code: string;
  name: string;
  canManage: boolean;
}
export interface AttendanceEmployeeOption {
  id: string;
  code: string;
  name: string;
  branchIds: string[];
}
export interface AttendanceOptions {
  todayLocalDate: string;
  branches: AttendanceBranchOption[];
  employees: AttendanceEmployeeOption[];
}
export interface AttendanceRecord {
  id: string;
  branchId: string;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  date: string;
  status: string;
  checkInAtUtc?: string | null;
  checkOutAtUtc?: string | null;
  scheduledMinutes: number;
  workedMinutes: number;
  breakMinutes: number;
  lateMinutes: number;
  overtimeMinutes: number;
  source: string;
  notes?: string | null;
  versionNumber: number;
}
export interface TimeOffRecord {
  id: string;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  branchId?: string | null;
  startDate: string;
  endDate: string;
  startTime?: string | null;
  endTime?: string | null;
  type: string;
  status: string;
  reason: string;
  approvedAtUtc?: string | null;
  isActive: boolean;
  versionNumber: number;
}
export interface SaveAttendancePayload {
  branchId: string;
  employeeId: string;
  date: string;
  status: string;
  checkInAtUtc: string | null;
  checkOutAtUtc: string | null;
  scheduledMinutes: number;
  workedMinutes: number;
  breakMinutes: number;
  lateMinutes: number;
  overtimeMinutes: number;
  notes: string | null;
  versionNumber?: number | null;
}
export interface CreateTimeOffPayload {
  employeeId: string;
  branchId: string | null;
  startDate: string;
  endDate: string;
  startTime: string | null;
  endTime: string | null;
  type: string;
  reason: string;
}
