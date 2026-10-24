import assert from 'node:assert/strict';
import test from 'node:test';
import { summarizeEmployeePerformance } from './employeePerformanceSummary.ts';
import * as employeeReport from './employeePerformanceSummary.ts';

function staffRow(key, name, quantity, gross, net) {
  return {
    key, label: '', detail: '', count: 0, value: 0, secondaryValue: 0,
    dashboard: {
      headingsEnglish: ['Employee Code', 'Employee Name', 'Total Service Quantity', 'Gross Sales', 'Net Sales'],
      headingsArabic: [],
      cells: [key, name, String(quantity), String(gross), String(net)],
      totals: [null, null, quantity, gross, net],
    },
  };
}

test('keeps Ali performance separated by branch while including invoiced service totals', () => {
  const result = summarizeEmployeePerformance([
    { branchId: 1, branchName: 'Salmiya', rows: [staffRow('101', 'Ali', 3, 30, 28)] },
    { branchId: 2, branchName: 'Hawally', rows: [staffRow('101', 'Ali', 2, 18, 17)] },
  ]);
  assert.deepEqual(result.employees.map(({ branchName, name, services, gross, amount }) =>
    ({ branchName, name, services, gross, amount })), [
    { branchName: 'Hawally', name: 'Ali', services: 2, gross: 18, amount: 17 },
    { branchName: 'Salmiya', name: 'Ali', services: 3, gross: 30, amount: 28 },
  ]);
  assert.equal(result.totalServices, 5);
  assert.equal(result.totalGross, 48);
  assert.equal(result.totalAmount, 45);
});

test('combines the same employee snapshots within one branch and ignores empty rows', () => {
  const result = summarizeEmployeePerformance([
    { branchId: 1, branchName: 'Salmiya', rows: [
      staffRow('101', 'Ali', 2, 10, 10),
      staffRow('101', 'Ali Kumar', 1, 15, 15),
      { key: 'missing', label: '', detail: '', count: 0, value: 0, secondaryValue: 0 },
    ] },
  ]);
  assert.equal(result.employees.length, 1);
  assert.equal(result.employees[0].services, 3);
  assert.equal(result.employees[0].gross, 25);
  assert.equal(result.employees[0].amount, 25);
});

test('details include every invoiced primary-employee service from each branch once', () => {
  const line = (key, date, quantity, unitPrice, gross, net) => ({
    key, label: '', detail: '', count: 0, value: 0, secondaryValue: 0,
    dashboard: {
      headingsEnglish: [], headingsArabic: [],
      cells: [date, '101', 'Ali', 'Hair Color', key, 'Customer',
        String(quantity), String(unitPrice), String(gross), String(net)],
      totals: [null, null, null, null, null, null, quantity, null, gross, net],
    },
  });
  const result = employeeReport.summarizeEmployeePerformanceDetails([
    { branchId: 2, branchName: 'Hawally', rows: [line('INV-2', '24/10/2026', 1, 15, 15, 14)] },
    { branchId: 1, branchName: 'Salmiya', rows: [line('INV-1', '23/10/2026', 2, 5, 10, 9)] },
  ]);
  assert.deepEqual(result.details.map((item) => item.key), ['1:INV-1', '2:INV-2']);
  assert.equal(result.totalServices, 3);
  assert.equal(result.totalGross, 25);
  assert.equal(result.totalAmount, 23);
});
