import type { TabularReportRow } from '../reports/reportTypes';

export function summarizeEmployeePerformance(rows: TabularReportRow[]) {
  const employees = rows.flatMap(({ key, dashboard }) => dashboard ? [{
    key,
    name: dashboard.cells[1] || '—',
    services: dashboard.totals[2] ?? 0,
    amount: dashboard.totals[4] ?? 0,
  }] : []);
  return {
    employees,
    totalServices: employees.reduce((sum, row) => sum + row.services, 0),
    totalAmount: employees.reduce((sum, row) => sum + row.amount, 0),
  };
}
