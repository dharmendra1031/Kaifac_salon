import assert from 'node:assert/strict';
import test from 'node:test';
import { groupDayClosingDetails } from '../src/features/reports/dayClosingDetails.ts';

test('Day Closing keeps split Cash and WAMD payments under one invoice without repeating items', () => {
  const groups = groupDayClosingDetails(
    [
      { invoiceNumber: 'INV-1', itemEnglish: 'Haircut', quantity: 1 },
      { invoiceNumber: 'INV-1', itemEnglish: 'Trim', quantity: 2 },
    ],
    [
      { invoiceNumber: 'INV-1', method: 'Cash', amount: 1.5 },
      { invoiceNumber: 'INV-1', method: 'WAMD', amount: 1 },
    ],
  );

  assert.equal(groups.length, 1);
  assert.deepEqual(
    groups[0].items.map((item) => item.itemEnglish),
    ['Haircut', 'Trim'],
  );
  assert.deepEqual(
    groups[0].payments.map((payment) => payment.method),
    ['Cash', 'WAMD'],
  );
  assert.equal(groups[0].totalReceived, 2.5);
});

test('Day Closing preserves payments collected for prior invoices with no current-day items', () => {
  const groups = groupDayClosingDetails(
    [{ invoiceNumber: 'INV-TODAY', quantity: 1 }],
    [{ invoiceNumber: 'INV-OLD', method: 'Cash', amount: 3 }],
  );

  assert.deepEqual(
    groups.map((group) => group.invoiceNumber),
    ['INV-TODAY', 'INV-OLD'],
  );
  assert.equal(groups[1].items.length, 0);
  assert.equal(groups[1].payments.length, 1);
  assert.equal(groups[1].totalReceived, 3);
});

test('Day Closing keeps refunds signed and does not add them to cash received', () => {
  const groups = groupDayClosingDetails(
    [],
    [
      { invoiceNumber: 'INV-OLD', method: 'Cash', amount: 5 },
      { invoiceNumber: 'INV-OLD', method: 'Cash', amount: -2 },
    ],
  );
  assert.equal(groups[0].totalReceived, 3);
  assert.equal(groups[0].payments[1].amount, -2);
});
