import type { PosEmployeeSummary } from '../../core/types';

export function canPerformService(employee: PosEmployeeSummary, serviceId: number): boolean {
  return (
    employee.isActive &&
    employee.isBookable &&
    employee.skills.some(
      (skill) => skill.isActive && skill.isBookable && skill.serviceId === serviceId,
    )
  );
}
