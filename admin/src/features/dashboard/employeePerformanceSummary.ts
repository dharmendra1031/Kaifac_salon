import type { TabularReportRow } from '../reports/reportTypes';

export function summarizeEmployeePerformance(rows: TabularReportRow[]) {
  const byEmployee = new Map<string, { key: string; name: string; services: number; amount: number }>();
  for (const { key, dashboard } of rows) {
    if (!dashboard) continue;
    const employee = byEmployee.get(key);
    if (employee) {
      employee.services += dashboard.totals[2] ?? 0;
      employee.amount += dashboard.totals[4] ?? 0;
    } else {
      byEmployee.set(key, {
        key, name: dashboard.cells[1] || '—',
        services: dashboard.totals[2] ?? 0,
        amount: dashboard.totals[4] ?? 0,
      });
    }
  }
  const employees = [...byEmployee.values()].sort((a, b) => b.services - a.services);
  return {
    employees,
    totalServices: employees.reduce((sum, row) => sum + row.services, 0),
    totalAmount: employees.reduce((sum, row) => sum + row.amount, 0),
  };
}
