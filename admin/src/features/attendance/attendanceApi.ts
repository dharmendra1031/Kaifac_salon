import { apiRequest } from "../../core/apiClient";
import type {
  AttendanceOptions,
  AttendanceRecord,
  CreateTimeOffPayload,
  SaveAttendancePayload,
  TimeOffRecord,
} from "./attendanceTypes";

function query(filters: Record<string, string>) {
  const result = new URLSearchParams();
  Object.entries(filters).forEach(([key, value]) => {
    if (value) result.set(key, value);
  });
  return result;
}
export const getAttendanceOptions = (token: string) =>
  apiRequest<AttendanceOptions>("/api/attendance/options", { token });
export const getAttendance = (
  token: string,
  filters: { branchId: string; employeeId: string; from: string; to: string },
) =>
  apiRequest<AttendanceRecord[]>(`/api/attendance?${query(filters)}`, {
    token,
  });
export const saveAttendance = (token: string, payload: SaveAttendancePayload) =>
  apiRequest<AttendanceRecord>("/api/attendance", {
    token,
    method: "PUT",
    body: JSON.stringify(payload),
  });
export const getTimeOff = (
  token: string,
  filters: { branchId: string; employeeId: string; from: string; to: string },
) =>
  apiRequest<TimeOffRecord[]>(`/api/attendance/time-off?${query(filters)}`, {
    token,
  });
export const createTimeOff = (token: string, payload: CreateTimeOffPayload) =>
  apiRequest<TimeOffRecord>("/api/attendance/time-off", {
    token,
    method: "POST",
    body: JSON.stringify(payload),
  });
export const decideTimeOff = (
  token: string,
  id: string,
  status: string,
  versionNumber: number,
) =>
  apiRequest<TimeOffRecord>(`/api/attendance/time-off/${id}/decision`, {
    token,
    method: "PATCH",
    body: JSON.stringify({ status, versionNumber }),
  });
