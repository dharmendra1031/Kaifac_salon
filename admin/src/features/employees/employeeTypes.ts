export interface EmployeeBranchOption {
  id: number;
  code: string;
  name: string;
  canManage: boolean;
  availabilityEnabled: boolean;
  shiftsEnabled: boolean;
}

export interface EmployeeServiceOption {
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  durationMinutes: number;
  branchIds: number[];
}

export interface EmployeeOptions {
  todayLocalDate: string;
  nextEmployeeCode: string;
  branches: EmployeeBranchOption[];
  services: EmployeeServiceOption[];
  canManageMaster: boolean;
  phoneCountryCode: string;
  phoneMinLength: number | null;
  phoneMaxLength: number | null;
}

export interface EmployeeBranchAssignment {
  id: number;
  branchId: number;
  branchCode: string;
  branchName: string;
  isPrimary: boolean;
  isActive: boolean;
  versionNumber: number;
}

export interface EmployeeSkill {
  id: number;
  serviceId: number;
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
  id: number;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  photoUrl: string | null;
  mobileNormalized?: string | null;
  emailNormalized?: string | null;
  jobTitleEnglish?: string | null;
  jobTitleArabic?: string | null;
  hireDate: string;
  target: number;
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
  id: number;
  employeeId: number;
  branchId?: number | null;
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
  id: number;
  employeeId: number;
  branchId: number;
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
  target: number;
  isBookable: boolean;
  notes: string | null;
  branches: Array<{ branchId: number; isPrimary: boolean }>;
  skills: Array<{
    serviceId: number;
    proficiencyLevel: number;
    customDurationMinutes: number | null;
    isBookable: boolean;
  }>;
  versionNumber?: number;
}

export interface SaveAvailabilityPayload {
  employeeId: number;
  branchId: number | null;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  isAvailable: boolean;
  versionNumber?: number;
}

export interface SaveShiftPayload {
  employeeId: number;
  branchId: number;
  shiftDate: string;
  startTime: string;
  endTime: string;
  breakMinutes: number;
  versionNumber?: number;
}
