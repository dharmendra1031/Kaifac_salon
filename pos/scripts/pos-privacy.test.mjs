import assert from 'node:assert/strict';
import test from 'node:test';
import { clearPosPrivateData } from '../src/features/sale/posPrivacy.ts';

function storage(entries) {
  const values = new Map(entries);
  return {
    get length() {
      return values.size;
    },
    key(index) {
      return [...values.keys()][index] ?? null;
    },
    getItem(key) {
      return values.get(key) ?? null;
    },
    removeItem(key) {
      values.delete(key);
    },
  };
}

test('explicit logout clears session recovery data and active local draft', () => {
  globalThis.window = {
    localStorage: storage([['SALON:pos:active-draft:1', 'draft']]),
    sessionStorage: storage([['SALON:pos:pending-sale-completion:1', 'pending']]),
  };
  clearPosPrivateData();
  assert.equal(window.localStorage.length, 0);
  assert.equal(window.sessionStorage.length, 0);
});

test('session expiry preserves financial recovery data but clears local draft', () => {
  globalThis.window = {
    localStorage: storage([['SALON:pos:active-draft:1', 'draft']]),
    sessionStorage: storage([['SALON:pos:pending-sale-completion:1', 'pending']]),
  };
  clearPosPrivateData({ preservePendingSale: true });
  assert.equal(window.localStorage.length, 0);
  assert.equal(window.sessionStorage.length, 1);
});
