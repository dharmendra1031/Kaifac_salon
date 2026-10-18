import type { EmployeeDraft } from './employeePageModel';
import type { EmployeeDetails, EmployeeOptions } from './employeeTypes';

export interface UnavailableEmployeeSkill {
  serviceId: number;
  serviceName: string;
  availableBranchNames: string[];
}

// Keep legacy skills in the draft so an employee's assignments are never removed silently.
export function findUnavailableEmployeeSkills(
  draft: Pick<EmployeeDraft, 'branchIds' | 'skills'>,
  options: Pick<EmployeeOptions, 'branches' | 'services'>,
  savedSkills: EmployeeDetails['skills'] = [],
): UnavailableEmployeeSkill[] {
  const assignedBranchIds = new Set(draft.branchIds);
  const servicesById = new Map(options.services.map((service) => [service.id, service]));
  const savedSkillsById = new Map(savedSkills.map((skill) => [skill.serviceId, skill]));
  const branchNamesById = new Map(options.branches.map((branch) => [branch.id, branch.name]));

  return Object.keys(draft.skills)
    .map(Number)
    .filter((serviceId) => {
      const service = servicesById.get(serviceId);
      return !service || !service.branchIds.some((branchId) => assignedBranchIds.has(branchId));
    })
    .map((serviceId) => {
      const service = servicesById.get(serviceId);
      const savedSkill = savedSkillsById.get(serviceId);
      return {
        serviceId,
        serviceName: service?.nameEnglish ?? savedSkill?.serviceNameEnglish ?? `Service #${serviceId}`,
        availableBranchNames: service?.branchIds.map((branchId) =>
          branchNamesById.get(branchId) ?? `Branch ${branchId}`) ?? [],
      };
    });
}
