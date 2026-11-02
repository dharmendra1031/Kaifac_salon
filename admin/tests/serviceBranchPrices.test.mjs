import assert from 'node:assert/strict';
import test from 'node:test';
import {
  branchPriceRowsForService,
  setBranchPriceMode,
  setBranchPriceValue,
} from '../src/features/services/serviceBranchPrices.ts';

test('newly active branch defaults to the shared base price', () => {
  const rows = branchPriceRowsForService([1], 12.5, []);
  assert.deepEqual(rows, [{ branchId: 1, mode: 'base', price: '12.5' }]);
});

test('custom mode permits a separate price and base mode restores inheritance', () => {
  const [initial] = branchPriceRowsForService([1], 12.5, []);
  const custom = setBranchPriceValue(setBranchPriceMode(initial, 'custom', 12.5), '15');
  assert.deepEqual(custom, { branchId: 1, mode: 'custom', price: '15' });
  assert.deepEqual(setBranchPriceMode(custom, 'base', 13), {
    branchId: 1,
    mode: 'base',
    price: '13',
  });
});

test('existing custom price remains independent when base price changes', () => {
  const rows = branchPriceRowsForService([1, 2], 13, [
    { branchId: 2, price: 15 },
  ]);
  assert.deepEqual(rows, [
    { branchId: 1, mode: 'base', price: '13' },
    { branchId: 2, mode: 'custom', price: '15' },
  ]);
});

test('switching to custom after base changes starts from the new base price', () => {
  const [row] = branchPriceRowsForService([1], 12.5, []);
  assert.deepEqual(setBranchPriceMode(row, 'custom', 13), {
    branchId: 1,
    mode: 'custom',
    price: '13',
  });
});
