import assert from 'node:assert/strict';
import test from 'node:test';
import {
  readLegacyHeldBills,
  readInvalidLegacyHeldBills,
  removeLegacyHeldBill,
  legacyHeldBillIdempotencyKey,
} from '../src/features/held-bills/legacyHeldBills.ts';

function withStorage(run) {
  const originalWindow = globalThis.window;
  const items = new Map();
  globalThis.window = {
    localStorage: {
      getItem(key) {
        return items.get(key) ?? null;
      },
      setItem(key, value) {
        items.set(key, value);
      },
      removeItem(key) {
        items.delete(key);
      },
    },
  };
  try {
    run(items);
  } finally {
    globalThis.window = originalWindow;
  }
}

test('valid older holds migrate with a stable key; only confirmed branch record is removed', () => {
  withStorage((items) => {
    const key = 'SALON:pos:held-bills:9:2';
    const draft = {
      branchId: 2,
      guestName: 'Guest',
      guestMobile: '',
      notes: '',
      discount: {},
      lines: [{ id: 14, type: 'SERVICE', quantity: 1 }],
    };
    items.set(
      key,
      JSON.stringify([
        { id: 'old-1', branchId: 2, label: 'Valid', draft },
        { id: 'old-1', branchId: 3, label: 'Other branch', draft: { ...draft, branchId: 3 } },
      ]),
    );
    assert.equal(readLegacyHeldBills(9, 2).length, 1);
    assert.equal(
      legacyHeldBillIdempotencyKey(9, 2, 'old-1'),
      legacyHeldBillIdempotencyKey(9, 2, 'old-1'),
    );
    assert.equal(removeLegacyHeldBill(9, 2, 'old-1'), true);
    assert.equal(JSON.parse(items.get(key)).length, 1);
    assert.equal(JSON.parse(items.get(key))[0].branchId, 3);
  });
});

test('invalid older hold remains visible until explicit branch-scoped discard', () => {
  withStorage((items) => {
    const key = 'SALON:pos:held-bills:9:2';
    items.set(
      key,
      JSON.stringify([
        { id: 'bad-1', branchId: 2, label: 'Broken', draft: { branchId: 2, lines: [] } },
      ]),
    );
    assert.equal(readLegacyHeldBills(9, 2).length, 0);
    assert.deepEqual(
      readInvalidLegacyHeldBills(9, 2).map((item) => item.id),
      ['bad-1'],
    );
    assert.equal(removeLegacyHeldBill(9, 3, 'bad-1'), false);
    assert.equal(items.has(key), true);
    assert.equal(removeLegacyHeldBill(9, 2, 'bad-1'), true);
    assert.equal(items.has(key), false);
  });
});
