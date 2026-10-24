import type { TabularReportRow } from '../reports/reportTypes';

export interface BranchEmployeePerformanceRows {
  branchId: number;
  branchName: string;
  rows: TabularReportRow[];
}

export function summarizeEmployeePerformance(branchReports: BranchEmployeePerformanceRows[]) {
  const byEmployee = new Map<string, {
    key: string;
    branchName: string;
    name: string;
    services: number;
    gross: number;
    amount: number;
  }>();

  for (const branch of branchReports) {
    for (const { key, dashboard } of branch.rows) {
      if (!dashboard) continue;
      const groupKey = `${branch.branchId}:${key}`;
      const employee = byEmployee.get(groupKey);
      if (employee) {
        employee.services += dashboard.totals[2] ?? 0;
        employee.gross += dashboard.totals[3] ?? 0;
        employee.amount += dashboard.totals[4] ?? 0;
      } else {
        byEmployee.set(groupKey, {
          key: groupKey,
          branchName: branch.branchName,
          name: dashboard.cells[1] || '—',
          services: dashboard.totals[2] ?? 0,
          gross: dashboard.totals[3] ?? 0,
          amount: dashboard.totals[4] ?? 0,
        });
      }
    }
  }

  const employees = [...byEmployee.values()].sort((a, b) =>
    a.branchName.localeCompare(b.branchName) || b.services - a.services);
  return {
    employees,
    totalServices: employees.reduce((sum, row) => sum + row.services, 0),
    totalGross: employees.reduce((sum, row) => sum + row.gross, 0),
    totalAmount: employees.reduce((sum, row) => sum + row.amount, 0),
  };
}

export function summarizeEmployeePerformanceDetails(branchReports: BranchEmployeePerformanceRows[]) {
  const details = branchReports.flatMap((branch) => branch.rows.flatMap((row) =>
    row.dashboard ? [{
      key: `${branch.branchId}:${row.key}`,
      branchName: branch.branchName,
      cells: row.dashboard.cells,
      totals: row.dashboard.totals,
    }] : []));
  const dateKey = (value: string) => {
    const [day, month, year] = value.split('/');
    return `${year}-${month}-${day}`;
  };
  details.sort((a, b) => dateKey(a.cells[0]).localeCompare(dateKey(b.cells[0])) ||
    a.branchName.localeCompare(b.branchName));
  return {
    details,
    totalServices: details.reduce((sum, row) => sum + (row.totals[6] ?? 0), 0),
    totalGross: details.reduce((sum, row) => sum + (row.totals[8] ?? 0), 0),
    totalAmount: details.reduce((sum, row) => sum + (row.totals[9] ?? 0), 0),
  };
}
