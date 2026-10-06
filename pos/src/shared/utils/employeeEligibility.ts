import type { PosEmployeeSummary } from '../../core/types';

export function canPerformService(employee: PosEmployeeSummary, serviceId: number): boolean {
  return (
    employee.isActive &&
    employee.skills.some(
      (skill) => skill.isActive && skill.serviceId === serviceId,
    )
  );
}
