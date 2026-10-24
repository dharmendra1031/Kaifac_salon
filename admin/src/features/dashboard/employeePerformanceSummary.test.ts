import assert from 'node:assert/strict';
import test from 'node:test';
import type { TabularReportRow } from '../reports/reportTypes';
import { summarizeEmployeePerformance } from './employeePerformanceSummary.ts';

function staffRow(key: string, name: string, quantity: number, netAmount: number): TabularReportRow {
  return {
    key, label: '', detail: '', count: 0, value: 0, secondaryValue: 0,
    dashboard: {
      headingsEnglish: ['Employee Code', 'Employee Name', 'Total Service Quantity', 'Gross Sales', 'Net Sales'],
      headingsArabic: [],
      cells: [key, name, String(quantity), String(netAmount), String(netAmount)],
      totals: [null, null, quantity, netAmount, netAmount],
    },
  };
}

test('sums service quantities and net amounts from staff report totals, not displayed strings', () => {
  const result = summarizeEmployeePerformance([
    staffRow('101', 'Amit', 5, 12.5),
    staffRow('102', 'Rahul', 3, 8.25),
  ]);
  assert.deepEqual(result.employees.map(({ name, services, amount }) => ({ name, services, amount })), [
    { name: 'Amit', services: 5, amount: 12.5 },
    { name: 'Rahul', services: 3, amount: 8.25 },
  ]);
  assert.equal(result.totalServices, 8);
  assert.equal(result.totalAmount, 20.75);
});

test('keeps a zero-sale employee and ignores rows without a dashboard summary', () => {
  const result = summarizeEmployeePerformance([
    staffRow('101', 'Amit', 0, 0),
    { key: 'empty', label: '', detail: '', count: 0, value: 0, secondaryValue: 0 },
  ]);
  assert.equal(result.employees.length, 1);
  assert.equal(result.totalServices, 0);
  assert.equal(result.totalAmount, 0);
});
