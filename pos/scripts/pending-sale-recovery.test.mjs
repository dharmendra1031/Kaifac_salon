import assert from 'node:assert/strict';
import test from 'node:test';
import {
  clearPendingSaleCompletion,
  readPendingSaleCompletion,
  writePendingSaleCompletion,
} from '../src/features/checkout/pendingSaleRecovery.ts';

const completion = {
  heldBillId: null,
  heldBillVersionNumber: null,
  idempotencyKey: 'pos-retry-1',
  payments: [
    {
      salonPaymentMethodId: 1,
      amount: 12,
      cashTenderedAmount: null,
      externalReference: 'test',
      maskedDisplayData: null,
    },
  ],
  sale: { branchId: 7, lines: [{ type: 'SERVICE', itemId: 3, quantity: 1 }], discounts: [] },
};

function storage(allowed = true) {
  const entries = new Map();
  return {
    getItem: (key) => entries.get(key) ?? null,
    setItem: (key, value) => {
      if (!allowed) throw new Error('Storage unavailable');
      entries.set(key, value);
    },
    removeItem: (key) => entries.delete(key),
  };
}

test('pending sale survives reload with its exact idempotency key and payload', () => {
  globalThis.window = { sessionStorage: storage() };
  assert.equal(writePendingSaleCompletion('salon:user:branch:session', completion), true);
  assert.deepEqual(readPendingSaleCompletion('salon:user:branch:session'), completion);
  clearPendingSaleCompletion('salon:user:branch:session');
  assert.equal(readPendingSaleCompletion('salon:user:branch:session'), null);
});

test('storage failure is reported before attempting a financial request', () => {
  globalThis.window = { sessionStorage: storage(false) };
  assert.equal(writePendingSaleCompletion('salon:user:branch:session', completion), false);
});
