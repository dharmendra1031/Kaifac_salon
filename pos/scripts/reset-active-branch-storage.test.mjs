import assert from 'node:assert/strict';
import test from 'node:test';
import { resetActiveBranchStorage } from '../src/features/held-bills/resetActiveBranchStorage.ts';

function storage() {
  const values = new Map();
  return {
    setItem: (key, value) => values.set(key, value),
    getItem: (key) => values.get(key) ?? null,
    removeItem: (key) => values.delete(key),
  };
}

test('reset removes only the active branch checkout and recovery keys', () => {
  const localStorage = storage();
  const sessionStorage = storage();
  globalThis.window = { localStorage, sessionStorage };
  localStorage.setItem('SALON:pos:held-bills:1:2', 'current');
  localStorage.setItem('SALON:pos:held-bills:1:3', 'other');
  localStorage.setItem('SALON:pos:active-checkout-context:2', 'current');
  localStorage.setItem('SALON:pos:active-checkout-context:3', 'other');
  sessionStorage.setItem('SALON:pos:pending-sale-completion:1:4:2:1', 'current');
  sessionStorage.setItem('SALON:pos:pending-sale-completion:1:4:3:1', 'other');

  resetActiveBranchStorage(1, 4, 2, 1);

  assert.equal(localStorage.getItem('SALON:pos:held-bills:1:2'), null);
  assert.equal(localStorage.getItem('SALON:pos:active-checkout-context:2'), null);
  assert.equal(sessionStorage.getItem('SALON:pos:pending-sale-completion:1:4:2:1'), null);
  assert.equal(localStorage.getItem('SALON:pos:held-bills:1:3'), 'other');
  assert.equal(localStorage.getItem('SALON:pos:active-checkout-context:3'), 'other');
  assert.equal(sessionStorage.getItem('SALON:pos:pending-sale-completion:1:4:3:1'), 'other');
});
