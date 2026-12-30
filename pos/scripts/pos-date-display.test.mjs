import assert from 'node:assert/strict';
import test from 'node:test';
import { formatPosBusinessDate } from '../src/shared/utils/formatters.ts';

test('POS header and current bill display business date as dd-MM-yyyy', () => {
  assert.equal(formatPosBusinessDate('2026-11-05'), '05-11-2026');
  assert.equal(formatPosBusinessDate('2026-01-09'), '09-01-2026');
  assert.equal(formatPosBusinessDate('05-11-2026'), '05-11-2026');
  assert.equal(formatPosBusinessDate(''), '');
});

test('shared date display and date input preserve ISO values and branch timezone', async () => {
  const { formatDateInput, formatTimestamp, maskDateInput, parseDateInput } = await import(
    '../../shared/dateFormat.ts'
  );
  assert.equal(formatDateInput('2026-12-30'), '30-12-2026');
  assert.equal(maskDateInput('30122026'), '30-12-2026');
  assert.equal(maskDateInput('٣٠١٢٢٠٢٦'), '30-12-2026');
  assert.equal(parseDateInput('29-02-2028'), '2028-02-29');
  assert.equal(parseDateInput('29-02-2026'), null);
  assert.equal(parseDateInput('31-04-2026'), null);
  assert.equal(parseDateInput('30-12-2026 14:30', true), '2026-12-30T14:30');
  assert.equal(parseDateInput('30-12-2026 24:00', true), null);
  assert.equal(formatTimestamp('2026-12-29T22:30:00Z', 'Asia/Kuwait'), '30-12-2026 01:30');
});
