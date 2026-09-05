import { ApiError } from '../../core/apiClient';
import type { EmployeeDetails, EmployeeOptions } from './employeeTypes';

export interface EmployeeDraft {
  id: number | null;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  photoUrl: string;
  mobile: string;
  email: string;
  jobTitleEnglish: string;
  jobTitleArabic: string;
  hireDate: string;
  target: string;
  isBookable: boolean;
  notes: string;
  branchIds: number[];
  primaryBranchId: number | null;
  skills: Record<
    string,
    {
      proficiencyLevel: number;
      customDurationMinutes: string;
      isBookable: boolean;
    }
  >;
  versionNumber: number;
}

export interface AvailabilityDraft {
  id: number | null;
  branchId: number | null;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  effectiveFrom: string;
  effectiveTo: string;
  isAvailable: boolean;
  versionNumber: number;
}

export interface ShiftDraft {
  id: number | null;
  branchId: number | null;
  shiftDate: string;
  startTime: string;
  endTime: string;
  breakMinutes: number;
  versionNumber: number;
}

export type EmployeeWorkspaceTab = 'profile' | 'branches' | 'availability' | 'shifts';

export const dayNames = [
  'Sunday',
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
];

export function emptyEmployee(today = ''): EmployeeDraft {
  return {
    id: null,
    code: '',
    nameEnglish: '',
    nameArabic: '',
    photoUrl: '',
    mobile: '',
    email: '',
    jobTitleEnglish: '',
    jobTitleArabic: '',
    hireDate: today,
    target: '0',
    isBookable: true,
    notes: '',
    branchIds: [],
    primaryBranchId: null,
    skills: {},
    versionNumber: 0,
  };
}

export function emptyAvailability(today = ''): AvailabilityDraft {
  return {
    id: null,
    branchId: null,
    dayOfWeek: 0,
    startTime: '09:00',
    endTime: '18:00',
    effectiveFrom: today,
    effectiveTo: '',
    isAvailable: true,
    versionNumber: 0,
  };
}

export function emptyShift(today = ''): ShiftDraft {
  return {
    id: null,
    branchId: null,
    shiftDate: today,
    startTime: '09:00',
    endTime: '18:00',
    breakMinutes: 60,
    versionNumber: 0,
  };
}

export function addDays(value: string, days: number): string {
  const date = new Date(`${value}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}

export function toEmployeeDraft(employee: EmployeeDetails): EmployeeDraft {
  return {
    id: employee.id,
    code: employee.code,
    nameEnglish: employee.nameEnglish,
    nameArabic: employee.nameArabic,
    photoUrl: employee.photoUrl ?? '',
    mobile: employee.mobileNormalized ?? '',
    email: employee.emailNormalized ?? '',
    jobTitleEnglish: employee.jobTitleEnglish ?? '',
    jobTitleArabic: employee.jobTitleArabic ?? '',
    hireDate: employee.hireDate,
    target: String(employee.target ?? 0),
    isBookable: employee.isBookable,
    notes: employee.notes ?? '',
    branchIds: employee.branches.filter((item) => item.isActive).map((item) => item.branchId),
    primaryBranchId:
      employee.branches.find((item) => item.isActive && item.isPrimary)?.branchId ?? null,
    skills: Object.fromEntries(
      employee.skills
        .filter((item) => item.isActive)
        .map((skill) => [
          skill.serviceId,
          {
            proficiencyLevel: skill.proficiencyLevel,
            customDurationMinutes: skill.customDurationMinutes?.toString() ?? '',
            isBookable: skill.isBookable,
          },
        ]),
    ),
    versionNumber: employee.versionNumber,
  };
}

export function asApiError(error: unknown, fallback: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallback);
}

export function validateMobile(value: string, options: EmployeeOptions | null): string {
  if (!value) return '';
  if (!/^[0-9]+$/.test(value)) return 'Mobile number must contain digits only.';
  const min = options?.phoneMinLength ?? 1;
  const max = options?.phoneMaxLength ?? 30;
  return value.length < min || value.length > max
    ? `Mobile number must contain between ${min} and ${max} local digits.`
    : '';
}

export function phoneHint(options: EmployeeOptions | null): string {
  const prefix = options?.phoneCountryCode ?? '';
  const min = options?.phoneMinLength;
  const max = options?.phoneMaxLength;
  if (min && max && min === max) return `${prefix} · ${min} local digits`;
  if (min && max) return `${prefix} · ${min}–${max} local digits`;
  return prefix;
}