import assert from 'node:assert/strict';
import test from 'node:test';
import { formatPosBusinessDate } from '../src/shared/utils/formatters.ts';

test('POS header and current bill display business date as dd-MM-yyyy', () => {
  assert.equal(formatPosBusinessDate('2026-11-05'), '05-11-2026');
  assert.equal(formatPosBusinessDate('2026-01-09'), '09-01-2026');
  assert.equal(formatPosBusinessDate('05-11-2026'), '05-11-2026');
  assert.equal(formatPosBusinessDate(''), '');
});
