export interface EmployeeBranchOption {
  id: string;
  code: string;
  name: string;
  canManage: boolean;
}

export interface EmployeeServiceOption {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  durationMinutes: number;
}

export interface EmployeeOptions {
  todayLocalDate: string;
  branches: EmployeeBranchOption[];
  services: EmployeeServiceOption[];
  canManageMaster: boolean;
  phoneCountryCode: string;
  phoneMinLength: number | null;
  phoneMaxLength: number | null;
}

export interface EmployeeBranchAssignment {
  id: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  isPrimary: boolean;
  isActive: boolean;
  versionNumber: number;
}

export interface EmployeeSkill {
  id: string;
  serviceId: string;
  serviceCode: string;
  serviceNameEnglish: string;
  serviceNameArabic: string;
  proficiencyLevel: number;
  customDurationMinutes?: number | null;
  isBookable: boolean;
  isActive: boolean;
  versionNumber: number;
}

export interface EmployeeSummary {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  photoUrl: string | null;
  mobileNormalized?: string | null;
  emailNormalized?: string | null;
  jobTitleEnglish?: string | null;
  jobTitleArabic?: string | null;
  hireDate: string;
  isBookable: boolean;
  isActive: boolean;
  branches: EmployeeBranchAssignment[];
  skills: EmployeeSkill[];
  versionNumber: number;
}

export interface EmployeeDetails extends EmployeeSummary {
  notes?: string | null;
}

export interface EmployeeAvailabilityRule {
  id: string;
  employeeId: string;
  branchId?: string | null;
  branchCode?: string | null;
  branchName?: string | null;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  effectiveFrom: string;
  effectiveTo?: string | null;
  isAvailable: boolean;
  isActive: boolean;
  versionNumber: number;
}

export interface EmployeeShift {
  id: string;
  employeeId: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  shiftDate: string;
  startTime: string;
  endTime: string;
  breakMinutes: number;
  isActive: boolean;
  versionNumber: number;
}

export interface SaveEmployeePayload {
  code: string;
  nameEnglish: string;
  nameArabic: string;
  photoUrl: string | null;
  mobile: string | null;
  email: string | null;
  jobTitleEnglish: string | null;
  jobTitleArabic: string | null;
  hireDate: string;
  isBookable: boolean;
  notes: string | null;
  branches: Array<{ branchId: string; isPrimary: boolean }>;
  skills: Array<{
    serviceId: string;
    proficiencyLevel: number;
    customDurationMinutes: number | null;
    isBookable: boolean;
  }>;
  versionNumber?: number;
}

export interface SaveAvailabilityPayload {
  employeeId: string;
  branchId: string | null;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  isAvailable: boolean;
  versionNumber?: number;
}

export interface SaveShiftPayload {
  employeeId: string;
  branchId: string;
  shiftDate: string;
  startTime: string;
  endTime: string;
  breakMinutes: number;
  versionNumber?: number;
}
