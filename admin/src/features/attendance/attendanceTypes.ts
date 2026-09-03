export interface AttendanceBranchOption {
  id: number;
  code: string;
  name: string;
  canManage: boolean;
}
export interface AttendanceEmployeeOption {
  id: number;
  code: string;
  name: string;
  branchIds: number[];
}
export interface AttendanceOptions {
  todayLocalDate: string;
  branches: AttendanceBranchOption[];
  employees: AttendanceEmployeeOption[];
}
export interface AttendanceRecord {
  id: number;
  branchId: number;
  employeeId: number;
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
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  branchId?: number | null;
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
  branchId: number;
  employeeId: number;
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
  employeeId: number;
  branchId: number | null;
  startDate: string;
  endDate: string;
  startTime: string | null;
  endTime: string | null;
  type: string;
  reason: string;
}
